using System;
using System.Collections.Generic;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;
using NVector3 = System.Numerics.Vector3;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Every box on the screen: falling from a courier, at the door, in the hands and folding. It also starts the flight
    /// of a unit from its box to the shelf. Everything moves by the game time. Rules: design/gdd/ordering.md and
    /// carry-stock.md, Visual Requirements. Main thread only.
    /// </summary>
    /// <remarks>
    /// The events only fill a list. <see cref="LateTick"/> works through it in the same frame, in the same order, once
    /// the shopkeeper stands where this frame shows them.
    /// </remarks>
    /// <example><code>
    /// view.Bind(ordering, carry, catalog, visuals, clock, shopkeeper, couriers, shelfViews, boxSpots, tunings);
    /// view.LateTick(); // every LateUpdate, after shopkeeper and couriers, before the shelves
    /// </code></example>
    public sealed class BoxesView : GameView
    {
        // design/gdd/carry-stock.md and ordering.md, Visual Requirements. Seconds, metres and degrees.
        private const float PickTime = 0.2f;
        private const float PickArc = 0.35f;
        private const float DropArc = 0.25f;
        private const float FallArc = 0.7f;
        private const float LandTime = 0.15f;
        private const float LandSquash = 0.1f;
        private const float LowerSpeed = 2.7f;
        private const float RejectTime = 0.25f;
        private const float RejectShift = 0.06f;
        private const float SwayDegrees = 2f;

        // Of the fold time, the part in which the box gets flat. In the rest it gets small.
        private const float FlatShare = 0.6f;

        // In the hands and folding together, more than ever happens.
        private const int LooseModels = 10;

        [SerializeField, Tooltip("One box, switched off. Copied for every place where a box may be.")]
        private BoxModel _template;

        private readonly List<Change> _changes = new List<Change>(32);
        private readonly List<HandBox> _hands = new List<HandBox>(LooseModels);
        private readonly List<FoldingBox> _folding = new List<FoldingBox>(LooseModels);
        private readonly Stack<BoxModel> _freeModels = new Stack<BoxModel>(LooseModels);

        private IOrdering _ordering;
        private ICarryStack _carry;
        private IItemCatalog _catalog;
        private ItemVisuals _visuals;
        private IGameClock _clock;
        private ShopkeeperView _shopkeeper;
        private CourierView _couriers;
        private IReadOnlyList<ShelfView> _shelves;
        private ITuned<CarryTuning> _tuning;
        private ITuned<OrderingTuning> _orderingTuning;
        private ITuned<SharedTuning> _shared;

        private DoorPlace[] _door = Array.Empty<DoorPlace>();
        private TimedMotion _reject;

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts => _template != null && _template.HasAllParts;

        /// <summary>Connects the view, makes every model and shows the boxes of the loaded game.</summary>
        public void Bind(
            IOrdering ordering, ICarryStack carry, IItemCatalog catalog, ItemVisuals visuals, IGameClock clock,
            ShopkeeperView shopkeeper, CourierView couriers, IReadOnlyList<ShelfView> shelves,
            IReadOnlyList<NVector2> boxSpots, ITuned<CarryTuning> tuning, ITuned<OrderingTuning> orderingTuning,
            ITuned<SharedTuning> shared)
        {
            _ordering = ordering;
            _carry = carry;
            _catalog = catalog;
            _visuals = visuals;
            _clock = clock;
            _shopkeeper = shopkeeper;
            _couriers = couriers;
            _shelves = shelves;
            _tuning = tuning;
            _orderingTuning = orderingTuning;
            _shared = shared;

            _template.gameObject.SetActive(false);
            _door = new DoorPlace[Math.Min(boxSpots.Count, ordering.MaxDoorBoxes)];
            for (int i = 0; i < _door.Length; i++)
            {
                _door[i].Model = Create("Door Box " + i);
                _door[i].Place = FloorSpace.ToUnity(boxSpots[i]);
            }

            for (int i = 0; i < LooseModels; i++) _freeModels.Push(Create("Loose Box " + i));
            foreach (BoxData box in _carry.Boxes) AddToHands(box.GoodId, default, default);

            _carry.BoxPickedUp += OnBoxPickedUp;
            _carry.ItemFlew += OnItemFlew;
            _carry.BoxEmptied += OnBoxEmptied;
            _carry.BoxDropped += OnBoxDropped;
            _carry.ReturnRejected += OnReturnRejected;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_carry == null) return;

            _carry.BoxPickedUp -= OnBoxPickedUp;
            _carry.ItemFlew -= OnItemFlew;
            _carry.BoxEmptied -= OnBoxEmptied;
            _carry.BoxDropped -= OnBoxDropped;
            _carry.ReturnRejected -= OnReturnRejected;
            _carry = null;
        }

        /// <summary>Moves every box. Call it once per frame, after the rules.</summary>
        public void LateTick()
        {
            double now = _clock.GameTime;
            foreach (Change change in _changes) Apply(change, now);
            _changes.Clear();

            UpdateDoor(now);
            UpdateHands(now);
            UpdateFolding(now);
        }

        private void Apply(Change change, double now)
        {
            switch (change.Kind)
            {
                case ChangeKind.PickedUp:
                    AddToHands(change.GoodId, _door[change.Slot].Place, new TimedMotion(now, PickTime));
                    _door[change.Slot].Drop = default;
                    break;
                case ChangeKind.Flew:
                    LaunchUnit(change);
                    break;
                case ChangeKind.Emptied:
                    HandBox empty = _hands[change.HandIndex];
                    _hands.RemoveAt(change.HandIndex);
                    _folding.Add(new FoldingBox(empty.Model, empty.Bottom, new TimedMotion(now, _tuning.Value.FoldTime)));
                    break;
                case ChangeKind.Dropped:
                    HandBox dropped = _hands[change.HandIndex];
                    _hands.RemoveAt(change.HandIndex);
                    _door[change.Slot].DropFrom = dropped.Model.transform.position;
                    _door[change.Slot].Drop = new TimedMotion(now, PickTime);
                    Release(dropped.Model);
                    break;
                default:
                    _reject = new TimedMotion(now, RejectTime);
                    break;
            }
        }

        private void AddToHands(string goodId, Vector3 from, TimedMotion pick)
        {
            BoxModel model = _freeModels.Pop();
            Show(model, goodId);
            _hands.Add(new HandBox { Model = model, From = from, Pick = pick, Bottom = -1f });
        }

        // From the opening of the box, wherever the box is on its way into the hands.
        private void LaunchUnit(Change change)
        {
            HandBox box = _hands[change.HandIndex];
            Vector3 opening = _shopkeeper.HandsPosition
                + Vector3.up * ((box.Bottom < 0f ? _tuning.Value.CarryHeight : box.Bottom) + box.Height);

            // No foreach: over an interface it allocates.
            for (int i = 0; i < _shelves.Count; i++)
            {
                if (_shelves[i].Marker.ShelfId != change.ShelfId) continue;

                _shelves[i].Launch(change.Slot, opening, _shared.Value.FlyTime);
            }
        }

        private void UpdateDoor(double now)
        {
            for (int i = 0; i < _door.Length; i++) _door[i].IsShown = false;

            IReadOnlyList<DoorBox> boxes = _ordering.DoorBoxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                DoorBox box = boxes[i];
                PlaceAtDoor(box.Slot, box.Box, box.LandsAt, box.TripAt, now);
            }

            IReadOnlyList<IncomingBox> incoming = _ordering.Incoming;
            for (int i = 0; i < incoming.Count; i++)
            {
                IncomingBox box = incoming[i];
                PlaceAtDoor(box.ExpectedSlot, box.Box, box.LandsAt, box.TripAt, now);
            }

            foreach (DoorPlace place in _door)
            {
                if (place.Model.gameObject.activeSelf != place.IsShown) place.Model.gameObject.SetActive(place.IsShown);
            }
        }

        private void PlaceAtDoor(int slot, BoxData box, double landsAt, double tripAt, double now)
        {
            if (slot >= _door.Length) return;

            ref DoorPlace place = ref _door[slot];
            bool hasCourier = tripAt != DoorBox.NoTrip;
            float dropTime = _orderingTuning.Value.DropTime;
            double fallsAt = landsAt - dropTime;
            if (hasCourier && !Deadline.IsReached(now, fallsAt)) return;

            place.IsShown = true;
            if (place.GoodId != box.GoodId)
            {
                place.GoodId = box.GoodId;
                SetGoods(place.Model, box.GoodId);
            }

            float squash = 0f;
            Vector3 position = place.Place;
            if (hasCourier && !Deadline.IsReached(now, landsAt))
            {
                float fall = new TimedMotion(fallsAt, dropTime).Progress(now);
                position = Arc(_couriers.SeatAt(tripAt, fallsAt), place.Place, FallArc, fall);
            }
            else if (hasCourier)
            {
                squash = LandSquash * Mathf.Sin(Mathf.PI * new TimedMotion(landsAt, LandTime).Progress(now));
            }
            else if (!place.Drop.IsDone(now))
            {
                position = Arc(place.DropFrom, place.Place, DropArc, place.Drop.Progress(now));
            }

            place.Model.SetShape(HeightOf(box), box.Opened);
            place.Model.transform.SetPositionAndRotation(position, Quaternion.identity);
            place.Model.transform.localScale = new Vector3(1f, 1f - squash, 1f);
        }

        private void UpdateHands(double now)
        {
            float target = _tuning.Value.CarryHeight;
            float shift = RejectShift * Mathf.Sin(4f * Mathf.PI * _reject.Progress(now));
            Quaternion facing = FacingOfBoxes();
            Vector3 hands = _shopkeeper.HandsPosition + facing * new Vector3(shift, 0f, 0f);
            for (int i = 0; i < _hands.Count; i++)
            {
                HandBox box = _hands[i];
                BoxData data = _carry.Boxes[i];
                float height = HeightOf(data);

                // The upper box comes down when the lower one gets empty.
                box.Bottom = box.Bottom < 0f
                    ? target : Mathf.MoveTowards(box.Bottom, target, LowerSpeed * _clock.GameDelta);
                box.Height = height;
                target += height;
                _hands[i] = box;

                Vector3 position = hands + Vector3.up * box.Bottom;
                float pick = box.Pick.Progress(now);
                if (pick < 1f) position = Arc(box.From, position, PickArc, pick);

                Quaternion sway = Quaternion.Euler(0f, 0f, i * SwayDegrees * _shopkeeper.Sway);
                box.Model.SetShape(height, data.Opened);
                box.Model.transform.SetPositionAndRotation(position, facing * sway);
            }
        }

        private void UpdateFolding(double now)
        {
            Quaternion facing = FacingOfBoxes();
            for (int i = _folding.Count - 1; i >= 0; i--)
            {
                FoldingBox box = _folding[i];
                if (box.Fold.IsDone(now))
                {
                    _folding.RemoveAt(i);
                    Release(box.Model);
                    continue;
                }

                float progress = box.Fold.Progress(now);
                float flat = 1f - Mathf.Clamp01(progress / FlatShare);
                float size = 1f - Mathf.Clamp01((progress - FlatShare) / (1f - FlatShare));
                box.Model.SetShape(_tuning.Value.BoxBase * flat, isOpened: true);
                box.Model.transform.SetPositionAndRotation(
                    _shopkeeper.HandsPosition + Vector3.up * box.Bottom, facing);
                box.Model.transform.localScale = Vector3.one * size;
            }
        }

        // A box looks the same after a quarter turn, but its picture is on one side. So it turns with the shopkeeper only
        // as far as the picture still looks at the camera.
        private Quaternion FacingOfBoxes()
        {
            float turned = Mathf.Repeat(_shopkeeper.transform.eulerAngles.y + 45f, 90f) - 45f;
            return Quaternion.Euler(0f, turned, 0f);
        }

        private float HeightOf(BoxData box) => _tuning.Value.BoxHeight(
            box.Count, _catalog.TryGetGood(box.GoodId, out GoodDef good) ? good.UnitsPerBox : box.Count);

        private static Vector3 Arc(Vector3 from, Vector3 to, float height, float progress)
        {
            NVector3 place = FlightMath.Arc(
                new NVector3(from.x, from.y, from.z), new NVector3(to.x, to.y, to.z), height, progress);
            return new Vector3(place.X, place.Y, place.Z);
        }

        private BoxModel Create(string modelName)
        {
            BoxModel model = Instantiate(_template, _template.transform.parent);
            model.name = modelName;

            // Dressed once here: Unity allocates for each part the first time a script asks for it, and that must not
            // happen while the player walks.
            if (_catalog.GoodsOnSale.Count > 0) Show(model, _catalog.GoodsOnSale[0].Id);
            model.gameObject.SetActive(false);
            return model;
        }

        private void Show(BoxModel model, string goodId)
        {
            SetGoods(model, goodId);
            model.transform.localScale = Vector3.one;
            model.gameObject.SetActive(true);
        }

        private void SetGoods(BoxModel model, string goodId)
        {
            if (_visuals.TryGetGood(goodId, out ItemVisuals.GoodVisual visual)) model.SetGoods(visual);
        }

        private void Release(BoxModel model)
        {
            model.gameObject.SetActive(false);
            _freeModels.Push(model);
        }

        private void OnBoxPickedUp(BoxPickedInfo e) =>
            _changes.Add(new Change(ChangeKind.PickedUp, e.HandIndex, e.DoorSlot, e.GoodId, null));

        private void OnItemFlew(ItemFlewInfo e) =>
            _changes.Add(new Change(ChangeKind.Flew, e.HandIndex, e.Slot, e.GoodId, e.ShelfId));

        private void OnBoxEmptied(BoxEmptiedInfo e) =>
            _changes.Add(new Change(ChangeKind.Emptied, e.HandIndex, 0, e.GoodId, null));

        private void OnBoxDropped(BoxDroppedInfo e) =>
            _changes.Add(new Change(ChangeKind.Dropped, e.HandIndex, e.Slot, e.GoodId, null));

        private void OnReturnRejected(string goodId) =>
            _changes.Add(new Change(ChangeKind.Rejected, 0, 0, goodId, null));

        private enum ChangeKind : byte
        {
            PickedUp,
            Flew,
            Emptied,
            Dropped,
            Rejected,
        }

        private readonly struct Change
        {
            public readonly ChangeKind Kind;
            public readonly int HandIndex;

            // At the door, or on the shelf for a unit that flew.
            public readonly int Slot;
            public readonly string GoodId;
            public readonly string ShelfId;

            public Change(ChangeKind kind, int handIndex, int slot, string goodId, string shelfId)
            {
                Kind = kind;
                HandIndex = handIndex;
                Slot = slot;
                GoodId = goodId;
                ShelfId = shelfId;
            }
        }

        private struct DoorPlace
        {
            public BoxModel Model;
            public Vector3 Place;
            public string GoodId;
            public bool IsShown;
            public Vector3 DropFrom;
            public TimedMotion Drop;
        }

        private struct HandBox
        {
            public BoxModel Model;
            public Vector3 From;
            public TimedMotion Pick;

            // Height above the floor the shopkeeper bounces on. Below 0 until the box was drawn once.
            public float Bottom;

            // As it was drawn last.
            public float Height;
        }

        private readonly struct FoldingBox
        {
            public readonly BoxModel Model;
            public readonly float Bottom;
            public readonly TimedMotion Fold;

            public FoldingBox(BoxModel model, float bottom, TimedMotion fold)
            {
                Model = model;
                Bottom = bottom;
                Fold = fold;
            }
        }
    }
}
