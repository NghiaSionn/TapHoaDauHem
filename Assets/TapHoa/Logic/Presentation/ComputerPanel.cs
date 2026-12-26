using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// The panel of the computer: opens at the computer, lists what can be bought and passes taps on. The game goes on
    /// behind it. Rules: design/gdd/computer-panel.md; ADR-0012, section 2. Main thread only.
    /// </summary>
    /// <example><code>
    /// panel.Press(PanelTab.Goods, "good_noodle"); // the finger comes down
    /// panel.Tap(PanelTab.Goods, "good_noodle");   // and goes up on the same cell: one box is ordered
    /// panel.Tick();                               // every frame, after the checkout
    /// </code></example>
    public sealed class ComputerPanel : IComputerPanel
    {
        /// <summary>The ID of the cell with the bigger shop. No goods and no pack have it.</summary>
        public const string TierCellId = "shop_tier";

        private readonly IInteractionRings _rings;
        private readonly IUnlocks _unlocks;
        private readonly IOrdering _ordering;
        private readonly IShelves _shelves;
        private readonly IDecorShop _shop;
        private readonly IPackShop _packs;
        private readonly ITierShop _tiers;
        private readonly IWallet _wallet;
        private readonly IShopLayoutRead _layout;
        private readonly IDecorSession _decor;
        private readonly IRealTime _time;
        private readonly ITuned<PanelTuning> _tuning;
        private readonly ILog _log;
        private readonly IUiComfort _comfort;
        private readonly List<DecorFlight> _flights = new List<DecorFlight>();
        private readonly Dictionary<string, double> _lockedUntil = new Dictionary<string, double>(StringComparer.Ordinal);

        private TimedMotion _motion;
        private float _fromAmount;
        private PanelTab _pressedTab;
        private string _pressedId;
        private int _lastFlight;
        private double _gridLockedUntil = double.NegativeInfinity;

        /// <summary>Creates the panel, closed, with the goods in front.</summary>
        public ComputerPanel(
            IInteractionRings rings, IUnlocks unlocks, IOrdering ordering, IShelves shelves, IDecorShop shop,
            IPackShop packs, ITierShop tiers, IWallet wallet, IShopLayoutRead layout, IDecorSession decor, IRealTime time,
            ITuned<PanelTuning> tuning, ILog log, IUiComfort comfort)
        {
            _rings = rings;
            _unlocks = unlocks;
            _ordering = ordering;
            _shelves = shelves;
            _shop = shop;
            _packs = packs;
            _tiers = tiers;
            _wallet = wallet;
            _layout = layout;
            _decor = decor;
            _time = time;
            _tuning = tuning;
            _log = log;
            _comfort = comfort;
            _rings.Activated += OnActivated;
            _rings.Exited += OnExited;
        }

        /// <summary>What a box costs now. It may change when a pack is opened.</summary>
        /// <example><code>int price = panel.BoxCostOf(good.Id);</code></example>
        public int BoxCostOf(string goodId) => _ordering.BoxCostOf(goodId);

        /// <inheritdoc/>
        public PanelState State { get; private set; }

        /// <inheritdoc/>
        public bool IsOpen => State == PanelState.Opening || State == PanelState.Open;

        /// <inheritdoc/>
        public PanelTab Tab { get; private set; }

        /// <summary>How far the panel is up, 0 to 1, without any easing.</summary>
        public float OpenAmount
        {
            get
            {
                float target = IsOpen ? 1f : 0f;
                return _fromAmount + (target - _fromAmount) * _motion.Progress(_time.RealTime);
            }
        }

        /// <summary>Kinds of goods that can be bought.</summary>
        public int GoodCount => _unlocks.OpenGoods.Count;

        /// <summary>Packs that are still closed. Their cells stand after the goods.</summary>
        public int PackCount => _unlocks.ClosedPacks.Count;

        /// <summary>Whether the bigger shop is for sale. Its cell is the last one among the goods.</summary>
        public bool HasTier => _tiers.IsForSale;

        /// <summary>Kinds of decor that can be bought.</summary>
        public int DecorCount => _unlocks.OpenDecor.Count;

        /// <summary>True when a pack brought new decor that the player has not looked at.</summary>
        public bool HasNewDecor { get; private set; }

        /// <summary>Boxes on the way and at the door.</summary>
        public int UsedDoorSlots => _ordering.UsedDoorSlots;

        /// <summary>The most boxes on the way and at the door.</summary>
        public int MaxDoorSlots => _ordering.MaxDoorBoxes;

        /// <summary>Real time of the last tap on goods with a full door. 0 when there was none.</summary>
        public double CounterBouncedAt { get; private set; }

        /// <summary>Pictures on their way to the decorate button, oldest first.</summary>
        public IReadOnlyList<DecorFlight> Flights => _flights;

        /// <summary>Raised with the list in front when the panel starts to open.</summary>
        public event Action<PanelTab> Opened;

        /// <summary>Raised with the list in front when the panel starts to close.</summary>
        public event Action<PanelTab> Closed;

        /// <summary>Raised when the player changed the list.</summary>
        public event Action<PanelTab> TabChanged;

        /// <summary>Raised when a finger comes down on a cell that can be bought.</summary>
        public event Action<PanelCellInfo> CellPressed;

        /// <summary>Raised when a tap bought nothing.</summary>
        public event Action<PanelRejectInfo> Rejected;

        /// <summary>Raised with the item when its picture reached the decorate button.</summary>
        public event Action<string> DecorReachedButton;

        /// <summary>Returns a cell of the goods, in the order of the catalog.</summary>
        public GoodCell GetGood(int index)
        {
            GoodDef good = _unlocks.OpenGoods[index];
            return new GoodCell(good, _ordering.CanOrder(good.Id), _shelves.FindShelfOf(good.Id) != null);
        }

        /// <summary>Returns a cell of the closed packs, in the order of the catalog.</summary>
        public PackCell GetPack(int index)
        {
            PackDef pack = _unlocks.ClosedPacks[index];
            return new PackCell(pack, _packs.CanOpen(pack.Id), Math.Min((float)_wallet.Balance / pack.Price, 1f));
        }

        /// <summary>Returns what the cell of the bigger shop shows.</summary>
        /// <example><code>if (panel.HasTier) Draw(panel.GetTier());</code></example>
        public TierCell GetTier() => new TierCell(
            _tiers.Price, _tiers.CanRaise(), Math.Min((float)_wallet.Balance / _tiers.Price, 1f),
            Math.Min(_unlocks.OpenPackCount, _tiers.PacksNeeded));

        /// <summary>Returns a cell of the decor, in the order of the catalog.</summary>
        public DecorCell GetDecor(int index)
        {
            DecorDef decor = _unlocks.OpenDecor[index];
            return new DecorCell(
                decor, _shop.CanBuy(decor.Id), _layout.OwnedCount(decor.Id),
                Math.Min((float)_wallet.Balance / decor.BuyPrice, 1f));
        }

        /// <inheritdoc/>
        public void Close()
        {
            if (!IsOpen) return;

            Turn(PanelState.Closing, _tuning.Value.CloseTime);
            _pressedId = null;
            Closed?.Invoke(Tab);
        }

        /// <summary>Brings a list to the front. Does nothing when the panel is not open.</summary>
        public void SelectTab(PanelTab tab)
        {
            if (State != PanelState.Open || tab == Tab) return;

            Tab = tab;
            if (tab == PanelTab.Decor) HasNewDecor = false;
            _pressedId = null;
            TabChanged?.Invoke(tab);
        }

        /// <summary>A finger came down on a cell.</summary>
        public void Press(PanelTab tab, string id)
        {
            _pressedId = null;
            if (State != PanelState.Open || IsLocked(tab, id)) return;

            _pressedTab = tab;
            _pressedId = id;
            if (CanBuy(tab, id)) CellPressed?.Invoke(new PanelCellInfo(tab, id));
        }

        /// <summary>The finger went up on the same cell. Buys, unless it came down before the panel was open.</summary>
        public void Tap(PanelTab tab, string id)
        {
            bool isPressed = _pressedId == id && _pressedTab == tab;
            _pressedId = null;
            if (!isPressed || State != PanelState.Open || IsLocked(tab, id)) return;

            if (tab == PanelTab.Goods && id == TierCellId) RaiseTier();
            else if (tab == PanelTab.Goods && FindClosedPack(id) != null) OpenPack(id);
            else if (tab == PanelTab.Goods) Order(id);
            else Buy(id);
        }

        /// <summary>Ends what has run out: the way up or down, and the flights. Call it once per frame.</summary>
        public void Tick()
        {
            double now = _time.RealTime;
            if (State == PanelState.Opening && _motion.IsDone(now)) State = PanelState.Open;
            if (State == PanelState.Closing && _motion.IsDone(now)) State = PanelState.Closed;

            // The button is gone, so there is nothing to reach. The pieces are in the tray already.
            if (_decor.IsActive) _flights.Clear();
            while (_flights.Count > 0 && _flights[0].Motion.IsDone(now))
            {
                string decorId = _flights[0].DecorId;
                _flights.RemoveAt(0);
                DecorReachedButton?.Invoke(decorId);
            }
        }

        private bool CanBuy(PanelTab tab, string id)
        {
            if (tab == PanelTab.Decor) return _shop.CanBuy(id) == DecorBuyResult.Ok;

            if (id == TierCellId) return _tiers.CanRaise() == TierResult.Ok;

            return FindClosedPack(id) == null
                ? _ordering.CanOrder(id) == OrderResult.Ok
                : _packs.CanOpen(id) == PackResult.Ok;
        }

        // Packs stand among the goods, and no pack has the ID of goods.
        private PackDef FindClosedPack(string id)
        {
            for (int i = 0; i < _unlocks.ClosedPacks.Count; i++)
            {
                if (_unlocks.ClosedPacks[i].Id == id) return _unlocks.ClosedPacks[i];
            }

            return null;
        }

        // The cells move when a pack opens, so for a moment a second tap would buy what the player never aimed at.
        private void OpenPack(string packId)
        {
            PackDef pack = FindClosedPack(packId);
            PackResult result = _packs.TryOpen(packId);
            if (result == PackResult.Ok)
            {
                _gridLockedUntil = _time.RealTime + _tuning.Value.BuyCooldown;
                HasNewDecor |= pack.DecorOnSale.Count > 0;
                return;
            }

            Reject(PanelTab.Goods, packId, result switch
            {
                PackResult.NotEnoughMoney => PanelRejectReason.NotEnoughMoney,
                PackResult.WouldStrand => PanelRejectReason.WouldStrand,
                PackResult.LevelTooLow => PanelRejectReason.LevelTooLow,
                _ => PanelRejectReason.Failed,
            });
        }

        // The shop is built again in a moment, so the panel goes away.
        private void RaiseTier()
        {
            TierResult result = _tiers.TryRaise();
            if (result == TierResult.Ok)
            {
                Close();
                return;
            }

            Reject(PanelTab.Goods, TierCellId, result switch
            {
                TierResult.PacksMissing => PanelRejectReason.PacksMissing,
                TierResult.NotEnoughMoney => PanelRejectReason.NotEnoughMoney,
                TierResult.WouldStrand => PanelRejectReason.WouldStrand,
                _ => PanelRejectReason.Failed,
            });
        }

        private void Order(string goodId)
        {
            OrderResult result = _ordering.TryOrder(goodId);
            if (result == OrderResult.Ok) return;

            if (result == OrderResult.DoorFull) CounterBouncedAt = _time.RealTime;
            Reject(PanelTab.Goods, goodId, result switch
            {
                OrderResult.Discontinued => PanelRejectReason.Discontinued,
                OrderResult.DoorFull => PanelRejectReason.DoorFull,
                OrderResult.NotEnoughMoney => PanelRejectReason.NotEnoughMoney,
                _ => PanelRejectReason.Failed,
            });
        }

        private void Buy(string decorId)
        {
            DecorBuyResult result = _shop.TryBuy(decorId);
            if (result == DecorBuyResult.Ok)
            {
                double now = _time.RealTime;
                _lockedUntil[decorId] = now + _tuning.Value.BuyCooldown;
                _flights.Add(new DecorFlight(++_lastFlight, decorId, new TimedMotion(now, _tuning.Value.FlightTime)));
                return;
            }

            Reject(PanelTab.Decor, decorId, result switch
            {
                DecorBuyResult.Discontinued => PanelRejectReason.Discontinued,
                DecorBuyResult.TooManyOwned => PanelRejectReason.TooManyOwned,
                DecorBuyResult.NotEnoughMoney => PanelRejectReason.NotEnoughMoney,
                DecorBuyResult.WouldStrand => PanelRejectReason.WouldStrand,
                DecorBuyResult.NoGoodsLeft => PanelRejectReason.NoGoodsLeft,
                _ => PanelRejectReason.Failed,
            });
        }

        private void Reject(PanelTab tab, string id, PanelRejectReason reason)
        {
            // The rings are locked while the game loads, so a panel that is open then is a bug.
            if (reason == PanelRejectReason.Failed) _log.Error($"ComputerPanel: could not buy {id}");
            Rejected?.Invoke(new PanelRejectInfo(new PanelCellInfo(tab, id), reason));
        }

        private bool IsLocked(PanelTab tab, string id) => _time.RealTime < _gridLockedUntil
            || tab == PanelTab.Decor && _lockedUntil.TryGetValue(id, out double end) && _time.RealTime < end;

        private void OnActivated(SpotEvent spot)
        {
            if (spot.Kind != SpotKind.Computer || IsOpen) return;

            Turn(PanelState.Opening, _tuning.Value.OpenTime);
            Opened?.Invoke(Tab);
        }

        private void OnExited(SpotEvent spot)
        {
            // A lock is no way out: what stops the clock closes the panel itself, and the settings leave it open.
            if (spot.Kind == SpotKind.Computer && !spot.CausedByLock) Close();
        }

        // Goes on from where the panel is, and takes only the time for the way that is left.
        private void Turn(PanelState state, float wholeTime)
        {
            _fromAmount = OpenAmount;
            State = state;
            float way = IsOpen ? 1f - _fromAmount : _fromAmount;
            _motion = new TimedMotion(_time.RealTime, _comfort.IsCalm ? 0f : wholeTime * way);
        }
    }
}
