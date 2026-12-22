using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Every item the game knows, looked up by ID. Build one with <see cref="CatalogRules.Build"/>.
    /// Rules: ADR-0003. Read only, so safe to read from any thread.
    /// </summary>
    /// <example><code>
    /// IItemCatalog catalog = CatalogRules.Build(goods, decors, problems);
    /// bool isKnown = catalog.TryGetGood("good_noodle", out GoodDef noodle);
    /// </code></example>
    public interface IItemCatalog
    {
        /// <summary>Finds goods by ID, discontinued ones included.</summary>
        /// <returns>False when no kind of goods has this ID.</returns>
        /// <example><code>if (catalog.TryGetGood(id, out GoodDef good)) Show(good.ShortName);</code></example>
        bool TryGetGood(string id, out GoodDef good);

        /// <summary>Finds a decor item by ID, discontinued ones included.</summary>
        /// <returns>False when no decor item has this ID.</returns>
        /// <example><code>if (catalog.TryGetDecor(id, out DecorDef decor)) Show(decor.ShortName);</code></example>
        bool TryGetDecor(string id, out DecorDef decor);

        /// <summary>Goods that are not discontinued.</summary>
        /// <example><code>foreach (GoodDef good in catalog.GoodsOnSale) AddRow(good);</code></example>
        IReadOnlyList<GoodDef> GoodsOnSale { get; }

        /// <summary>Decor items that are not discontinued.</summary>
        /// <example><code>foreach (DecorDef decor in catalog.DecorOnSale) AddRow(decor);</code></example>
        IReadOnlyList<DecorDef> DecorOnSale { get; }
    }
}
