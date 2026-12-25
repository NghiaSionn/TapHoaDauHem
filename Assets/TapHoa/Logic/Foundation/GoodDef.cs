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
        /// <param name="packId">Null when it is open from the start.</param>
        internal GoodDef(GoodSource source, string packId = null)
        {
            Id = source.Id;
            ShortName = source.ShortName ?? string.Empty;
            BuyPrice = source.BuyPrice;
            SellPrice = source.SellPrice;
            UnitsPerBox = source.UnitsPerBox;
            SortOrder = source.SortOrder;
            Discontinued = source.Discontinued;
            PackId = packId;
            BusyTime = source.BusyTime;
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

        /// <summary>Price the shop pays for one box, in thousands of dong.</summary>
        /// <example><code>if (wallet >= good.BoxCost) wallet -= good.BoxCost;</code></example>
        public int BoxCost => BuyPrice * UnitsPerBox;

        /// <summary>
        /// Money one box earns once every unit is sold, in thousands of dong. For balance checks; the game does
        /// not show it.
        /// </summary>
        /// <example><code>bool isWorthSelling = good.BoxProfit >= 1;</code></example>
        public int BoxProfit => (SellPrice - BuyPrice) * UnitsPerBox;

        /// <summary>Position in the computer panel.</summary>
        public int SortOrder { get; }

        /// <summary>True when the item is no longer sold.</summary>
        public bool Discontinued { get; }

        /// <summary>ID of the pack that opens it, or null when it is open from the start.</summary>
        /// <example><code>bool canBuy = unlocks.IsOpen(good.PackId);</code></example>
        public string PackId { get; }

        /// <summary>When guests want it more.</summary>
        public BusyTime BusyTime { get; }
    }
}
