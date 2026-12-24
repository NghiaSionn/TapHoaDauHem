using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The <see cref="IMoneyRecovery"/> of the game, and the only place that works out the recovery value: the
    /// balance plus the sell price of all stock. Rules: design/gdd/money.md, core rule 9; ADR-0009, section 7.
    /// Main thread only. Allocates nothing after the first count, except when it logs.
    /// </summary>
    /// <example><code>
    /// var sources = new IStockSource[] { shelves, ordering, carryStack };
    /// var recovery = new MoneyRecovery(wallet, catalog, unlocks, sources, ordering, log);
    /// bool canBuy = recovery.CanBuyDecor(60);
    /// </code></example>
    public sealed class MoneyRecovery : IMoneyRecovery
    {
        private readonly IWallet _wallet;
        private readonly IItemCatalog _catalog;
        private readonly IUnlocks _unlocks;
        private readonly IReadOnlyList<IStockSource> _stockSources;
        private readonly IGiftBoxSink _giftBoxSink;
        private readonly ILog _log;
        private readonly StockCount _stock = new StockCount();

        /// <summary>Makes the check. It reads the wallet and the stock only when asked.</summary>
        /// <param name="wallet">Gives the balance.</param>
        /// <param name="catalog">Gives the prices.</param>
        /// <param name="unlocks">Gives the goods that can be bought.</param>
        /// <param name="stockSources">Every system that owns goods. May be empty.</param>
        /// <param name="giftBoxSink">Takes the free box of the safety net.</param>
        /// <param name="log">Where a bad price and a free box are reported.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        /// <example><code>var recovery = new MoneyRecovery(wallet, catalog, unlocks, sources, ordering, log);</code></example>
        public MoneyRecovery(
            IWallet wallet,
            IItemCatalog catalog,
            IUnlocks unlocks,
            IReadOnlyList<IStockSource> stockSources,
            IGiftBoxSink giftBoxSink,
            ILog log)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _unlocks = unlocks ?? throw new ArgumentNullException(nameof(unlocks));
            _stockSources = stockSources ?? throw new ArgumentNullException(nameof(stockSources));
            _giftBoxSink = giftBoxSink ?? throw new ArgumentNullException(nameof(giftBoxSink));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <inheritdoc/>
        public bool CanBuyDecor(int price)
        {
            if (price <= 0)
            {
                _log.Error($"MoneyRecovery: decor price {price} must be more than 0");
                return false;
            }

            if (price > _wallet.Balance)
            {
                return false;
            }

            GoodDef cheapest = FindCheapestBox();
            return cheapest == null || RecoveryValueAfter(price) >= cheapest.BoxCost;
        }

        /// <inheritdoc/>
        public void ApplySafetyNet()
        {
            GoodDef cheapest = FindCheapestBox();
            if (cheapest == null)
            {
                return;
            }

            long value = RecoveryValueAfter(0);
            if (value >= cheapest.BoxCost)
            {
                return;
            }

            _log.Warning(
                $"MoneyRecovery: recovery value {value} is below the cheapest box, giving a box of {cheapest.Id}");
            _giftBoxSink.GiveBox(cheapest.Id);
        }

        /// <summary>
        /// Returns the balance left after paying <paramref name="price"/> plus the sell price of all stock.
        /// Only meaningful for a price from 0 to the balance. Not in the interface: other systems ask
        /// <see cref="CanBuyDecor"/>.
        /// </summary>
        /// <example><code>long now = recovery.RecoveryValueAfter(0);</code></example>
        public long RecoveryValueAfter(int price)
        {
            _stock.Clear();
            for (int i = 0; i < _stockSources.Count; i++)
            {
                _stockSources[i].AddStockTo(_stock);
            }

            return (long)_wallet.Balance - price + _stock.ValueAt(_catalog);
        }

        // The first of the goods that can be bought with the lowest box cost, or null when nothing is on sale.
        private GoodDef FindCheapestBox()
        {
            IReadOnlyList<GoodDef> goods = _unlocks.OpenGoods;
            GoodDef cheapest = null;
            for (int i = 0; i < goods.Count; i++)
            {
                if (cheapest == null || goods[i].BoxCost < cheapest.BoxCost)
                {
                    cheapest = goods[i];
                }
            }

            return cheapest;
        }
    }
}
