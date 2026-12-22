using System;
using System.Collections.Generic;
using System.Linq;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The <see cref="IItemCatalog"/> that <see cref="CatalogRules.Build"/> makes. It holds only items that passed
    /// the checks. Immutable and thread-safe. The lists on sale are sorted by <c>SortOrder</c>, lowest
    /// first; items with the same <c>SortOrder</c> keep the order of the data passed to <c>Build</c>.
    /// </summary>
    /// <example><code>
    /// ItemCatalog catalog = CatalogRules.Build(goods, decors, problems);
    /// bool isKnown = catalog.TryGetDecor("decor_stool", out DecorDef stool);
    /// </code></example>
    public sealed class ItemCatalog : IItemCatalog
    {
        private readonly Dictionary<string, GoodDef> _goods = new Dictionary<string, GoodDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, DecorDef> _decors = new Dictionary<string, DecorDef>(StringComparer.Ordinal);

        // The IDs are unique: CatalogRules drops repeats before this runs.
        internal ItemCatalog(List<GoodDef> goods, List<DecorDef> decors)
        {
            foreach (GoodDef good in goods)
            {
                _goods.Add(good.Id, good);
            }

            foreach (DecorDef decor in decors)
            {
                _decors.Add(decor.Id, decor);
            }

            // OrderBy, not List.Sort: items with the same SortOrder must not swap.
            GoodsOnSale = goods.Where(good => !good.Discontinued).OrderBy(good => good.SortOrder).ToList().AsReadOnly();
            DecorOnSale =
                decors.Where(decor => !decor.Discontinued).OrderBy(decor => decor.SortOrder).ToList().AsReadOnly();
        }

        /// <inheritdoc/>
        public IReadOnlyList<GoodDef> GoodsOnSale { get; }

        /// <inheritdoc/>
        public IReadOnlyList<DecorDef> DecorOnSale { get; }

        /// <inheritdoc/>
        public bool TryGetGood(string id, out GoodDef good)
        {
            good = null;
            return id != null && _goods.TryGetValue(id, out good);
        }

        /// <inheritdoc/>
        public bool TryGetDecor(string id, out DecorDef decor)
        {
            decor = null;
            return id != null && _decors.TryGetValue(id, out decor);
        }
    }
}
