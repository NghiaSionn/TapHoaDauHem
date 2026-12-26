using System;
using System.Collections.Generic;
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

        // design/gdd/unlocks.md, core rule 12.
        private const float SignBackTime = 0.15f;
        private const float SignBounce = 0.2f;
        private const float SignBounceTime = 0.25f;

        // The flame while the whole alley wants these goods: larger, and it hops about once in half a second.
        private const float CrazeSize = 1.5f;
        private const float CrazeHop = 0.35f;
        private const float CrazeRate = 6f;
        private const double CrazeRound = Math.PI / CrazeRate;
        private const float SignIconHeight = 0.3f;

        // design/gdd/trophies.md.
        private const float CupTime = 0.5f;

        private static readonly int KindCount = Enum.GetValues(typeof(ShelfKind)).Length;

        [SerializeField, Tooltip("The shelf and its goods. Its origin is on the floor, in the middle.")]
        private Transform _model;

        [SerializeField, Tooltip("The shelf itself, without the goods.")]
        private MeshFilter _furniture;

        [SerializeField, Tooltip("One for each ShelfKind, in its order. Where their goods stand is in ShelfForms.")]
        private Mesh[] _kindMeshes = Array.Empty<Mesh>();

        [SerializeField, Tooltip("Middle of the row of goods, on the floor. x to the right, y up.")]
        private Transform _slotOrigin;

        [SerializeField, Tooltip("The sign above the shelf, in the colour of the goods. It is there only while the goods change.")]
        private Renderer _sign;

        [SerializeField, Tooltip("The small picture on the sign.")]
        private SpriteRenderer _signIcon;

        [SerializeField, Tooltip("The small flame on the shelf while guests want these goods more.")]
        private GameObject _busyMark;

        [SerializeField, Tooltip("The cup on top of the shelf. Off without a cup.")]
        private MeshFilter _cup;

        [SerializeField, Tooltip("Bronze, silver and gold.")]
        private Mesh[] _cupMeshes = Array.Empty<Mesh>();

        [SerializeField, Tooltip("The picture above the shelf. The object is at the lower edge of the picture.")]
        private SpriteRenderer _icon;

        [SerializeField, Tooltip("Width of a board for the goods. Metres.")]
        private float _rowWidth = 1.2f;

        [SerializeField, Tooltip("Height of each board, the lowest first. Metres.")]
        private float[] _rowHeights = { 0.17f, 0.515f, 0.86f };

        [SerializeField, Tooltip("From the front of the shelf to its back. Metres.")]
        private float _depth = 0.75f;

        private IShelves _shelves;
        private ShelfInfo _shelf;
        private IShelfSwap _swap;
        private IShelfKinds _kinds;
        private ShelfKind _shownKind;
        private ITrophies _trophies;
        private Cup _shownCup;
        private GameObject _cupObject;
        private Transform _cupPlace;
        private TimedMotion _cupPop;
        private ItemVisuals _visuals;
        private IReadOnlyList<GoodModel> _models;
        private IGameClock _clock;
        private ICameraRig _camera;
        private IScreenMetrics _screen;

        private Slot[] _slots = Array.Empty<Slot>();
        private TimedMotion _full;
        private Vector3 _iconPlace;
        private Vector3 _iconHome;
        private Vector3 _cupHome;
        private Vector3 _markHome;
        private Vector3 _markSize;
        private Transform _markPlace;
        private bool _hasHomes;
        private int _slotsPerRow;
        private string _iconGoodId;
        private GoodModel _goodModel;
        private Mesh _shownMesh;

        // Kept, for Unity may throw away the object behind .transform and .sprite, and then asking allocates again.
        private Transform _signPlace;
        private GameObject _signObject;
        private Sprite _iconSprite;

        // How far the sign has turned to the goods in the hands, 0 to 1.
        private float _turn;
        private string _turnGoodId;
        private string _signGoodId;
        private BusyTime _signBusyTime;
        private Craze _craze;
        private Vector3 _signSize;
        private Quaternion _signRotation;
        private TimedMotion _signBounce;

        /// <summary>How many boards the model has.</summary>
        public int RowCount => _rowHeights.Length;

        /// <summary>Where the shelf stands and what it sells.</summary>
        public SpotMarker Marker => GetComponent<SpotMarker>();

        /// <summary>Whether every part of the model is set. The check before a build reads it.</summary>
        public bool HasAllParts =>
            _model != null && _slotOrigin != null && _sign != null && _signIcon != null && _icon != null
            && _busyMark != null && _furniture != null && _cup != null && _cupMeshes.Length == TrophyTuning.CupCount
            && Array.TrueForAll(_cupMeshes, mesh => mesh != null) && _kindMeshes.Length == KindCount
            && Array.TrueForAll(_kindMeshes, mesh => mesh != null);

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
            IShelves shelves, ShelfInfo shelf, IShelfSwap swap, ItemVisuals visuals, IReadOnlyList<GoodModel> models,
            IGameClock clock, ICameraRig cameraRig, IScreenMetrics screen, int slotsPerRow, IShelfKinds kinds = null,
            ITrophies trophies = null, Craze craze = null)
        {
            if (slotsPerRow * RowCount != shelf.Capacity)
            {
                throw new InvalidOperationException(
                    $"{shelf.Id} holds {shelf.Capacity} units, but its model has {RowCount} rows of {slotsPerRow}");
            }

            _shelves = shelves;
            _craze = craze;
            _shelf = shelf;
            _swap = swap;
            _kinds = kinds;
            _trophies = trophies;
            _cupObject = _cup.gameObject;
            _cupPlace = _cup.transform;
            _visuals = visuals;
            _models = models;
            _clock = clock;
            _camera = cameraRig;
            _screen = screen;
            KeepHomes();
            _icon.enabled = false;
            _slotsPerRow = slotsPerRow;
            _signPlace = _sign.transform;
            _signObject = _sign.gameObject;
            _signSize = _signPlace.localScale;
            _signRotation = _signPlace.localRotation;
            CreateItems();
            ShowSign(shelf.GoodId);
            ShowKind(_kinds == null ? ShelfKind.Wood : _kinds.KindOf(shelf.GoodId));
            ShowCup(CupNow);

            _shelves.Stocked += OnStocked;
            _shelves.ItemLanded += OnItemLanded;
            _shelves.Taken += OnTaken;
            _shelves.FullLanded += OnFullLanded;
            _shelves.GoodChanged += OnGoodChanged;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_shelves == null) return;

            _shelves.Stocked -= OnStocked;
            _shelves.ItemLanded -= OnItemLanded;
            _shelves.Taken -= OnTaken;
            _shelves.FullLanded -= OnFullLanded;
            _shelves.GoodChanged -= OnGoodChanged;
            _shelves = null;
        }

        /// <summary>
        /// Returns where a slot is in the world: the point that a flying unit goes to. The shelf must be bound.
        /// </summary>
        /// <param name="slot">0 or more, below the number of units the shelf holds.</param>
        /// <example><code>Vector3 target = view.SlotPosition(slot);</code></example>
        public Vector3 SlotPosition(int slot) => _slotOrigin.TransformPoint(_slots[slot].Place);

        /// <summary>How the unit in a slot is turned. The shelf must be bound.</summary>
        /// <example><code>unit.rotation = shelfView.SlotRotation(slot);</code></example>
        public Quaternion SlotRotation(int slot) => _slotOrigin.rotation * _slots[slot].Turn;

        /// <summary>The shelf that it shows. Only after <see cref="Bind"/>.</summary>
        /// <example><code>bool isMine = shelfView.ShelfId == ticket.ShelfId;</code></example>
        public string ShelfId => _shelf.Id;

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
            UpdatePackaging();
            UpdateKind(now);
            UpdateCup(now);
            for (int i = 0; i < _slots.Length; i++) UpdateItem(ref _slots[i], i < _shelf.OnShelf, now);

            _model.localScale = new Vector3(1f, 1f - FullSquash * Hump(_full, now), 1f);
            UpdateSign(now);
            UpdateIcon(now);
        }

        // The player bought a better shelf, or the shelf sells other goods now.
        private void UpdateKind(double now)
        {
            ShelfKind kind = _kinds == null ? ShelfKind.Wood : _kinds.KindOf(_shelf.GoodId);
            if (kind == _shownKind) return;

            ShowKind(kind);
            _full = new TimedMotion(now, FullTime);
        }

        private void ShowKind(ShelfKind kind)
        {
            _shownKind = kind;
            if ((int)kind < _kindMeshes.Length) _furniture.sharedMesh = _kindMeshes[(int)kind];
            for (int i = 0; i < _slots.Length; i++) PlaceSlot(i);

            ShelfTop top = ShelfForms.TopOf(kind);
            _cupPlace.localPosition = OnTop(_cupHome, top);
            _busyMark.transform.localPosition = OnTop(_markHome, top);
            _iconPlace = _iconHome + Vector3.up * top.Rise;
        }

        // Where the scene has what stands on top of the first shelf. A view may be bound again, on another kind.
        private void KeepHomes()
        {
            if (!_hasHomes)
            {
                _hasHomes = true;
                _cupHome = _cupPlace.localPosition;
                _markPlace = _busyMark.transform;
                _markHome = _markPlace.localPosition;
                _markSize = _markPlace.localScale;
            }

            _iconHome = _icon.transform.position;
        }

        private static Vector3 OnTop(Vector3 home, ShelfTop top) =>
            new Vector3(home.x * top.Spread, home.y + top.Rise, home.z + top.Back);

        // One in the air goes on to its new place.
        private void PlaceSlot(int index)
        {
            ref Slot slot = ref _slots[index];
            if (ShelfForms.Has(_shownKind))
            {
                ShelfPlace place = ShelfForms.PlaceOf(_shownKind, index, _rowWidth, _depth);
                slot.Place = new Vector3(place.Position.X, place.Position.Y, place.Position.Z) - _slotOrigin.localPosition;
                slot.Turn = Quaternion.Euler(place.Lean, place.Turn, 0f);
            }
            else
            {
                System.Numerics.Vector2 place = ShelfSlots.Position(index, _slotsPerRow, _rowWidth, _rowHeights);
                slot.Place = new Vector3(place.X, place.Y, 0f);
                slot.Turn = Quaternion.identity;
            }

            slot.Item.localRotation = slot.Turn;
            if (!slot.HasFlight) slot.Item.localPosition = slot.Place;
        }

        private Cup CupNow => _trophies == null ? Cup.None : _trophies.CupOf(_shelf.GoodId);

        // A new cup jumps up. It is also another one when the shelf sells other goods.
        private void UpdateCup(double now)
        {
            Cup cup = CupNow;
            if (cup != _shownCup)
            {
                ShowCup(cup);
                _cupPop = new TimedMotion(now, CupTime);
            }

            if (cup != Cup.None) UiParts.Scale(_cupPlace, Ease.OutBack(_cupPop.Progress(now)));
        }

        private void ShowCup(Cup cup)
        {
            _shownCup = cup;
            UiParts.Show(_cupObject, cup != Cup.None);
            if (cup != Cup.None) _cup.sharedMesh = _cupMeshes[(int)cup - 1];
        }

        // The player may switch to the packaging of long ago and back.
        private void UpdatePackaging()
        {
            if (ReferenceEquals(_goodModel, null) || ReferenceEquals(_goodModel.Mesh, _shownMesh)) return;

            _shownMesh = _goodModel.Mesh;
            foreach (Slot slot in _slots)
            {
                var filter = slot.Object.GetComponentInChildren<MeshFilter>(true);
                if (filter != null) filter.sharedMesh = _shownMesh;
            }
        }

        private void CreateItems()
        {
            GoodModel model = GoodModel.Find(_models, _shelf.GoodId);
            _goodModel = model;
            _shownMesh = null;
            if (model != null && model.Mesh == null) model.SetOld(false);
            _slots = new Slot[_shelf.Capacity];
            for (int i = 0; i < _slots.Length; i++)
            {
                Transform item = model != null
                    ? Instantiate(model.transform, _slotOrigin)
                    : new GameObject().transform;
                item.SetParent(_slotOrigin, false);
                item.gameObject.SetActive(false);
                item.name = "Item " + i;
                _slots[i].Object = item.gameObject;
                _slots[i].Item = item;
                PlaceSlot(i);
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
            if (slot.Object.activeSelf != isVisible) slot.Object.SetActive(isVisible);
            if (isVisible) slot.Item.localScale = scale;
        }

        // Half a turn: the old side goes away, and at the edge the new one takes its place. So it ends as it began.
        private void UpdateSign(double now)
        {
            if (_swap.TurningShelfId == _shelf.Id)
            {
                _turn = _swap.Progress;
                _turnGoodId = _swap.HomelessGoodId;
            }
            else if (_turn > 0f) _turn = Mathf.MoveTowards(_turn, 0f, _clock.GameDelta / SignBackTime);

            bool isNewSide = _turn >= 0.5f;
            ShowSign(isNewSide ? _turnGoodId : _shelf.GoodId);
            bool isCraved = _craze != null && _craze.Is(_signGoodId);
            UiParts.Show(_busyMark, isCraved || _signBusyTime.Is(_clock.Phase));
            float hop = isCraved ? Mathf.Abs(Mathf.Sin(CrazeRate * (float)(now % CrazeRound))) : 0f;
            Vector3 size = isCraved ? _markSize * (CrazeSize + CrazeHop * hop) : _markSize;
            if (_markPlace.localScale != size) _markPlace.localScale = size;
            float degrees = 180f * (isNewSide ? _turn - 1f : _turn);
            _signPlace.localRotation = _signRotation * Quaternion.Euler(degrees, 0f, 0f);
            _signPlace.localScale = _signSize * (1f + SignBounce * Hump(_signBounce, now));

            // The goods on the shelf say what it sells. The sign is only for the moment of changing them.
            UiParts.Show(_signObject, _turn > 0f || _signBounce.Progress(now) < 1f);
        }

        private void ShowSign(string goodId)
        {
            if (_signGoodId == goodId) return;

            _signGoodId = goodId;
            GoodModel model = GoodModel.Find(_models, goodId);
            if (model != null) _sign.sharedMaterial = model.SignMaterial;
            _signBusyTime = _visuals.TryGetGood(goodId, out ItemVisuals.GoodVisual visual) ? visual.BusyTime : BusyTime.None;
            _signIcon.sprite = IconOf(goodId);
            if (_signIcon.sprite == null) return;

            // The sign is a stretched cube, and the picture on it must not be stretched.
            float size = SignIconHeight / _signIcon.sprite.bounds.size.y;
            _signIcon.transform.localScale = new Vector3(size / _signSize.x, size / _signSize.y, 1f);
        }

        private Sprite IconOf(string goodId) =>
            _visuals.TryGetGood(goodId, out ItemVisuals.GoodVisual good) ? good.Icon : null;

        // While the player holds goods without a shelf, every shelf that would take them shows them: design/gdd/unlocks.md, core rule 14.
        private void UpdateIcon(double now)
        {
            CameraPose pose = _camera.Pose;
            string goodId = _swap.IsOffered(_shelf) ? _swap.HomelessGoodId : _shelf.GoodId;
            if (_iconGoodId != goodId)
            {
                _iconGoodId = goodId;
                _iconSprite = IconOf(goodId);
                _icon.sprite = _iconSprite;
            }

            bool isShown = _shelf.Level != StockLevel.Stocked && _iconSprite != null && pose.VerticalFov > 0f;
            _icon.enabled = isShown;
            if (!isShown) return;

            bool isEmpty = _shelf.Level == StockLevel.Empty;
            float bob = isEmpty ? BobHeight * (0.5f - 0.5f * Mathf.Cos(BobAngle(now))) : 0f;
            Billboard.Place(_icon, _iconPlace, pose, _screen, isEmpty ? EmptyIconWidth : LowIconWidth, bob);
        }

        private static float BobAngle(double now) => 2f * Mathf.PI * (float)(now % BobTime) / BobTime;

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

        // The shelf is bare, so no unit is lost with the old models.
        private void OnGoodChanged(ShelfGoodChanged changed)
        {
            if (changed.ShelfId != _shelf.Id) return;

            foreach (Slot slot in _slots)
            {
                if (Application.isPlaying) Destroy(slot.Item.gameObject);
                else DestroyImmediate(slot.Item.gameObject);
            }

            CreateItems();
            _turn = 0f;
            _signBounce = new TimedMotion(_clock.GameTime, SignBounceTime);
        }

        private struct Slot
        {
            public Transform Item;
            public GameObject Object;

            // From the slot origin.
            public Vector3 Place;
            public Quaternion Turn;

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
