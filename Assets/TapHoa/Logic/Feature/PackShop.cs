using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Whether a pack can be opened, or the first reason why not.</summary>
    public enum PackResult : byte
    {
        /// <summary>It can be opened, or it was.</summary>
        Ok,

        /// <summary>The game is still loading.</summary>
        NotLoaded,

        /// <summary>No such pack, or nothing in it is sold any more.</summary>
        Discontinued,

        /// <summary>It is open already.</summary>
        AlreadyOpen,

        /// <summary>It costs more than the balance.</summary>
        NotEnoughMoney,

        /// <summary>The player could not buy goods any more.</summary>
        WouldStrand,

        /// <summary>The level of the shop is too low.</summary>
        LevelTooLow,
    }

    /// <summary>Opens packs for money. Rules: design/gdd/unlocks.md, core rule 3. Main thread only.</summary>
    /// <example><code>if (packs.TryOpen("pack_coffee") == PackResult.Ok) ShowNewCells();</code></example>
    public interface IPackShop
    {
        /// <summary>Asks without opening. Do not call it while an event about goods or money is being raised.</summary>
        /// <example><code>bool isDim = packs.CanOpen(pack.Id) != PackResult.Ok;</code></example>
        PackResult CanOpen(string packId);

        /// <summary>
        /// Takes the price and opens the pack. The game is saved soon after, as after every expense. Hear of it from
        /// <see cref="IUnlocks.PackOpened"/>.
        /// </summary>
        /// <example><code>PackResult result = packs.TryOpen(pack.Id);</code></example>
        PackResult TryOpen(string packId);
    }

    /// <summary>The <see cref="IPackShop"/> of the game.</summary>
    /// <example><code>var packs = new PackShop(catalog, unlocks, wallet, recovery, saveService);</code></example>
    public sealed class PackShop : IPackShop
    {
        private readonly IItemCatalog _catalog;
        private readonly Unlocks _unlocks;
        private readonly IWallet _wallet;
        private readonly IMoneyRecovery _recovery;
        private readonly ISaveService _saves;
        private readonly IShopLevel _level;

        /// <summary>Connects the shop to what it needs.</summary>
        /// <param name="level">Null: every pack can be opened from the start.</param>
        /// <example><code>var packs = new PackShop(catalog, unlocks, wallet, recovery, saveService);</code></example>
        public PackShop(
            IItemCatalog catalog, Unlocks unlocks, IWallet wallet, IMoneyRecovery recovery, ISaveService saves,
            IShopLevel level = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _unlocks = unlocks ?? throw new ArgumentNullException(nameof(unlocks));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _level = level;
        }

        /// <inheritdoc/>
        public PackResult CanOpen(string packId)
        {
            if (!_saves.IsLoaded) return PackResult.NotLoaded;
            if (!_catalog.TryGetPack(packId, out PackDef pack) || !pack.HasItemOnSale) return PackResult.Discontinued;
            if (_unlocks.IsOpen(packId)) return PackResult.AlreadyOpen;
            if (_level != null && _level.Level < pack.Level) return PackResult.LevelTooLow;
            if (_wallet.Balance < pack.Price) return PackResult.NotEnoughMoney;

            // The same rule as for decor: this money buys no goods either.
            return _recovery.CanBuyDecor(pack.Price) ? PackResult.Ok : PackResult.WouldStrand;
        }

        /// <inheritdoc/>
        public PackResult TryOpen(string packId)
        {
            PackResult result = CanOpen(packId);
            if (result != PackResult.Ok) return result;

            _catalog.TryGetPack(packId, out PackDef pack);
            if (!_wallet.TryBuyPack(packId, pack.Price)) return PackResult.NotEnoughMoney;

            _unlocks.Open(packId);
            return PackResult.Ok;
        }
    }
}
