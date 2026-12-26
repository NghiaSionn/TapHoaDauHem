using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// One pack that passed the checks of <see cref="CatalogRules"/>: goods and decor that the player opens together.
    /// Whether it is open is not here: ask <see cref="IUnlocks"/>. Immutable and thread-safe. Rules:
    /// design/gdd/unlocks.md, core rule 1.
    /// </summary>
    /// <example><code>
    /// if (catalog.TryGetPack("pack_coffee", out PackDef coffee)) ShowPrice(coffee.Price);
    /// </code></example>
    public sealed class PackDef
    {
        internal PackDef(PackSource source, IReadOnlyList<GoodDef> goodsOnSale, IReadOnlyList<DecorDef> decorOnSale)
        {
            Id = source.Id;
            ShortName = source.ShortName ?? string.Empty;
            Price = source.Price;
            SortOrder = source.SortOrder;
            Level = source.Level;
            GoodsOnSale = goodsOnSale;
            DecorOnSale = decorOnSale;
        }

        /// <summary>Fixed ID, for example <c>pack_coffee</c>.</summary>
        public string Id { get; }

        /// <summary>Name shown to the player. Never null.</summary>
        public string ShortName { get; }

        /// <summary>Price of opening it once, in thousands of dong.</summary>
        public int Price { get; }

        /// <summary>Position among the packs of the computer panel.</summary>
        public int SortOrder { get; }

        /// <summary>The shop must have this level before the pack can be opened. 1 is a new shop.</summary>
        public int Level { get; }

        /// <summary>Its goods that are not discontinued, in the order of the panel.</summary>
        public IReadOnlyList<GoodDef> GoodsOnSale { get; }

        /// <summary>Its decor that is not discontinued, in the order of the panel.</summary>
        public IReadOnlyList<DecorDef> DecorOnSale { get; }

        /// <summary>False when nothing in it is sold any more: then it cannot be opened and is not shown.</summary>
        /// <example><code>if (pack.HasItemOnSale) AddCell(pack);</code></example>
        public bool HasItemOnSale => GoodsOnSale.Count + DecorOnSale.Count > 0;
    }
}
