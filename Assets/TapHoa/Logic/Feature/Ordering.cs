using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The <see cref="IOrdering"/> of the game, its part of the save file and its count for the money rules. It owns
    /// every unit on order and at the door. Rules: design/gdd/ordering.md; ADR-0009, sections 1, 3 and 8. Main thread
    /// only. A frame without a change allocates nothing.
    /// </summary>
    /// <example><code>
    /// var ordering = new Ordering(catalog, wallet, clock, saveService, shelves, tuning, json, log);
    /// saveService.Register(ordering);
    /// ordering.Tick(); // each frame, after the clock
    /// </code></example>
    public sealed class Ordering : IOrdering, IDoorBoxLoad, IGiftBoxSink, IStockSource, ISaveSection
    {
        private const int Version = 1;
        private const int NoSlot = -1;

        private readonly IItemCatalog _catalog;
        private readonly IWallet _wallet;
        private readonly IGameClock _clock;
        private readonly ISaveService _saveService;
        private readonly ITuned<OrderingTuning> _tuning;
        private readonly IUnlocks _unlocks;
        private readonly StockedGoods _stockedGoods;
        private readonly IJson _json;
        private readonly ILog _log;
        private readonly IShelfKinds _kinds;

        // By ArriveAt, then by ID: the order in which they come.
        private readonly List<Order> _orders = new List<Order>();
        private readonly List<DoorBox> _doorBoxes = new List<DoorBox>();
        private readonly List<IncomingBox> _incoming = new List<IncomingBox>();

        // Trips whose courier has not appeared yet, the first one in front.
        private readonly List<DeliveryTrip> _trips = new List<DeliveryTrip>();

        private int _nextOrderId;

        // Boxes that landed up to this game time were announced.
        private double _landedUntil;

        /// <summary>
        /// Makes an empty door. The number of places stays as it is now, because the scene has fixed places.
        /// </summary>
        public Ordering(
            IItemCatalog catalog, IWallet wallet, IGameClock clock, ISaveService saveService, IUnlocks unlocks,
            ITuned<OrderingTuning> tuning, IJson json, ILog log, IShelfKinds kinds = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _unlocks = unlocks ?? throw new ArgumentNullException(nameof(unlocks));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _kinds = kinds;
            _stockedGoods = new StockedGoods(catalog, nameof(Ordering), log);
            MaxDoorBoxes = tuning.Value.MaxDoorBoxes;
        }

        /// <inheritdoc/>
        public event Action<OrderPlacedInfo> OrderPlaced;

        /// <inheritdoc/>
        public event Action<DeliveryTrip> CourierArriving;

        /// <inheritdoc/>
        public event Action<DoorBoxInfo> BoxArrived;

        /// <inheritdoc/>
        public event Action<DoorBoxInfo> BoxLanded;

        /// <inheritdoc/>
        public event Action<int> DoorBoxTaken;

        /// <inheritdoc/>
        public event Action<DoorBoxInfo> DoorBoxReturned;

        /// <inheritdoc/>
        public int MaxDoorBoxes { get; }

        /// <inheritdoc/>
        public int UsedDoorSlots => _orders.Count + _doorBoxes.Count;

        /// <inheritdoc/>
        public IReadOnlyList<DoorBox> DoorBoxes => _doorBoxes;

        /// <inheritdoc/>
        public IReadOnlyList<IncomingBox> Incoming => _incoming;

        /// <inheritdoc/>
        public string Key => "orders";

        /// <inheritdoc/>
        public int LoadOrder => 50;

        /// <summary>False: goods from one file and money from another could double them.</summary>
        public bool CanRestoreFromBackup => false;

        /// <inheritdoc/>
        public OrderResult CanOrder(string goodId) => CanOrder(goodId, out _);

        /// <inheritdoc/>
        public int BoxCostOf(string goodId) => _catalog.TryGetGood(goodId, out GoodDef good) ? CostOf(good) : 0;

        /// <inheritdoc/>
        public OrderResult TryOrder(string goodId)
        {
            OrderResult result = CanOrder(goodId, out GoodDef good);
            if (result != OrderResult.Ok) return result;
            if (!_wallet.TrySpend(CostOf(good), MoneyReason.Restock)) return OrderResult.NotEnoughMoney;

            // Nothing below may fail: the box is paid.
            var box = new BoxData(good.Id, good.UnitsPerBox, good.BuyPrice, opened: false);
            var order = new Order(_nextOrderId++, box, _clock.GameTime + _tuning.Value.DeliveryTime);
            Insert(JoinTrip(order));
            OrderPlaced?.Invoke(new OrderPlacedInfo(order.Id, good.Id, order.ArriveAt));
            return OrderResult.Ok;
        }

        /// <inheritdoc/>
        public bool TryTakeBox(int slot, out BoxData box)
        {
            box = default;
            if (!CheckLoaded(nameof(TryTakeBox))) return false;

            int index = FindBox(slot);
            if (index < 0 || !Deadline.IsReached(_clock.GameTime, _doorBoxes[index].LandsAt))
            {
                _log.Warning($"Ordering: no box to take at slot {slot}");
                return false;
            }

            box = _doorBoxes[index].Box;
            _doorBoxes.RemoveAt(index);
            DoorBoxTaken?.Invoke(slot);
            return true;
        }

        /// <inheritdoc/>
        public bool TryReturnBox(BoxData box, out int slot)
        {
            slot = NoSlot;
            if (!CheckLoaded(nameof(TryReturnBox)) || !TryPlace(box, out slot)) return false;

            DoorBoxReturned?.Invoke(new DoorBoxInfo(slot, box.GoodId));
            return true;
        }

        /// <inheritdoc/>
        public bool TryPlaceLoaded(BoxData box) => TryPlace(box, out _);

        /// <summary>Puts a free, full box to the first free slot, without a courier. For the safety net.</summary>
        public void GiveBox(string goodId)
        {
            if (!_catalog.TryGetGood(goodId, out GoodDef good)
                || !TryPlace(new BoxData(good.Id, good.UnitsPerBox, 0, opened: false), out _))
            {
                _log.Warning($"Ordering: could not give a box of {goodId}");
            }
        }

        /// <inheritdoc/>
        public void AddStockTo(StockCount total)
        {
            foreach (Order order in _orders) total.Add(order.Box.GoodId, order.Box.Count);
            foreach (DoorBox box in _doorBoxes) total.Add(box.Box.GoodId, box.Box.Count);
        }

        /// <summary>
        /// Sends the couriers and lets the boxes arrive and land. Call it once per frame, after the clock.
        /// </summary>
        /// <example><code>ordering.Tick();</code></example>
        public void Tick()
        {
            if (!_saveService.IsLoaded) return;

            double now = _clock.GameTime;
            SendCouriers(now);
            Arrive(now);
            Land(now);
            UpdateIncoming();
        }

        /// <inheritdoc/>
        public string Capture()
        {
            var data = new OrdersSaveData
            {
                v = Version, next_order = _nextOrderId, orders = new OrderSaveData[_orders.Count],
                boxes = new DoorBoxSaveData[_doorBoxes.Count],
            };
            for (int i = 0; i < _orders.Count; i++)
            {
                data.orders[i] = new OrderSaveData { id = _orders[i].Id, arrive_at = _orders[i].ArriveAt };
                data.orders[i].Copy(_orders[i].Box);
            }

            for (int i = 0; i < _doorBoxes.Count; i++)
            {
                data.boxes[i] = new DoorBoxSaveData { slot = _doorBoxes[i].Slot };
                data.boxes[i].Copy(_doorBoxes[i].Box);
            }

            return _json.Write(data);
        }

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out OrdersSaveData data) || data.v != Version
                || data.orders == null || data.boxes == null)
            {
                return false;
            }

            Clear();
            _nextOrderId = Math.Max(data.next_order, 0);
            foreach (OrderSaveData saved in data.orders)
            {
                _nextOrderId = Math.Max(_nextOrderId, saved.id == int.MaxValue ? saved.id : saved.id + 1);
                if (_stockedGoods.TryRead(saved, report, out BoxData box))
                {
                    Insert(new Order(saved.id, box, FixArriveAt(saved.arrive_at)));
                }
            }

            LoadBoxes(data.boxes, report);
            MakeTrips();
            return true;
        }

        /// <summary>One box of the first goods waits at the door.</summary>
        public void SetNewGame()
        {
            Clear();
            string goodId = _tuning.Value.FirstBoxGoodId;
            if (_catalog.TryGetGood(goodId, out GoodDef good))
            {
                TryPlace(new BoxData(good.Id, good.UnitsPerBox, good.BuyPrice, opened: false), out _);
            }
            else
            {
                _log.Warning($"Ordering: a new shop has no first box, there is no {goodId}");
            }
        }

        /// <summary>Nothing is on order and at the door. The safety net of the money helps a player who is stuck.</summary>
        public void SetDamaged() => Clear();

        private OrderResult CanOrder(string goodId, out GoodDef good)
        {
            good = null;
            if (!_saveService.IsLoaded) return OrderResult.NotLoaded;
            if (!_catalog.TryGetGood(goodId, out good) || good.Discontinued) return OrderResult.Discontinued;
            if (!_unlocks.IsOpen(good.PackId)) return OrderResult.Locked;
            if (UsedDoorSlots >= MaxDoorBoxes) return OrderResult.DoorFull;
            return _wallet.Balance < CostOf(good) ? OrderResult.NotEnoughMoney : OrderResult.Ok;
        }

        // The box itself keeps the usual price: that is what its goods are worth.
        private int CostOf(GoodDef good) =>
            Math.Max(1, good.BuyPrice - (_kinds?.SavingOf(good.Id) ?? 0)) * good.UnitsPerBox;

        private void SendCouriers(double now)
        {
            while (_trips.Count > 0 && Deadline.IsReached(now, _trips[0].FirstArriveAt - _tuning.Value.RideIn))
            {
                DeliveryTrip trip = _trips[0];
                _trips.RemoveAt(0);
                CourierArriving?.Invoke(trip);
            }
        }

        private void Arrive(double now)
        {
            while (_orders.Count > 0 && Deadline.IsReached(now, _orders[0].ArriveAt))
            {
                Order order = _orders[0];
                int slot = FindFreeSlot();
                if (slot == NoSlot)
                {
                    // The courier leaves without it. It stands there as soon as there is a place.
                    for (int i = 0; i < _orders.Count && Deadline.IsReached(now, _orders[i].ArriveAt); i++)
                    {
                        _orders[i] = _orders[i].WithoutTrip();
                    }

                    return;
                }

                _orders.RemoveAt(0);
                bool hasCourier = order.TripAt != DoorBox.NoTrip;
                AddBox(new DoorBox(slot, order.Box, hasCourier ? order.LandsAt : now, order.TripAt));
                BoxArrived?.Invoke(new DoorBoxInfo(slot, order.Box.GoodId));
            }
        }

        private void Land(double now)
        {
            double before = _landedUntil;
            _landedUntil = now;
            for (int i = 0; i < _doorBoxes.Count; i++)
            {
                DoorBox box = _doorBoxes[i];
                bool isNew = box.TripAt != DoorBox.NoTrip && !Deadline.IsReached(before, box.LandsAt)
                    && Deadline.IsReached(now, box.LandsAt);
                if (isNew) BoxLanded?.Invoke(new DoorBoxInfo(box.Slot, box.Box.GoodId));
            }
        }

        // The n-th box on the way gets the n-th free slot.
        private void UpdateIncoming()
        {
            _incoming.Clear();
            int slot = 0;
            foreach (Order order in _orders)
            {
                if (order.TripAt == DoorBox.NoTrip) continue;

                while (slot < MaxDoorBoxes && FindBox(slot) >= 0) slot++;
                if (slot >= MaxDoorBoxes) return;

                _incoming.Add(new IncomingBox(slot++, order.Box, order.LandsAt, order.TripAt));
            }
        }

        // Puts the order on the last trip that has not left, or on a new one. Orders come in the order of ArriveAt.
        private Order JoinTrip(Order order)
        {
            OrderingTuning tuning = _tuning.Value;
            int last = _trips.Count - 1;
            bool isNew = last < 0 || order.ArriveAt >= _trips[last].FirstArriveAt + tuning.BatchWindow;
            double tripAt = isNew ? order.ArriveAt : _trips[last].FirstArriveAt;
            int place = isNew ? 0 : _trips[last].OrderCount;
            double landsAt = Math.Max(order.ArriveAt, tripAt + place * (double)tuning.DropInterval);
            var trip = new DeliveryTrip(tripAt, landsAt + tuning.LeaveDelay, place + 1);
            if (isNew) _trips.Add(trip);
            else _trips[last] = trip;

            return order.WithTrip(tripAt, landsAt);
        }

        // Orders whose time is over get no courier.
        private void MakeTrips()
        {
            _trips.Clear();
            for (int i = 0; i < _orders.Count; i++)
            {
                if (!Deadline.IsReached(_clock.GameTime, _orders[i].ArriveAt)) _orders[i] = JoinTrip(_orders[i]);
            }
        }

        private void LoadBoxes(DoorBoxSaveData[] saved, LoadReport report)
        {
            // First those that can stay where they were, so a wrong slot never moves a right one.
            var homeless = new List<BoxData>();
            foreach (DoorBoxSaveData entry in saved)
            {
                if (!_stockedGoods.TryRead(entry, report, out BoxData box)) continue;

                bool canStay = entry.slot >= 0 && entry.slot < MaxDoorBoxes && FindBox(entry.slot) < 0;
                if (canStay) AddBox(new DoorBox(entry.slot, box, _clock.GameTime, DoorBox.NoTrip));
                else homeless.Add(box);
            }

            foreach (BoxData box in homeless)
            {
                int slot = FindFreeSlot();
                if (slot != NoSlot) AddBox(new DoorBox(slot, box, _clock.GameTime, DoorBox.NoTrip));
                else Insert(new Order(TakeOrderId(), box, _clock.GameTime));
            }
        }

        private int TakeOrderId() => _nextOrderId == int.MaxValue ? _nextOrderId : _nextOrderId++;

        // Also when the clock was set back: an order never comes later than a new one would.
        private double FixArriveAt(double arriveAt)
        {
            double latest = _clock.GameTime + _tuning.Value.DeliveryTime;
            return arriveAt <= latest && !double.IsInfinity(arriveAt) ? arriveAt : latest;
        }

        // Keeps a place for each box on order.
        private bool TryPlace(BoxData box, out int slot)
        {
            slot = UsedDoorSlots < MaxDoorBoxes ? FindFreeSlot() : NoSlot;
            if (slot == NoSlot) return false;

            AddBox(new DoorBox(slot, box, _clock.GameTime, DoorBox.NoTrip));
            return true;
        }

        private void AddBox(DoorBox box)
        {
            int index = 0;
            while (index < _doorBoxes.Count && _doorBoxes[index].Slot < box.Slot) index++;
            _doorBoxes.Insert(index, box);
        }

        private int FindFreeSlot()
        {
            // The list is sorted by slot, so the first difference is a hole.
            int slot = 0;
            while (slot < _doorBoxes.Count && _doorBoxes[slot].Slot == slot) slot++;
            return slot < MaxDoorBoxes ? slot : NoSlot;
        }

        private int FindBox(int slot)
        {
            for (int i = 0; i < _doorBoxes.Count; i++)
            {
                if (_doorBoxes[i].Slot == slot) return i;
            }

            return -1;
        }

        private void Insert(Order order)
        {
            int index = _orders.Count;
            while (index > 0 && order.IsBefore(_orders[index - 1])) index--;
            _orders.Insert(index, order);
        }

        private void Clear()
        {
            _orders.Clear();
            _doorBoxes.Clear();
            _incoming.Clear();
            _trips.Clear();
            _nextOrderId = 0;
            _landedUntil = _clock.GameTime;
        }

        // No caller expects this, so it is logged.
        private bool CheckLoaded(string command)
        {
            if (_saveService.IsLoaded) return true;

            _log.Warning($"Ordering: {command} before the game is loaded");
            return false;
        }

        private readonly struct Order
        {
            public readonly int Id;
            public readonly BoxData Box;
            public readonly double ArriveAt;
            public readonly double TripAt;
            public readonly double LandsAt;

            public Order(int id, BoxData box, double arriveAt)
                : this(id, box, arriveAt, DoorBox.NoTrip, arriveAt)
            {
            }

            private Order(int id, BoxData box, double arriveAt, double tripAt, double landsAt)
            {
                Id = id;
                Box = box;
                ArriveAt = arriveAt;
                TripAt = tripAt;
                LandsAt = landsAt;
            }

            public Order WithTrip(double tripAt, double landsAt) => new Order(Id, Box, ArriveAt, tripAt, landsAt);

            public Order WithoutTrip() => new Order(Id, Box, ArriveAt);

            public bool IsBefore(Order other) =>
                ArriveAt < other.ArriveAt || (ArriveAt == other.ArriveAt && Id < other.Id);
        }
    }
}
