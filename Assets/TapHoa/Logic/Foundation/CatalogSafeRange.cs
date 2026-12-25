using System.Collections.Generic;
using System.Linq;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Warns about item numbers outside the safe ranges of design/gdd/item-catalog.md, section Tuning Knobs. Only
    /// the editor and the check before a build ask: the game does not check the ranges, so this is not part of
    /// <see cref="CatalogRules"/>. A number that breaks a rule is for <see cref="CatalogRules"/> to report, so
    /// call these only for an item without an error. Pure functions, thread-safe as long as no other thread
    /// changes the list passed in.
    /// </summary>
    /// <example><code>
    /// CatalogSafeRange.Check(noodle, "good_noodle", problems);
    /// </code></example>
    public static class CatalogSafeRange
    {
        // Rules of the GDD, section Tuning Knobs. Change them together with it.
        private const int MaxBuyPrice = 50;
        private const int MaxSellPerBuyPrice = 3;
        private const int MinUnitsPerBox = 4;
        private const int MaxUnitsPerBox = 12;
        private const int MinDecorPrice = 20;
        private const int MaxDecorPrice = 2000;

        // design/gdd/unlocks.md, margin_ratio: the first shop has four shelves.
        private const double MaxMarginRatio = 1.25;
        private const int Shelves = 4;

        /// <summary>Adds a warning for each number of the goods that is outside its safe range.</summary>
        /// <param name="good">The data to look at. Not null.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the ID or the asset name.</param>
        /// <param name="problems">The warnings are added here.</param>
        /// <example><code>CatalogSafeRange.Check(goodAsset.ToSource(), goodAsset.name, problems);</code></example>
        public static void Check(GoodSource good, string source, List<DataProblem> problems)
        {
            if (good.BuyPrice > MaxBuyPrice)
            {
                Warn(problems, source, "buy price is above " + MaxBuyPrice);
            }

            // long: a huge buy price must not wrap around.
            if (good.SellPrice > (long)good.BuyPrice * MaxSellPerBuyPrice)
            {
                Warn(problems, source, "sell price is above " + MaxSellPerBuyPrice + " times the buy price");
            }

            if (good.UnitsPerBox < MinUnitsPerBox || good.UnitsPerBox > MaxUnitsPerBox)
            {
                Warn(problems, source, "units per box is outside " + MinUnitsPerBox + " to " + MaxUnitsPerBox);
            }
        }

        /// <summary>Adds a warning when the price of the decor item is outside its safe range.</summary>
        /// <param name="decor">The data to look at. Not null.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the ID or the asset name.</param>
        /// <param name="problems">The warning is added here.</param>
        /// <example><code>CatalogSafeRange.Check(decorAsset.ToSource(), decorAsset.name, problems);</code></example>
        public static void Check(DecorSource decor, string source, List<DataProblem> problems)
        {
            // A toy of the gift machine has no price.
            if (decor.Rarity != DecorRarity.None) return;

            if (decor.BuyPrice < MinDecorPrice || decor.BuyPrice > MaxDecorPrice)
            {
                Warn(problems, source, "buy price is outside " + MinDecorPrice + " to " + MaxDecorPrice);
            }
        }

        /// <summary>
        /// Adds a warning when the packs make the shop earn too much more: the average profit of a unit of the best four
        /// goods, against that of the goods open from the start. Rules: design/gdd/unlocks.md, margin_ratio.
        /// </summary>
        /// <param name="goods">All goods of the catalog. Neither the list nor an element may be null.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the name of the catalog.</param>
        /// <param name="problems">The warning is added here.</param>
        /// <example><code>CatalogSafeRange.CheckMargin(goods, catalogAsset.name, problems);</code></example>
        public static void CheckMargin(IReadOnlyList<GoodSource> goods, string source, List<DataProblem> problems)
        {
            List<GoodSource> onSale = goods.Where(good => !good.Discontinued).ToList();
            List<GoodSource> open = onSale.Where(good => string.IsNullOrEmpty(good.PackId)).ToList();
            if (open.Count == 0) return;

            double before = open.Average(Profit);
            double after = onSale.Select(Profit).OrderByDescending(profit => profit).Take(Shelves).Average();
            if (open.Count >= Shelves && open.Count < onSale.Count && after > before * MaxMarginRatio)
            {
                Warn(problems, source, $"margin ratio {after / before:0.00} is above {MaxMarginRatio:0.00}");
            }

            static double Profit(GoodSource good) => (double)good.SellPrice - good.BuyPrice;
        }

        private static void Warn(List<DataProblem> problems, string source, string message) =>
            problems.Add(new DataProblem(Severity.Warning, source, message));
    }
}
