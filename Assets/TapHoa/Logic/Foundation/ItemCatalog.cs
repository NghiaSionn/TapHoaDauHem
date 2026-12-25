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

        private readonly Dictionary<string, PackDef> _packs = new Dictionary<string, PackDef>(StringComparer.Ordinal);

        // The IDs are unique: CatalogRules drops repeats before this runs.
        internal ItemCatalog(List<GoodDef> goods, List<DecorDef> decors, List<PackSource> packs)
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
                decors.Where(decor => !decor.Discontinued && !decor.IsPrize).OrderBy(decor => decor.SortOrder).ToList()
                    .AsReadOnly();
            Prizes = decors.Where(decor => !decor.Discontinued && decor.IsPrize).OrderBy(decor => decor.Rarity)
                .ThenBy(decor => decor.SortOrder).ToList().AsReadOnly();

            var packDefs = new List<PackDef>(packs.Count);
            foreach (PackSource pack in packs.OrderBy(pack => pack.SortOrder))
            {
                var def = new PackDef(
                    pack,
                    GoodsOnSale.Where(good => good.PackId == pack.Id).ToList().AsReadOnly(),
                    DecorOnSale.Where(decor => decor.PackId == pack.Id).ToList().AsReadOnly());
                packDefs.Add(def);
                _packs.Add(def.Id, def);
            }

            Packs = packDefs.AsReadOnly();
        }

        /// <inheritdoc/>
        public IReadOnlyList<GoodDef> GoodsOnSale { get; }

        /// <inheritdoc/>
        public IReadOnlyList<DecorDef> DecorOnSale { get; }

        /// <inheritdoc/>
        public IReadOnlyList<DecorDef> Prizes { get; }

        /// <inheritdoc/>
        public IReadOnlyList<PackDef> Packs { get; }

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

        /// <inheritdoc/>
        public bool TryGetPack(string id, out PackDef pack)
        {
            pack = null;
            return id != null && _packs.TryGetValue(id, out pack);
        }
    }
}
