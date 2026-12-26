using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The <see cref="IShelves"/> of the game, its part of the save file and its count for the money rules. It owns every
    /// unit on a shelf and in the hand of a customer. Rules: design/gdd/shelves.md; ADR-0009, sections 1, 2 and 8. Main
    /// thread only. A frame without a change allocates nothing.
    /// </summary>
    /// <example><code>
    /// var shelves = new Shelves(defs, catalog, clock, saveService, tuning, shared, json, log);
    /// saveService.Register(shelves);
    /// shelves.Tick(); // each frame, after the clock
    /// </code></example>
    public sealed class Shelves : IShelves, ISaveSection, IStockSource
    {
        private const int Version = 1;
        private const int NoSlot = -1;

        // Every shelf of the scene, and the ones that the shop has now.
        private readonly Shelf[] _everyShelf;
        private readonly List<Shelf> _shelves = new List<Shelf>();
        private readonly List<ShelfInfo> _infos = new List<ShelfInfo>();
        private readonly Dictionary<string, Shelf> _byId = new Dictionary<string, Shelf>(StringComparer.Ordinal);
        private readonly IItemCatalog _catalog;
        private readonly IGameClock _clock;
        private readonly ISaveService _saveService;
        private readonly ITuned<ShelfTuning> _tuning;
        private readonly ITuned<SharedTuning> _shared;
        private readonly IJson _json;
        private readonly ILog _log;
        private readonly IShopSize _size;
        private readonly ExtraShelves _extras;
        private readonly int _fixedCount;

        private int _nextTicketId = 1;

        /// <summary>Makes empty shelves. Their size stays as it is now, because the models have fixed slots.</summary>
        /// <exception cref="ArgumentException">Two shelves have the same ID.</exception>
        /// <example><code>
        /// var shelves = new Shelves(defs, catalog, clock, saveService, tuning, shared, json, log);
        /// </code></example>
        public Shelves(
            IReadOnlyList<ShelfDef> defs, IItemCatalog catalog, IGameClock clock, ISaveService saveService,
            ITuned<ShelfTuning> tuning, ITuned<SharedTuning> shared, IJson json, ILog log,
            IShopSize size = null, ExtraShelves extras = null)
        {
            if (defs == null) throw new ArgumentNullException(nameof(defs));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _shared = shared ?? throw new ArgumentNullException(nameof(shared));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _size = size;
            _extras = extras;
            _fixedCount = defs.Count - (extras?.SlotCount ?? 0);
            if (_fixedCount < 0) throw new ArgumentException("There are fewer shelves than places", nameof(defs));

            _everyShelf = new Shelf[defs.Count];
            for (int i = 0; i < _everyShelf.Length; i++)
            {
                _everyShelf[i] = new Shelf(defs[i], tuning.Value.Capacity);
                if (!_byId.TryAdd(defs[i].Id, _everyShelf[i]))
                {
                    throw new ArgumentException($"Two shelves have the ID {defs[i].Id}", nameof(defs));
                }
            }

            All = _infos.AsReadOnly();
            Clear();
        }

        /// <inheritdoc/>
        public IReadOnlyList<ShelfInfo> All { get; }

        /// <inheritdoc/>
        public string Key => "shelves";

        /// <inheritdoc/>
        public int LoadOrder => 40;

        /// <summary>False: goods from one file and money from another could double them.</summary>
        public bool CanRestoreFromBackup => false;

        /// <inheritdoc/>
        public event Action<ShelfGoodChanged> GoodChanged;

        /// <inheritdoc/>
        public event Action<ShelfStocked> Stocked;

        /// <inheritdoc/>
        public event Action<ShelfTaken> Taken;

        /// <inheritdoc/>
        public event Action<ShelfLevelChanged> LevelChanged;

        /// <inheritdoc/>
        public event Action<string> Filled;

        /// <inheritdoc/>
        public event Action<ShelfSlotInfo> ItemLanded;

        /// <inheritdoc/>
        public event Action<string> FullLanded;

        /// <summary>
        /// Lands the units whose flight is over, and follows a new low_stock. Call it once per frame, after the clock.
        /// </summary>
        /// <example><code>shelves.Tick();</code></example>
        public void Tick()
        {
            double now = _clock.GameTime;
            foreach (Shelf shelf in _shelves)
            {
                for (int slot = 0; slot < shelf.Info.OnShelf; slot++)
                {
                    if (!shelf.Flights.IsFlying(slot) || !Deadline.IsReached(now, shelf.Flights.LandsAt(slot))) continue;

                    bool filledShelf = shelf.Flights.End(slot);
                    ItemLanded?.Invoke(new ShelfSlotInfo(shelf.Info.Id, slot));
                    if (filledShelf && shelf.Info.FreeSpace == 0) FullLanded?.Invoke(shelf.Info.Id);
                }

                if (UpdateLevel(shelf)) AnnounceLevel(shelf);
            }
        }

        /// <inheritdoc/>
        public bool TryStock(string shelfId, string goodId, int unitCost, out int slot)
        {
            slot = NoSlot;
            if (!TryFind(nameof(TryStock), shelfId, out Shelf shelf)) return false;

            if (unitCost < 0)
            {
                _log.Warning($"Shelves: {goodId} for {shelfId} has the cost {unitCost}");
                return false;
            }

            // Part of play: a wrong box, and a box with more units than fit. The scene check finds unknown goods.
            ShelfInfo info = shelf.Info;
            if (goodId != info.GoodId || !_catalog.TryGetGood(goodId, out _) || info.FreeSpace == 0) return false;

            slot = info.OnShelf;
            shelf.Lots.AddNewest(1, unitCost);
            info.OnShelf++;
            bool isFull = info.FreeSpace == 0;
            shelf.Flights.Start(slot, _clock.GameTime + _shared.Value.FlyTime, isFull);
            bool hasNewLevel = UpdateLevel(shelf);

            Stocked?.Invoke(new ShelfStocked(info.Id, slot));
            if (hasNewLevel) AnnounceLevel(shelf);
            if (isFull) Filled?.Invoke(info.Id);
            return true;
        }

        /// <inheritdoc/>
        public bool TryTake(string shelfId, out Ticket ticket)
        {
            ticket = default;
            if (!TryFind(nameof(TryTake), shelfId, out Shelf shelf) || shelf.Info.OnShelf == 0) return false;

            ShelfInfo info = shelf.Info;
            ticket = new Ticket(_nextTicketId++, info.Id, info.GoodId, shelf.Lots.TakeOldest());
            shelf.Held.Add(ticket);
            info.Held++;

            // Whichever unit is the oldest, the last slot is the one that gets empty, so there is never a hole.
            int slot = --info.OnShelf;
            bool wasFlying = shelf.Flights.IsFlying(slot);
            shelf.Flights.End(slot);
            bool hasNewLevel = UpdateLevel(shelf);

            Taken?.Invoke(new ShelfTaken(info.Id, slot, wasFlying));
            if (hasNewLevel) AnnounceLevel(shelf);
            return true;
        }

        /// <inheritdoc/>
        public bool MarkSold(Ticket ticket)
        {
            if (!TryUse(nameof(MarkSold), ticket, out Shelf shelf)) return false;

            // Now there is space again, so nothing that lands makes the shelf full.
            shelf.Flights.ForgetFilling();
            return true;
        }

        /// <inheritdoc/>
        public bool PutBack(Ticket ticket)
        {
            if (!TryUse(nameof(PutBack), ticket, out Shelf shelf)) return false;

            shelf.Lots.PutBack(ticket.UnitCost);
            shelf.Info.OnShelf++;
            if (UpdateLevel(shelf)) AnnounceLevel(shelf);
            return true;
        }

        /// <inheritdoc/>
        public bool TrySetGood(string shelfId, string goodId)
        {
            if (!TryFind(nameof(TrySetGood), shelfId, out Shelf shelf)) return false;

            ShelfInfo info = shelf.Info;
            if (!info.IsBare || !_catalog.TryGetGood(goodId, out _) || this.FindShelfOf(goodId) != null) return false;

            string old = info.GoodId;
            info.GoodId = goodId;
            GoodChanged?.Invoke(new ShelfGoodChanged(info.Id, old, goodId));
            return true;
        }

        /// <summary>
        /// Takes the oldest unit of these goods away without a customer. Only between loading and the first frame: it
        /// tells nobody. Returns false when no shelf has any.
        /// </summary>
        /// <param name="goodId">The goods.</param>
        internal bool TrySellAway(string goodId)
        {
            foreach (Shelf shelf in _shelves)
            {
                if (shelf.Info.GoodId != goodId || shelf.Info.OnShelf == 0) continue;

                shelf.Lots.TakeOldest();
                shelf.Info.OnShelf--;
                UpdateLevel(shelf);
                return true;
            }

            return false;
        }

        /// <inheritdoc/>
        public void AddStockTo(StockCount total)
        {
            foreach (Shelf shelf in _shelves)
            {
                total.Add(shelf.Info.GoodId, shelf.Info.OnShelf + shelf.Info.Held);
            }
        }

        /// <summary>
        /// Returns this section's JSON. Units in the hands of customers are written as if they were put back:
        /// customers are not saved.
        /// </summary>
        public string Capture()
        {
            var saved = new List<LotSaveData>();
            var types = new ShelfTypeSaveData[_shelves.Count];
            for (int i = 0; i < types.Length; i++)
            {
                types[i] = new ShelfTypeSaveData { shelf = _shelves[i].Info.Id, good = _shelves[i].Info.GoodId };
            }

            var lots = new ShelfLots();
            foreach (Shelf shelf in _shelves)
            {
                // The newest ticket first, so the oldest unit ends in front.
                lots.CopyFrom(shelf.Lots);
                for (int i = shelf.Held.Count - 1; i >= 0; i--) lots.PutBack(shelf.Held[i].UnitCost);

                for (int i = 0; i < lots.Count; i++)
                {
                    saved.Add(new LotSaveData
                    {
                        shelf = shelf.Info.Id, good = shelf.Info.GoodId, count = lots[i].Units, cost = lots[i].UnitCost,
                    });
                }
            }

            return _json.Write(new ShelfSaveData
            {
                v = Version, lots = saved.ToArray(), types = types, places = _extras?.Write(IdOfExtra),
            });
        }

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out ShelfSaveData data) || data.v != Version || data.lots == null) return false;

            ShelfTypeSaveData[] types = data.types ?? Array.Empty<ShelfTypeSaveData>();
            FindExtras(data.places);
            Clear();
            LoadGoods(types);
            foreach (LotSaveData lot in data.lots) Load(lot, report);
            UpdateAllLevels();
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            FindExtras(null);
            Clear();
            foreach (Shelf shelf in _shelves)
            {
                int units = Math.Min(_tuning.Value.StartStock, shelf.Info.Capacity);
                if (units <= 0 || !_catalog.TryGetGood(shelf.Info.GoodId, out GoodDef good)) continue;

                shelf.Lots.AddNewest(units, good.BuyPrice);
                shelf.Info.OnShelf = units;
            }

            UpdateAllLevels();
        }

        /// <summary>Every shelf is empty. The safety net of the money helps a player who has nothing left.</summary>
        public void SetDamaged()
        {
            FindExtras(null);
            Clear();
            LoadGoods(Array.Empty<ShelfTypeSaveData>());
            UpdateAllLevels();
        }

        // Rules: design/gdd/shelves.md, Edge Cases. Two shelves never sell the same goods. A pack that is still closed is
        // no reason to change a shelf: the player had it open when the file was written.
        private void LoadGoods(ShelfTypeSaveData[] types)
        {
            var isLoaded = new bool[_shelves.Count];
            var used = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _shelves.Count; i++)
            {
                ShelfInfo info = _shelves[i].Info;
                ShelfTypeSaveData saved = Array.Find(types, type => type != null && type.shelf == info.Id);
                if (saved == null) continue;

                isLoaded[i] = _catalog.TryGetGood(saved.good, out _) && used.Add(saved.good);
                if (isLoaded[i]) info.GoodId = saved.good;
                else _log.Warning($"Shelves: {info.Id} cannot sell {saved.good}");
            }

            for (int i = 0; i < _shelves.Count; i++)
            {
                if (!isLoaded[i]) _shelves[i].Info.GoodId = FindUnusedGood(_shelves[i].Info.DefaultGoodId, used);
            }
        }

        private string FindUnusedGood(string defaultGoodId, HashSet<string> used)
        {
            // The usual goods of a new shelf may be of a pack that is still closed.
            bool isUsualOpen = _size == null
                || (_catalog.TryGetGood(defaultGoodId, out GoodDef usual) && CanSell(usual));
            if (isUsualOpen && used.Add(defaultGoodId)) return defaultGoodId;

            foreach (GoodDef good in _catalog.GoodsOnSale)
            {
                if (CanSell(good) && used.Add(good.Id)) return good.Id;
            }

            // The check before a build asks for more open goods than there are shelves.
            _log.Error($"Shelves: no goods are left for the shelf of {defaultGoodId}");
            return defaultGoodId;
        }

        // Goods that have no place any more are paid back at their cost (design/gdd/shelves.md, Edge Cases).
        private void Load(LotSaveData lot, LoadReport report)
        {
            if (lot.count < 0 || lot.cost < 0)
            {
                _log.Warning($"Shelves: dropped a lot of {lot.shelf} with count {lot.count} and cost {lot.cost}");
                return;
            }

            // No price in the game is above what a wallet holds.
            int cost = Math.Min(lot.cost, Wallet.MaxBalance);
            int kept = 0;
            if (lot.shelf != null && _byId.TryGetValue(lot.shelf, out Shelf shelf)
                && lot.good == shelf.Info.GoodId && _catalog.TryGetGood(lot.good, out _))
            {
                kept = Math.Min(lot.count, shelf.Info.FreeSpace);
                if (kept > 0) shelf.Lots.AddNewest(kept, cost);
                shelf.Info.OnShelf += kept;
            }

            report.AddRefund((int)Math.Min((long)(lot.count - kept) * cost, int.MaxValue));
        }

        private bool CanSell(GoodDef good) => _size == null ? good.PackId == null : _size.CanSell(good);

        // The size of the shop is known by now: the wallet and the layout load first.
        private void Clear()
        {
            _shelves.Clear();
            _infos.Clear();
            _byId.Clear();
            int count = _size == null ? _fixedCount : Math.Min(_size.ShelfCount, _fixedCount);
            for (int i = 0; i < count; i++) Show(_everyShelf[i]);

            for (int i = _fixedCount; i < _everyShelf.Length; i++)
            {
                if (!_extras.TryGetCenter(i - _fixedCount, out Vector2 center)) continue;

                ShelfInfo info = _everyShelf[i].Info;
                info.StockSpot = info.PickSpot = center - new Vector2(0f, ExtraShelves.SpotDistance);
                Show(_everyShelf[i]);
            }

            foreach (Shelf shelf in _everyShelf)
            {
                shelf.Lots.Clear();
                shelf.Held.Clear();
                shelf.Flights.Clear();
                shelf.Info.OnShelf = 0;
                shelf.Info.Held = 0;
                shelf.Info.GoodId = shelf.Info.DefaultGoodId;
            }
        }

        private void Show(Shelf shelf)
        {
            _shelves.Add(shelf);
            _infos.Add(shelf.Info);
            _byId.Add(shelf.Info.Id, shelf);
        }

        // The layout loads first, so it knows where the shelves of the player stand.
        private void FindExtras(ShelfPlaceSaveData[] places) =>
            _extras?.Load(places ?? Array.Empty<ShelfPlaceSaveData>(), IdOfExtra);

        private string IdOfExtra(int slot) => _everyShelf[_fixedCount + slot].Info.Id;

        // No caller expects either of these, so both are logged.
        private bool TryFind(string command, string shelfId, out Shelf shelf)
        {
            shelf = null;
            if (!_saveService.IsLoaded)
            {
                _log.Warning($"Shelves: {command} for {shelfId} before the game is loaded");
                return false;
            }

            if (shelfId != null && _byId.TryGetValue(shelfId, out shelf)) return true;

            _log.Warning($"Shelves: {command} for a shelf that does not exist: {shelfId}");
            return false;
        }

        // Takes the ticket out of the hand. Each one works once.
        private bool TryUse(string command, Ticket ticket, out Shelf shelf)
        {
            if (!TryFind(command, ticket.ShelfId, out shelf)) return false;

            for (int i = 0; i < shelf.Held.Count; i++)
            {
                if (shelf.Held[i].Id != ticket.Id) continue;

                shelf.Held.RemoveAt(i);
                shelf.Info.Held--;
                return true;
            }

            _log.Warning($"Shelves: {command} with ticket {ticket.Id} of {ticket.GoodId}, which nobody holds");
            return false;
        }

        private void UpdateAllLevels()
        {
            foreach (Shelf shelf in _shelves) UpdateLevel(shelf);
        }

        private bool UpdateLevel(Shelf shelf)
        {
            ShelfInfo info = shelf.Info;
            StockLevel level = info.OnShelf == 0 ? StockLevel.Empty
                : info.OnShelf < _tuning.Value.LowStock ? StockLevel.Low
                : StockLevel.Stocked;
            if (level == info.Level) return false;

            info.Level = level;
            return true;
        }

        private void AnnounceLevel(Shelf shelf) =>
            LevelChanged?.Invoke(new ShelfLevelChanged(shelf.Info.Id, shelf.Info.Level));

        private sealed class Shelf
        {
            public readonly ShelfInfo Info;
            public readonly ShelfLots Lots = new ShelfLots();
            public readonly ShelfFlights Flights;

            // The oldest ticket first.
            public readonly List<Ticket> Held;

            public Shelf(ShelfDef def, int capacity)
            {
                Info = new ShelfInfo(def, capacity);
                Flights = new ShelfFlights(capacity);
                Held = new List<Ticket>(capacity);
            }
        }
    }
}
