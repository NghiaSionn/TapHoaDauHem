using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Sells decor: checks, takes the money, fills the tray, and gives the money back when the tray refuses. Holds
    /// nothing itself. Rules: design/gdd/computer-panel.md, decor_buy_allowed; ADR-0009. Main thread only.
    /// </summary>
    /// <example><code>
    /// var shop = new DecorShop(catalog, unlocks, wallet, moneyRecovery, layout, layout, sharedTuning, saveService, log);
    /// shop.TryBuy("decor_plastic_stool");
    /// </code></example>
    public sealed class DecorShop : IDecorShop
    {
        private readonly IItemCatalog _catalog;
        private readonly IUnlocks _unlocks;
        private readonly IWallet _wallet;
        private readonly IMoneyRecovery _recovery;
        private readonly IShopLayoutRead _layout;
        private readonly IDecorTrayInbox _tray;
        private readonly ITuned<SharedTuning> _shared;
        private readonly ISaveService _saves;
        private readonly ILog _log;
        private readonly ShopSize _size;

        /// <summary>Creates the shop. Nothing can be bought before the game is loaded.</summary>
        public DecorShop(
            IItemCatalog catalog, IUnlocks unlocks, IWallet wallet, IMoneyRecovery recovery, IShopLayoutRead layout,
            IDecorTrayInbox tray, ITuned<SharedTuning> shared, ISaveService saves, ILog log,
            ShopSize size = null)
        {
            _catalog = catalog;
            _unlocks = unlocks;
            _wallet = wallet;
            _recovery = recovery;
            _layout = layout;
            _tray = tray;
            _shared = shared;
            _saves = saves;
            _log = log;
            _size = size;
        }

        /// <inheritdoc/>
        public event Action<string> DecorBought;

        /// <inheritdoc/>
        public DecorBuyResult CanBuy(string decorId)
        {
            if (!_saves.IsLoaded) return DecorBuyResult.NotLoaded;
            if (!_catalog.TryGetDecor(decorId, out DecorDef decor) || decor.Discontinued || decor.IsPrize)
            {
                return DecorBuyResult.Discontinued;
            }

            if (!_unlocks.IsOpen(decor.PackId)) return DecorBuyResult.Locked;

            if (_layout.Placed.Count + _layout.Tray.Count >= _shared.Value.MaxOwnedDecor)
            {
                return DecorBuyResult.TooManyOwned;
            }

            if (decor.IsShelf)
            {
                if (_size == null || !_size.HasPlaceForShelf) return DecorBuyResult.TooManyOwned;
                if (!_size.HasGoodsForShelf(_catalog)) return DecorBuyResult.NoGoodsLeft;
            }

            if (_wallet.Balance < decor.BuyPrice) return DecorBuyResult.NotEnoughMoney;

            return _recovery.CanBuyDecor(decor.BuyPrice) ? DecorBuyResult.Ok : DecorBuyResult.WouldStrand;
        }

        /// <inheritdoc/>
        public DecorBuyResult TryBuy(string decorId)
        {
            DecorBuyResult result = CanBuy(decorId);
            if (result != DecorBuyResult.Ok) return result;

            _catalog.TryGetDecor(decorId, out DecorDef decor);
            if (!_wallet.TrySpend(decor.BuyPrice, MoneyReason.DecorPurchase)) return DecorBuyResult.NotEnoughMoney;

            LayoutResult added = _tray.AddToTray(decorId, decor.BuyPrice);
            if (!added.Ok)
            {
                _log.Error($"DecorShop: the tray refused {decorId}: {added.Fail}");
                _wallet.Add(decor.BuyPrice, MoneyReason.Refund, isDecor: true);
                return DecorBuyResult.TrayRejected;
            }

            DecorBought?.Invoke(decorId);
            return DecorBuyResult.Ok;
        }
    }
}
