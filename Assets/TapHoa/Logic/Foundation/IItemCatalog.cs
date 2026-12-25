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

        /// <summary>
        /// Goods that are not discontinued, sorted by <see cref="GoodDef.SortOrder"/>, lowest first. Goods with the
        /// same value keep the order of the catalog data. The list cannot be changed.
        /// </summary>
        /// <example><code>
        /// for (int i = 0; i &lt; catalog.GoodsOnSale.Count; i++) AddRow(catalog.GoodsOnSale[i]);
        /// </code></example>
        IReadOnlyList<GoodDef> GoodsOnSale { get; }

        /// <summary>
        /// Decor items that are not discontinued, sorted by <see cref="DecorDef.SortOrder"/>, lowest first. Items with
        /// the same value keep the order of the catalog data. The list cannot be changed.
        /// </summary>
        /// <example><code>
        /// for (int i = 0; i &lt; catalog.DecorOnSale.Count; i++) AddRow(catalog.DecorOnSale[i]);
        /// </code></example>
        IReadOnlyList<DecorDef> DecorOnSale { get; }

        /// <summary>
        /// Every toy that only the gift machine gives, the common ones first. None of them is in
        /// <see cref="DecorOnSale"/>.
        /// </summary>
        IReadOnlyList<DecorDef> Prizes { get; }

        /// <summary>Finds a pack by ID, also one that has nothing on sale.</summary>
        /// <returns>False when no pack has this ID.</returns>
        /// <example><code>if (catalog.TryGetPack(id, out PackDef pack)) Show(pack.ShortName);</code></example>
        bool TryGetPack(string id, out PackDef pack);

        /// <summary>
        /// Every pack, sorted by <see cref="PackDef.SortOrder"/>, lowest first. The list cannot be changed.
        /// </summary>
        /// <example><code>for (int i = 0; i &lt; catalog.Packs.Count; i++) Check(catalog.Packs[i]);</code></example>
        IReadOnlyList<PackDef> Packs { get; }
    }
}
