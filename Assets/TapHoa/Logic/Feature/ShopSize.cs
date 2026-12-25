using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Whether the shop is the small or the big one. The wallet knows what was paid, so nothing is lost when the game
    /// closes before the work is done. Rules: design/gdd/shop-tier.md, core rules 1, 7, 8 and 10.
    /// </summary>
    /// <example><code>var size = new ShopSize(wallet, layout, unlocks, 4, 6, tuning);</code></example>
    public sealed class ShopSize : IShopSize
    {
        /// <summary>The map of the big shop. The save file holds it, also among the things that were paid.</summary>
        public const string BigMapId = "map_tier2";

        private readonly IWalletLoad _wallet;
        private readonly ShopLayout _layout;
        private readonly IUnlocks _unlocks;
        private readonly int _smallShelves;
        private readonly int _allShelves;
        private readonly ITuned<TierTuning> _tuning;

        /// <summary>Creates it. Call it before the shelves are made.</summary>
        /// <param name="wallet">Knows what was paid.</param>
        /// <param name="layout">Knows the map that was saved.</param>
        /// <param name="unlocks">Knows the open packs.</param>
        /// <param name="smallShelves">Shelves of the small shop.</param>
        /// <param name="allShelves">Shelves of the big shop.</param>
        /// <param name="tuning">The numbers of the big shop.</param>
        public ShopSize(
            IWalletLoad wallet, ShopLayout layout, IUnlocks unlocks, int smallShelves, int allShelves,
            ITuned<TierTuning> tuning)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _unlocks = unlocks ?? throw new ArgumentNullException(nameof(unlocks));
            _smallShelves = smallShelves;
            _allShelves = allShelves;
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <summary>The big shop is paid, or already there.</summary>
        public bool IsBig
        {
            get
            {
                if (_layout.MapId == BigMapId) return true;

                for (int i = 0; i < _wallet.PaidPacks.Count; i++)
                {
                    if (_wallet.PaidPacks[i] == BigMapId) return true;
                }

                return false;
            }
        }

        /// <inheritdoc/>
        public int ShelfCount => IsBig ? _allShelves : _smallShelves;

        /// <inheritdoc/>
        public float GuestFactor => IsBig ? _tuning.Value.GuestFactor : 1f;

        /// <inheritdoc/>
        public bool CanSell(GoodDef good) => _unlocks.IsOpen(good.PackId);
    }
}
