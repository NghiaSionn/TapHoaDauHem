using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What <see cref="CarryStack"/> has to know about the shop. Immutable.</summary>
    /// <example><code>var places = new CarryPlaces("spot_delivery", boxSpots, shelfBySpot);</code></example>
    public sealed class CarryPlaces
    {
        /// <summary>Copies the data.</summary>
        /// <param name="deliverySpotId">The ring at the door. Null when the shop has none.</param>
        /// <param name="boxSpots">Where the boxes stand at the door, in metres on the floor, slot 0 first.</param>
        /// <param name="shelfBySpot">The shelf ID for the spot in front of each shelf.</param>
        public CarryPlaces(
            string deliverySpotId, IReadOnlyList<Vector2> boxSpots, IReadOnlyDictionary<string, string> shelfBySpot)
        {
            DeliverySpotId = deliverySpotId;
            BoxSpots = new List<Vector2>(boxSpots ?? throw new ArgumentNullException(nameof(boxSpots)));
            ShelfBySpot = new Dictionary<string, string>(
                shelfBySpot ?? throw new ArgumentNullException(nameof(shelfBySpot)), StringComparer.Ordinal);
        }

        internal string DeliverySpotId { get; }

        internal List<Vector2> BoxSpots { get; }

        internal Dictionary<string, string> ShelfBySpot { get; }
    }

    /// <summary>
    /// The <see cref="ICarryStack"/> of the game, its part of the save file and its count for the money rules. It owns
    /// every unit in the hands. The events of the rings are only noted: all work happens in <see cref="Tick"/>. Rules:
    /// design/gdd/carry-stock.md; ADR-0009, sections 4, 5 and 8. Main thread only. A frame allocates nothing.
    /// </summary>
    /// <example><code>
    /// var carry = new CarryStack(ordering, ordering, shelves, rings, shopkeeper, clock, saves, catalog, places, tuning,
    ///     json, log);
    /// carry.Tick(); // each frame, after the rings, the ordering and the shelves
    /// </code></example>
    public sealed class CarryStack : ICarryStack, IStockSource, ISaveSection
    {
        private const int Version = 1;

        private readonly IOrdering _ordering;
        private readonly IDoorBoxLoad _doorLoad;
        private readonly IShelves _shelves;
        private readonly IInteractionRings _rings;
        private readonly IShopkeeper _shopkeeper;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly CarryPlaces _places;
        private readonly ITuned<CarryTuning> _tuning;
        private readonly StockedGoods _stockedGoods;
        private readonly IJson _json;
        private readonly ILog _log;

        // The lowest first. Both lists always have the same length.
        private readonly List<BoxData> _boxes = new List<BoxData>();
        private readonly List<bool> _isGoingBack = new List<bool>();

        // By door slot. A locked box cannot be picked up, or it would jump back into the hands that put it down.
        private readonly bool[] _isLocked;

        private double _nextReturnAt;
        private double _nextStockAt;
        private bool _isAtShelf;
        private bool _isFirstTick = true;

        /// <summary>Makes empty hands and listens to the rings.</summary>
        public CarryStack(
            IOrdering ordering, IDoorBoxLoad doorLoad, IShelves shelves, IInteractionRings rings,
            IShopkeeper shopkeeper, IGameClock clock, ISaveService saves, IItemCatalog catalog, CarryPlaces places,
            ITuned<CarryTuning> tuning, IJson json, ILog log)
        {
            _ordering = ordering ?? throw new ArgumentNullException(nameof(ordering));
            _doorLoad = doorLoad ?? throw new ArgumentNullException(nameof(doorLoad));
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _rings = rings ?? throw new ArgumentNullException(nameof(rings));
            _shopkeeper = shopkeeper ?? throw new ArgumentNullException(nameof(shopkeeper));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            _places = places ?? throw new ArgumentNullException(nameof(places));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _stockedGoods = new StockedGoods(catalog, nameof(CarryStack), log);
            _isLocked = new bool[ordering.MaxDoorBoxes];

            _rings.Entered += OnEntered;
            _rings.Exited += OnExited;
        }

        /// <inheritdoc/>
        public event Action<BoxPickedInfo> BoxPickedUp;

        /// <inheritdoc/>
        public event Action<ItemFlewInfo> ItemFlew;

        /// <inheritdoc/>
        public event Action<BoxEmptiedInfo> BoxEmptied;

        /// <inheritdoc/>
        public event Action<BoxDroppedInfo> BoxDropped;

        /// <inheritdoc/>
        public event Action<string> ReturnRejected;

        /// <inheritdoc/>
        public IReadOnlyList<BoxData> Boxes => _boxes;

        /// <inheritdoc/>
        public string Key => "carry";

        /// <summary>After the door, which takes the boxes that do not fit in the hands.</summary>
        public int LoadOrder => 60;

        /// <summary>False: goods from one file and money from another could double them.</summary>
        public bool CanRestoreFromBackup => false;

        /// <inheritdoc/>
        public bool TryGetNextBox(out BoxData box)
        {
            int index = FindNextBox(goodId: null);
            box = index < 0 ? default : _boxes[index];
            return index >= 0;
        }

        /// <inheritdoc/>
        public bool IsBoxLocked(int doorSlot) => _isLocked[doorSlot];

        /// <inheritdoc/>
        public void AddStockTo(StockCount total)
        {
            foreach (BoxData box in _boxes) total.Add(box.GoodId, box.Count);
        }

        /// <summary>Puts boxes back, picks one up and fills shelves. Call it once per frame.</summary>
        /// <example><code>carry.Tick();</code></example>
        public void Tick()
        {
            if (!_saves.IsLoaded || _clock.IsPaused) return;

            double now = _clock.GameTime;
            bool isAtDoor = IsAtDoor();
            if (_isFirstTick)
            {
                _isFirstTick = false;
                if (isAtDoor) LockAllBoxes();
            }

            ReturnBoxes(now);
            if (isAtDoor) PickUp(now);
            FillShelves(now);
        }

        /// <inheritdoc/>
        public string Capture()
        {
            var data = new CarrySaveData { v = Version, boxes = new BoxSaveData[_boxes.Count] };
            for (int i = 0; i < _boxes.Count; i++)
            {
                data.boxes[i] = new BoxSaveData();
                data.boxes[i].Copy(_boxes[i]);
            }

            return _json.Write(data);
        }

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out CarrySaveData data) || data.v != Version || data.boxes == null) return false;

            Clear();
            foreach (BoxSaveData saved in data.boxes)
            {
                if (!_stockedGoods.TryRead(saved, report, out BoxData box)) continue;

                if (_boxes.Count < _tuning.Value.MaxCarry) AddOnTop(box);
                else if (!_doorLoad.TryPlaceLoaded(box)) StockedGoods.Refund(box, report);
            }

            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame() => Clear();

        /// <inheritdoc/>
        public void SetDamaged() => Clear();

        private void ReturnBoxes(double now)
        {
            int index = _isGoingBack.LastIndexOf(true);
            while (index >= 0 && Deadline.IsReached(now, _nextReturnAt))
            {
                _nextReturnAt += _tuning.Value.ReturnInterval;
                BoxData box = _boxes[index];
                if (!_ordering.TryReturnBox(box, out int slot))
                {
                    // One refusal ends the visit, so the player hears it once.
                    KeepAll();
                    ReturnRejected?.Invoke(box.GoodId);
                    return;
                }

                RemoveAt(index);
                _isLocked[slot] = true;
                BoxDropped?.Invoke(new BoxDroppedInfo(box.GoodId, slot, index));
                index = _isGoingBack.LastIndexOf(true);
            }
        }

        private void PickUp(double now)
        {
            if (_boxes.Count >= _tuning.Value.MaxCarry) return;

            int nearest = -1;
            float radius = _tuning.Value.PickRadius;
            float best = radius * radius;
            IReadOnlyList<DoorBox> boxes = _ordering.DoorBoxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                int slot = boxes[i].Slot;
                if (_isLocked[slot] || slot >= _places.BoxSpots.Count
                    || !Deadline.IsReached(now, boxes[i].LandsAt)) continue;

                float distance = Vector2.DistanceSquared(_shopkeeper.Position, _places.BoxSpots[slot]);
                if (distance >= best) continue;

                best = distance;
                nearest = slot;
            }

            if (nearest < 0 || !_ordering.TryTakeBox(nearest, out BoxData box)) return;

            AddOnTop(box);
            BoxPickedUp?.Invoke(new BoxPickedInfo(box.GoodId, nearest, _boxes.Count - 1));
        }

        // The next moment is counted from the last one and not from this frame, or 30 fps would slow the rhythm down.
        private void FillShelves(double now)
        {
            bool wasAtShelf = _isAtShelf;
            _isAtShelf = IsAtShelf();
            if (!_isAtShelf) return;

            if (!wasAtShelf) _nextStockAt = now;
            while (Deadline.IsReached(now, _nextStockAt))
            {
                _nextStockAt += _tuning.Value.StockInterval;
                StockOne();
            }
        }

        private void StockOne()
        {
            if (!TryFindWork(out ShelfInfo shelf, out int index)) return;

            BoxData box = _boxes[index];
            if (!_shelves.TryStock(shelf.Id, box.GoodId, box.UnitCost, out int slot)) return;

            bool isEmpty = box.Count == 1;
            if (isEmpty) RemoveAt(index);
            else _boxes[index] = new BoxData(box.GoodId, box.Count - 1, box.UnitCost, opened: true);

            ItemFlew?.Invoke(new ItemFlewInfo(box.GoodId, shelf.Id, slot, index));
            if (isEmpty) BoxEmptied?.Invoke(new BoxEmptiedInfo(box.GoodId, index));
        }

        // The nearest shelf that has space for goods in the hands.
        private bool TryFindWork(out ShelfInfo shelf, out int boxIndex)
        {
            boxIndex = -1;
            shelf = null;
            IReadOnlyList<string> inside = _rings.InsideSpots;
            for (int i = 0; i < inside.Count; i++)
            {
                shelf = FindShelf(inside[i]);
                if (shelf == null || shelf.FreeSpace <= 0) continue;

                boxIndex = FindNextBox(shelf.GoodId);
                if (boxIndex >= 0) return true;
            }

            return false;
        }

        private ShelfInfo FindShelf(string spotId)
        {
            if (!_places.ShelfBySpot.TryGetValue(spotId, out string shelfId)) return null;

            IReadOnlyList<ShelfInfo> shelves = _shelves.All;
            for (int i = 0; i < shelves.Count; i++)
            {
                if (shelves[i].Id == shelfId) return shelves[i];
            }

            return null;
        }

        // An opened box first, then the highest. Null means any goods.
        private int FindNextBox(string goodId)
        {
            int found = -1;
            for (int i = _boxes.Count - 1; i >= 0; i--)
            {
                if (goodId != null && _boxes[i].GoodId != goodId) continue;
                if (_boxes[i].Opened) return i;
                if (found < 0) found = i;
            }

            return found;
        }

        private bool IsAtDoor()
        {
            IReadOnlyList<string> inside = _rings.InsideSpots;
            for (int i = 0; i < inside.Count; i++)
            {
                if (inside[i] == _places.DeliverySpotId) return true;
            }

            return false;
        }

        private bool IsAtShelf()
        {
            IReadOnlyList<string> inside = _rings.InsideSpots;
            for (int i = 0; i < inside.Count; i++)
            {
                if (_places.ShelfBySpot.ContainsKey(inside[i])) return true;
            }

            return false;
        }

        private void LockAllBoxes()
        {
            IReadOnlyList<DoorBox> boxes = _ordering.DoorBoxes;
            for (int i = 0; i < boxes.Count; i++) _isLocked[boxes[i].Slot] = true;
        }

        private void AddOnTop(BoxData box)
        {
            _boxes.Add(box);
            _isGoingBack.Add(false);
        }

        private void RemoveAt(int index)
        {
            _boxes.RemoveAt(index);
            _isGoingBack.RemoveAt(index);
        }

        private void KeepAll()
        {
            for (int i = 0; i < _isGoingBack.Count; i++) _isGoingBack[i] = false;
        }

        private void Clear()
        {
            _boxes.Clear();
            _isGoingBack.Clear();
        }

        private void OnEntered(SpotEvent spot)
        {
            if (spot.Kind != SpotKind.Delivery || spot.CausedByLock) return;

            _nextReturnAt = _clock.GameTime;

            // A closed box stays in the hands, unless no shelf can take what is in it now.
            bool hasBareShelf = _shelves.HasBareShelf();
            for (int i = 0; i < _boxes.Count; i++)
            {
                _isGoingBack[i] = _boxes[i].Opened || !hasBareShelf && _shelves.FindShelfOf(_boxes[i].GoodId) == null;
            }

            // One such box is enough for a bare shelf. The other would only keep the hands full.
            if (hasBareShelf && _boxes.Count > 1 && AreAllClosedWithoutShelf()) _isGoingBack[_boxes.Count - 1] = true;
        }

        private bool AreAllClosedWithoutShelf()
        {
            for (int i = 0; i < _boxes.Count; i++)
            {
                if (_boxes[i].Opened || _shelves.FindShelfOf(_boxes[i].GoodId) != null) return false;
            }

            return true;
        }

        private void OnExited(SpotEvent spot)
        {
            if (spot.Kind != SpotKind.Delivery) return;

            KeepAll();
            if (!spot.CausedByLock) Array.Clear(_isLocked, 0, _isLocked.Length);
        }
    }
}
