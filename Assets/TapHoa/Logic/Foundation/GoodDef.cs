namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// One kind of goods that passed the checks of <see cref="CatalogRules"/>. Immutable and thread-safe.
    /// </summary>
    /// <example><code>
    /// if (catalog.TryGetGood("good_noodle", out GoodDef noodle)) wallet -= noodle.BuyPrice;
    /// </code></example>
    public sealed class GoodDef
    {
        internal GoodDef(GoodSource source)
        {
            Id = source.Id;
            ShortName = source.ShortName ?? string.Empty;
            BuyPrice = source.BuyPrice;
            SellPrice = source.SellPrice;
            UnitsPerBox = source.UnitsPerBox;
            SortOrder = source.SortOrder;
            Discontinued = source.Discontinued;
        }

        /// <summary>Fixed ID, for example <c>good_noodle</c>.</summary>
        public string Id { get; }

        /// <summary>Name shown to the player. Never null.</summary>
        public string ShortName { get; }

        /// <summary>Price the shop pays for one unit, in thousands of dong.</summary>
        public int BuyPrice { get; }

        /// <summary>Price a customer pays for one unit, in thousands of dong.</summary>
        public int SellPrice { get; }

        /// <summary>Units in one box.</summary>
        public int UnitsPerBox { get; }

        /// <summary>Position in the computer panel.</summary>
        public int SortOrder { get; }

        /// <summary>True when the item is no longer sold.</summary>
        public bool Discontinued { get; }
    }
}
