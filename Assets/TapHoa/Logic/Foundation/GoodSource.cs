namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The raw data of one kind of goods, copied from its asset and not checked yet. Pass it to
    /// <see cref="CatalogRules.Build"/>, which turns it into a <see cref="GoodDef"/>. Rules: ADR-0003, section 2.
    /// Not thread-safe.
    /// </summary>
    /// <example><code>
    /// var noodle = new GoodSource
    /// {
    ///     Id = "good_noodle", ShortName = "Mì", BuyPrice = 3, SellPrice = 5, UnitsPerBox = 6,
    ///     HasIcon = true, HasSound = true,
    /// };
    /// </code></example>
    public sealed class GoodSource
    {
        /// <summary>Fixed ID, for example <c>good_noodle</c>.</summary>
        public string Id { get; set; }

        /// <summary>Name shown to the player.</summary>
        public string ShortName { get; set; }

        /// <summary>Price the shop pays for one unit, in thousands of dong.</summary>
        public int BuyPrice { get; set; }

        /// <summary>Price a customer pays for one unit, in thousands of dong.</summary>
        public int SellPrice { get; set; }

        /// <summary>Units in one box.</summary>
        public int UnitsPerBox { get; set; }

        /// <summary>Position in the computer panel.</summary>
        public int SortOrder { get; set; }

        /// <summary>True when the item is no longer sold.</summary>
        public bool Discontinued { get; set; }

        /// <summary>When guests want it more.</summary>
        public BusyTime BusyTime { get; set; }

        /// <summary>True when the asset has an icon.</summary>
        public bool HasIcon { get; set; }

        /// <summary>True when the asset has a sound material.</summary>
        public bool HasSound { get; set; }

        /// <summary>ID of the pack that opens it. Null or empty when it is open from the start.</summary>
        public string PackId { get; set; }
    }
}
