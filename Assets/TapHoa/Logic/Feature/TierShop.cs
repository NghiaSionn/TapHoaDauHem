using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What came of a wish for the bigger shop.</summary>
    /// <example><code>bool isLit = tiers.CanRaise() == TierResult.Ok;</code></example>
    public enum TierResult : byte
    {
        /// <summary>It works.</summary>
        Ok,

        /// <summary>The game is not loaded yet.</summary>
        NotLoaded,

        /// <summary>The shop is big already, or the work is going on.</summary>
        AlreadyBig,

        /// <summary>More packs must be open first.</summary>
        PacksMissing,

        /// <summary>The balance is less than the price.</summary>
        NotEnoughMoney,

        /// <summary>After paying the player could not buy goods any more.</summary>
        WouldStrand,
    }

    /// <summary>Sells the bigger shop, for the computer panel.</summary>
    /// <example><code>if (tiers.IsForSale) DrawCell(tiers.CanRaise());</code></example>
    public interface ITierShop
    {
        /// <summary>False when the shop is big already.</summary>
        bool IsForSale { get; }

        /// <summary>Coins.</summary>
        int Price { get; }

        /// <summary>Packs that must be open first.</summary>
        int PacksNeeded { get; }

        /// <summary>Says what <see cref="TryRaise"/> would do now.</summary>
        TierResult CanRaise();

        /// <summary>Pays for the bigger shop and starts to cover the screen.</summary>
        TierResult TryRaise();
    }

    /// <summary>
    /// Sells the bigger shop. The screen is covered, the game saves and builds its scene again, and the next start puts
    /// the decor on the new map. Rules: design/gdd/shop-tier.md, core rules 2, 4, 6 and 9.
    /// </summary>
    /// <example><code>
    /// tiers.Covered += SaveAndBuildAgain;
    /// tiers.MoveIn(); // after loading
    /// tiers.Tick();   // once per frame
    /// </code></example>
    public sealed class TierShop : ITierShop
    {
        private readonly ShopSize _size;
        private readonly ShopLayout _layout;
        private readonly IUnlocks _unlocks;
        private readonly IWallet _wallet;
        private readonly IMoneyRecovery _recovery;
        private readonly ISaveService _saves;
        private readonly IRealTime _time;
        private readonly ITuned<TierTuning> _tuning;
        private double _coverStart = double.NaN;
        private double _uncoverStart = double.NaN;
        private bool _isCovered;

        /// <summary>Creates the shop. Nothing may be null.</summary>
        public TierShop(
            ShopSize size, ShopLayout layout, IUnlocks unlocks, IWallet wallet, IMoneyRecovery recovery,
            ISaveService saves, IRealTime time, ITuned<TierTuning> tuning)
        {
            _size = size ?? throw new ArgumentNullException(nameof(size));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _unlocks = unlocks ?? throw new ArgumentNullException(nameof(unlocks));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <inheritdoc/>
        public bool IsForSale => !_size.IsBig;

        /// <inheritdoc/>
        public int Price => _tuning.Value.Price;

        /// <inheritdoc/>
        public int PacksNeeded => _tuning.Value.PacksNeeded + (_size.IsBig ? 0 : _size.OwnedExtras);

        /// <summary>The shop got its new map in this start of the game.</summary>
        public bool HasMovedIn { get; private set; }

        /// <summary>Pieces of decor that found no place on the new map in this start.</summary>
        public int StowedCount { get; private set; }

        /// <summary>How much of the screen is covered, 0 to 1.</summary>
        public float CoverAmount
        {
            get
            {
                if (!double.IsNaN(_coverStart)) return Progress(_coverStart);
                if (HasMovedIn) return double.IsNaN(_uncoverStart) ? 1f : 1f - Progress(_uncoverStart);

                return 0f;
            }
        }

        /// <summary>The money is paid. The panel closes.</summary>
        public event Action Raised;

        /// <summary>Nothing of the shop can be seen. Raised once, for the one who saves and builds the scene again.</summary>
        public event Action Covered;

        /// <inheritdoc/>
        public TierResult CanRaise()
        {
            if (!_saves.IsLoaded) return TierResult.NotLoaded;
            if (_size.IsBig) return TierResult.AlreadyBig;
            if (_unlocks.OpenPackCount < PacksNeeded) return TierResult.PacksMissing;
            if (_wallet.Balance < Price) return TierResult.NotEnoughMoney;

            // The same rule as for packs and decor: this money buys no goods either.
            return _recovery.CanBuyDecor(Price) ? TierResult.Ok : TierResult.WouldStrand;
        }

        /// <inheritdoc/>
        public TierResult TryRaise()
        {
            TierResult result = CanRaise();
            if (result != TierResult.Ok) return result;
            if (!_wallet.TryBuyPack(ShopSize.BigMapId, Price)) return TierResult.NotEnoughMoney;

            _coverStart = _time.RealTime;
            Raised?.Invoke();
            return TierResult.Ok;
        }

        /// <summary>
        /// Puts the shop on its new map when that was paid and not done. Call it once after loading, before anybody looks
        /// at the layout.
        /// </summary>
        public void MoveIn()
        {
            if (!_size.IsBig || _layout.MapId == ShopSize.BigMapId) return;

            int before = _layout.Tray.Count;
            if (!_layout.TryChangeMap(ShopSize.BigMapId)) return;

            HasMovedIn = true;
            StowedCount = _layout.Tray.Count - before;
        }

        /// <summary>Runs one frame.</summary>
        public void Tick()
        {
            // From the first frame on: loading took its time, and the player shall see the screen open.
            if (HasMovedIn && double.IsNaN(_uncoverStart)) _uncoverStart = _time.RealTime;
            if (_isCovered || double.IsNaN(_coverStart) || Progress(_coverStart) < 1f) return;

            _isCovered = true;
            Covered?.Invoke();
        }

        private float Progress(double start) =>
            Math.Clamp((float)(_time.RealTime - start) / _tuning.Value.CoverTime, 0f, 1f);
    }
}
