using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The raw data of one pack, copied from its asset and not checked yet. Pass it to
    /// <see cref="CatalogRules.Build(System.Collections.Generic.IReadOnlyList{GoodSource}, System.Collections.Generic.IReadOnlyList{DecorSource}, System.Collections.Generic.IReadOnlyList{PackSource}, System.Collections.Generic.List{DataProblem})"/>,
    /// which turns it into a <see cref="PackDef"/>. Rules: ADR-0003, section 7. Not thread-safe.
    /// </summary>
    /// <example><code>
    /// var coffee = new PackSource { Id = "pack_coffee", ShortName = "Cà phê cóc", Price = 150, SortOrder = 1 };
    /// </code></example>
    public sealed class PackSource
    {
        /// <summary>Fixed ID, for example <c>pack_coffee</c>.</summary>
        public string Id { get; set; }

        /// <summary>Name shown to the player.</summary>
        public string ShortName { get; set; }

        /// <summary>Price of opening it once, in thousands of dong.</summary>
        public int Price { get; set; }

        /// <summary>Position among the packs of the computer panel.</summary>
        public int SortOrder { get; set; }

        /// <summary>The shop must have this level before the pack can be opened. 1 is a new shop.</summary>
        public int Level { get; set; } = 1;

        /// <summary>Wood for a pack of goods and decor. Any other kind: the pack holds only this kind of shelf.</summary>
        public ShelfKind Kind { get; set; }

        /// <summary>IDs of the goods that the kind of shelf is for. Null or empty for goods and decor.</summary>
        public IReadOnlyList<string> ShelfGoods { get; set; }
    }
}
