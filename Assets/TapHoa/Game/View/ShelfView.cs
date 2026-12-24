using System;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace TapHoa.Game.View
{
    /// <summary>
    /// One shelf on the screen: a model of simple shapes for each unit until the real goods exist (ADR-0007), and the
    /// picture above a shelf that needs goods. It follows <see cref="IShelves"/> and moves by the game time, so it
    /// stands still while the clock does. Rules: design/gdd/shelves.md, core rule 5 and Visual Requirements. Main thread
    /// only.
    /// </summary>
    /// <example><code>
    /// view.Bind(shelves, shelves.All[i], visuals, clock, cameraRig, screen, slotsPerRow: 6);
    /// view.LateTick(); // every LateUpdate, after the camera
    /// </code></example>
    [RequireComponent(typeof(SpotMarker))]
    public sealed class ShelfView : GameView
    {
        // design/gdd/shelves.md, Visual Requirements.
        private const float LandSquash = 0.1f;
        private const float LandTime = 0.2f;
        private const float TakeTime = 0.12f;
        private const float FullSquash = 0.03f;
        private const float FullTime = 0.15f;

        // design/gdd/carry-stock.md, Visual Requirements: how far a flying unit rises above the straight line. Metres.
        private const float FlyArc = 0.3f;
        private const float BobTime = 1f;

        // The picture. What is drawn in it must be at least 32 dp wide, so its size is one on the screen. dp.
        private const float LowIconWidth = 40f;
        private const float EmptyIconWidth = 52f;
        private const float BobHeight = 5f;

        // The picture is drawn this much nearer to the camera, so no wall cuts it. Metres.
        private const float IconPull = 1.2f;

        [SerializeField, Tooltip("The shelf and its goods. Its origin is on the floor, in the middle.")]
        private Transform _model;

        [SerializeField, Tooltip("Middle of the row of goods, on the floor. x to the right, y up.")]
        private Transform _slotOrigin;

        [SerializeField, Tooltip("One unit, switched off. Its origin is where it stands. Copied for each slot.")]
        private Transform _itemTemplate;

        [SerializeField, Tooltip("The picture above the shelf. The object is at the lower edge of the picture.")]
        private SpriteRenderer _icon;

        [SerializeField, Tooltip("Width of a board for the goods. Metres.")]
        private float _rowWidth = 1.2f;

        [SerializeField, Tooltip("Height of each board, the lowest first. Metres.")]
        private float[] _rowHeights = { 0.21f, 0.68f };

        private IShelves _shelves;
        private ShelfInfo _shelf;
        private IGameClock _clock;
        private ICameraRig _camera;
        private IScreenMetrics _screen;

        private Slot[] _slots = Array.Empty<Slot>();
        private TimedMotion _full;
        private Vector3 _iconPlace;

        /// <summary>How many boards the model has.</summary>
        public int RowCount => _rowHeights.Length;

        /// <summary>Where the shelf stands and what it sells.</summary>
        public SpotMarker Marker => GetComponent<SpotMarker>();

        /// <summary>One unit of the goods, switched off. Other views show copies of it.</summary>
        /// <example><code>Transform copy = Instantiate(shelf.ItemTemplate, hands);</code></example>
        public Transform ItemTemplate => _itemTemplate;

        /// <summary>Whether every part of the model is set. The check before a build reads it.</summary>
        public bool HasAllParts =>
            _model != null && _slotOrigin != null && _itemTemplate != null && _icon != null;

        /// <summary>Reads the shelf of this model for the rules.</summary>
        /// <exception cref="ArgumentException">The marker has no shelf ID or no goods.</exception>
        /// <example><code>ShelfDef def = view.ReadDef();</code></example>
        public ShelfDef ReadDef()
        {
            SpotMarker marker = Marker;
            string goodId = marker.Good == null ? null : marker.Good.ToSource().Id;
            return new ShelfDef(marker.ShelfId, goodId, marker.Center, marker.PickSpot, marker.PickFacingDegrees);
        }

        /// <summary>Connects the view and makes one model for each slot.</summary>
        /// <exception cref="InvalidOperationException">The model has not one place for each unit.</exception>
        public void Bind(
            IShelves shelves, ShelfInfo shelf, ItemVisuals visuals, IGameClock clock, ICameraRig cameraRig,
            IScreenMetrics screen, int slotsPerRow)
        {
            if (slotsPerRow * RowCount != shelf.Capacity)
            {
                throw new InvalidOperationException(
                    $"{shelf.Id} holds {shelf.Capacity} units, but its model has {RowCount} rows of {slotsPerRow}");
            }

            _shelves = shelves;
            _shelf = shelf;
            _clock = clock;
            _camera = cameraRig;
            _screen = screen;
            _iconPlace = _icon.transform.position;
            _icon.sprite = visuals.TryGetGood(shelf.GoodId, out ItemVisuals.GoodVisual good) ? good.Icon : null;
            _icon.enabled = false;
            CreateItems(slotsPerRow);

            _shelves.Stocked += OnStocked;
            _shelves.ItemLanded += OnItemLanded;
            _shelves.Taken += OnTaken;
            _shelves.FullLanded += OnFullLanded;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_shelves == null) return;

            _shelves.Stocked -= OnStocked;
            _shelves.ItemLanded -= OnItemLanded;
            _shelves.Taken -= OnTaken;
            _shelves.FullLanded -= OnFullLanded;
            _shelves = null;
        }

        /// <summary>
        /// Returns where a slot is in the world: the point that a flying unit goes to. The shelf must be bound.
        /// </summary>
        /// <param name="slot">0 or more, below the number of units the shelf holds.</param>
        /// <example><code>Vector3 target = view.SlotPosition(slot);</code></example>
        public Vector3 SlotPosition(int slot) => _slotOrigin.TransformPoint(_slots[slot].Place);

        /// <summary>
        /// Lets the unit that was just added to a slot fly there. Without this call it stays hidden until it lands.
        /// </summary>
        /// <param name="slot">The slot from <see cref="IShelves.TryStock"/>.</param>
        /// <param name="from">Where the unit leaves its box, in the world.</param>
        /// <param name="flyTime">Seconds of game time.</param>
        /// <example><code>view.Launch(item.Slot, openingOfTheBox, shared.Value.FlyTime);</code></example>
        public void Launch(int slot, Vector3 from, float flyTime)
        {
            // A customer may have taken it in the same frame.
            if (!_slots[slot].IsFlying) return;

            _slots[slot].HasFlight = true;
            _slots[slot].From = _slotOrigin.InverseTransformPoint(from);
            _slots[slot].Flight = new TimedMotion(_clock.GameTime, flyTime);
        }

        /// <summary>Updates goods and picture. Call it once per frame, after the rules and the camera.</summary>
        public void LateTick()
        {
            double now = _clock.GameTime;
            for (int i = 0; i < _slots.Length; i++) UpdateItem(ref _slots[i], i < _shelf.OnShelf, now);

            _model.localScale = new Vector3(1f, 1f - FullSquash * Hump(_full, now), 1f);
            UpdateIcon(now);
        }

        private void CreateItems(int slotsPerRow)
        {
            _itemTemplate.gameObject.SetActive(false);
            _slots = new Slot[_shelf.Capacity];
            for (int i = 0; i < _slots.Length; i++)
            {
                System.Numerics.Vector2 place = ShelfSlots.Position(i, slotsPerRow, _rowWidth, _rowHeights);
                Transform item = Instantiate(_itemTemplate, _slotOrigin);
                item.name = "Item " + i;
                _slots[i].Place = new Vector3(place.X, place.Y, 0f);
                _slots[i].Item = item;
                item.localPosition = _slots[i].Place;
            }
        }

        private static void UpdateItem(ref Slot slot, bool isFilled, double now)
        {
            Vector3 scale;
            if (slot.HasFlight)
            {
                scale = Vector3.one;
                NVector3 place = FlightMath.Arc(
                    new NVector3(slot.From.x, slot.From.y, slot.From.z),
                    new NVector3(slot.Place.x, slot.Place.y, slot.Place.z), FlyArc, slot.Flight.Progress(now));
                slot.Item.localPosition = new Vector3(place.X, place.Y, place.Z);
                slot.IsAway = true;
            }
            else if (isFilled && !slot.IsFlying) scale = new Vector3(1f, 1f - LandSquash * Hump(slot.Landing, now), 1f);
            else scale = Vector3.one * (1f - slot.Leaving.Progress(now));

            // One that was taken in the air gets smaller where it is.
            if (slot.IsAway && !slot.HasFlight && (isFilled || scale.x <= 0f))
            {
                slot.IsAway = false;
                slot.Item.localPosition = slot.Place;
            }

            bool isVisible = scale.x > 0f;
            if (slot.Item.gameObject.activeSelf != isVisible) slot.Item.gameObject.SetActive(isVisible);
            if (isVisible) slot.Item.localScale = scale;
        }

        // Faces the camera, with the same size on every screen.
        private void UpdateIcon(double now)
        {
            CameraPose pose = _camera.Pose;
            bool isShown = _shelf.Level != StockLevel.Stocked && _icon.sprite != null && pose.VerticalFov > 0f;
            _icon.enabled = isShown;
            if (!isShown) return;

            bool isEmpty = _shelf.Level == StockLevel.Empty;
            Vector3 eye = FloorSpace.ToUnity(pose.Floor, pose.Height);
            Vector3 place = Vector3.MoveTowards(_iconPlace, eye, IconPull);
            var point = new System.Numerics.Vector3(place.x, place.y, place.z);
            float metresPerDp = CameraMath.MetresPerPixel(pose, point, _screen.SizePixels.Y) * _screen.PixelsPerDp;

            float width = (isEmpty ? EmptyIconWidth : LowIconWidth) * metresPerDp;
            float bob = isEmpty ? BobHeight * metresPerDp * (0.5f - 0.5f * Mathf.Cos(Turn(now))) : 0f;
            Vector3 size = _icon.sprite.bounds.size;
            float scale = width / size.x;

            Quaternion facing = Quaternion.Euler(pose.PitchDegrees, pose.YawDegrees, 0f);
            Vector3 middle = place + facing * Vector3.up * (size.y * scale / 2f + bob);
            _icon.transform.SetPositionAndRotation(middle, facing);
            _icon.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private static float Turn(double now) => 2f * Mathf.PI * (float)(now % BobTime) / BobTime;

        // 0 at both ends, 1 in the middle.
        private static float Hump(TimedMotion motion, double now) => Mathf.Sin(Mathf.PI * motion.Progress(now));

        private void OnStocked(ShelfStocked stocked)
        {
            if (stocked.ShelfId != _shelf.Id) return;

            // Until Launch nobody knows where it comes from, so it is not drawn.
            _slots[stocked.Slot].IsFlying = true;
            _slots[stocked.Slot].HasFlight = false;
            _slots[stocked.Slot].Leaving = default;
        }

        private void OnItemLanded(ShelfSlotInfo landed)
        {
            if (landed.ShelfId != _shelf.Id) return;

            _slots[landed.Slot].IsFlying = false;
            _slots[landed.Slot].HasFlight = false;
            _slots[landed.Slot].Landing = new TimedMotion(_clock.GameTime, LandTime);
        }

        // A unit that is flying but was never drawn cannot get smaller.
        private void OnTaken(ShelfTaken taken)
        {
            if (taken.ShelfId != _shelf.Id) return;

            ref Slot slot = ref _slots[taken.Slot];
            bool isDrawn = !taken.WasFlying || slot.HasFlight;
            slot.IsFlying = false;
            slot.HasFlight = false;
            slot.Landing = default;
            if (isDrawn) slot.Leaving = new TimedMotion(_clock.GameTime, TakeTime);
        }

        private void OnFullLanded(string shelfId)
        {
            if (shelfId == _shelf.Id) _full = new TimedMotion(_clock.GameTime, FullTime);
        }

        private struct Slot
        {
            public Transform Item;

            // From the slot origin.
            public Vector3 Place;

            // Counted by the rules, but still in the air.
            public bool IsFlying;

            // The way through the air, from the slot origin too. Only while HasFlight.
            public bool HasFlight;
            public Vector3 From;
            public TimedMotion Flight;

            // The model is not at its place.
            public bool IsAway;

            public TimedMotion Landing;
            public TimedMotion Leaving;
        }
    }
}
