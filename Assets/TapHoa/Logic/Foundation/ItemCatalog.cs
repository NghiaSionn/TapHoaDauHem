using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The <see cref="IItemCatalog"/> that <see cref="CatalogRules.Build"/> makes. It holds only items that passed
    /// the checks. Immutable and thread-safe. The lists on sale keep the order of the data passed to
    /// <c>Build</c>; they are not sorted by <c>SortOrder</c> yet.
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

            GoodsOnSale = goods.FindAll(good => !good.Discontinued).AsReadOnly();
            DecorOnSale = decors.FindAll(decor => !decor.Discontinued).AsReadOnly();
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
