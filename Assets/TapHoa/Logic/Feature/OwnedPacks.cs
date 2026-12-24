using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Opens the packs that the money has paid for, and those of everything that the shop already has. An old copy of the save file may lack a pack that was just
    /// opened, and there is no other way to get such an item. Rules: design/gdd/unlocks.md, Edge Cases; ADR-0004, section
    /// 9. Call it while loading, after every section and before the safety net of the money.
    /// </summary>
    /// <example><code>OwnedPacks.Open(unlocks, catalog, shelves, stockSources, layout, wallet.PaidPacks);</code></example>
    public static class OwnedPacks
    {
        /// <summary>Looks at what was paid, at what the shelves sell, at every unit of goods and at every piece of decor.</summary>
        /// <example><code>OwnedPacks.Open(unlocks, catalog, shelves, stockSources, layout, wallet.PaidPacks);</code></example>
        public static void Open(
            Unlocks unlocks, IItemCatalog catalog, IShelves shelves, IReadOnlyList<IStockSource> stockSources,
            IShopLayoutRead layout, IReadOnlyList<string> paidPacks)
        {
            foreach (string packId in paidPacks) unlocks.OpenOwned(packId);

            foreach (ShelfInfo shelf in shelves.All) OpenPackOfGood(shelf.GoodId);

            var stock = new StockCount();
            foreach (IStockSource source in stockSources) source.AddStockTo(stock);
            foreach (string goodId in stock.GoodIds) OpenPackOfGood(goodId);

            foreach (PlacedDecor placed in layout.Placed) OpenPackOfDecor(placed.DecorId);
            foreach (TrayItem item in layout.Tray) OpenPackOfDecor(item.DecorId);

            void OpenPackOfGood(string id)
            {
                if (catalog.TryGetGood(id, out GoodDef good)) unlocks.OpenOwned(good.PackId);
            }

            void OpenPackOfDecor(string id)
            {
                if (catalog.TryGetDecor(id, out DecorDef decor)) unlocks.OpenOwned(decor.PackId);
            }
        }
    }
}
