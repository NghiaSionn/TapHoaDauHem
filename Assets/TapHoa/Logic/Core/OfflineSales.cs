using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Sells a part of what stood on the shelves while the game was closed. Goods leave before the views are there, the
    /// money comes once they can show it. Rules: design/gdd/money.md, rule 10 and formula offline_income.
    /// </summary>
    /// <example><code>
    /// offlineSales.TakeGoods(saveService.LastSaveUtc, wallClock.UtcNow);
    /// offlineSales.Pay();
    /// </code></example>
    public sealed class OfflineSales
    {
        private readonly IItemCatalog _catalog;
        private readonly Shelves _shelves;
        private readonly IWallet _wallet;
        private readonly ITuned<MoneyTuning> _tuning;

        /// <summary>Takes what it sells and where the money goes.</summary>
        public OfflineSales(IItemCatalog catalog, Shelves shelves, IWallet wallet, ITuned<MoneyTuning> tuning)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <summary>Units sold in this absence.</summary>
        public int UnitsSold { get; private set; }

        /// <summary>What the units brought, in thousands of đồng.</summary>
        public int Income { get; private set; }

        /// <summary>
        /// Takes the sold units off the shelves, one of each kind in turn. Call it once, after loading and before the
        /// views are bound. A clock that was set back sells nothing.
        /// </summary>
        /// <param name="savedAtUtc">When the file that was loaded was written.</param>
        /// <param name="nowUtc">The time of the device.</param>
        /// <param name="helpers">How many helpers have work.</param>
        /// <param name="isRefilled">True when they order and fill the shelves too. Then the shelves stay as they are.</param>
        public void TakeGoods(DateTime savedAtUtc, DateTime nowUtc, int helpers = 0, bool isRefilled = false)
        {
            MoneyTuning tuning = _tuning.Value;
            double minutes = Math.Min(Math.Max((nowUtc - savedAtUtc).TotalMinutes, 0d), tuning.OfflineCapMinutes);
            int left = (int)Math.Floor((tuning.OfflineRate + tuning.OfflineHelperRate * helpers) * minutes);
            if (isRefilled)
            {
                SellAndRefill(left);
                return;
            }

            bool hasSold = true;
            while (left > 0 && hasSold)
            {
                hasSold = false;
                foreach (GoodDef good in _catalog.GoodsOnSale)
                {
                    if (left == 0) break;
                    if (!_shelves.TrySellAway(good.Id)) continue;

                    hasSold = true;
                    left--;
                    UnitsSold++;
                    Income += good.SellPrice;
                }
            }
        }

        // Each shelf in turn. What is sold is ordered and put back, so only the profit is left.
        private void SellAndRefill(int units)
        {
            int without = 0;
            for (int i = 0; units > 0 && without < _shelves.All.Count; i++)
            {
                without++;
                if (!_catalog.TryGetGood(_shelves.All[i % _shelves.All.Count].GoodId, out GoodDef good)) continue;

                without = 0;
                units--;
                UnitsSold++;
                Income += good.SellPrice - good.BuyPrice;
            }
        }

        /// <summary>Puts the money in the wallet. Returns what went in, 0 when nothing was sold.</summary>
        public int Pay() => Income > 0 ? _wallet.Add(Income, MoneyReason.OfflineSale) : 0;
    }
}
