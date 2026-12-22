using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The checks of the item data, shared by startup, the editor menu, the check before a build and unit tests.
    /// Rules: ADR-0003, section 3, and design/gdd/item-catalog.md, rule 9. Pure functions, thread-safe as long as
    /// no other thread changes the lists passed in.
    /// </summary>
    /// <example><code>
    /// var problems = new List&lt;DataProblem&gt;();
    /// ItemCatalog catalog = CatalogRules.Build(goods, decors, problems);
    /// </code></example>
    public static class CatalogRules
    {
        private const int MinPrice = 1;
        private const int MinUnitsPerBox = 1;
        private const int MaxUnitsPerBox = 24;
        private const int MinSide = 1;
        private const int MaxShortNameLength = 10;

        // \z, not $: $ also matches before a newline at the end.
        private static readonly Regex GoodId = new Regex(@"^good_[a-z0-9_]+\z");
        private static readonly Regex DecorId = new Regex(@"^decor_[a-z0-9_]+\z");

        /// <summary>
        /// Checks every item and returns a catalog of those without an error. Of two items with the same ID only
        /// the first can get in. Bad data never makes it throw, and it logs nothing: read
        /// <paramref name="problems"/>.
        /// </summary>
        /// <param name="goods">Raw goods. Neither the list nor an element may be null.</param>
        /// <param name="decors">Raw decor. Neither the list nor an element may be null.</param>
        /// <param name="problems">Every error and warning found is added here.</param>
        /// <example><code>
        /// ItemCatalog catalog = CatalogRules.Build(goods, decors, problems);
        /// bool hasError = problems.Exists(p => p.Severity == Severity.Error);
        /// </code></example>
        public static ItemCatalog Build(
            IReadOnlyList<GoodSource> goods, IReadOnlyList<DecorSource> decors, List<DataProblem> problems)
        {
            // One set serves both kinds: their prefixes keep valid IDs apart.
            var usedIds = new HashSet<string>(StringComparer.Ordinal);
            var goodDefs = new List<GoodDef>(goods.Count);
            var decorDefs = new List<DecorDef>(decors.Count);

            for (int i = 0; i < goods.Count; i++)
            {
                if (IsGoodValid(goods[i], i, usedIds, problems)) goodDefs.Add(new GoodDef(goods[i]));
            }

            for (int i = 0; i < decors.Count; i++)
            {
                if (IsDecorValid(decors[i], i, usedIds, problems)) decorDefs.Add(new DecorDef(decors[i]));
            }

            return new ItemCatalog(goodDefs, decorDefs);
        }

        private static bool IsGoodValid(
            GoodSource good, int index, HashSet<string> usedIds, List<DataProblem> problems)
        {
            var check = new ItemCheck(problems, "good", index, good.Id);
            check.Id(GoodId, usedIds);

            if (good.BuyPrice < MinPrice) check.Error("buy price must be 1 or more");
            if (good.SellPrice < MinPrice) check.Error("sell price must be 1 or more");
            if (good.SellPrice <= good.BuyPrice) check.Error("sell price must be higher than buy price");
            if (good.UnitsPerBox < MinUnitsPerBox || good.UnitsPerBox > MaxUnitsPerBox)
            {
                check.Error("units per box must be from " + MinUnitsPerBox + " to " + MaxUnitsPerBox);
            }

            if (!good.HasIcon) check.Error("icon is missing");
            if (!good.HasSound) check.Warning("sound material is missing");
            check.ShortName(good.ShortName);

            return !check.IsRejected;
        }

        private static bool IsDecorValid(
            DecorSource decor, int index, HashSet<string> usedIds, List<DataProblem> problems)
        {
            var check = new ItemCheck(problems, "decor", index, decor.Id);
            check.Id(DecorId, usedIds);

            if (decor.BuyPrice < MinPrice) check.Error("buy price must be 1 or more");
            if (decor.Width < MinSide || decor.Depth < MinSide) check.Error("size must be at least 1 x 1");
            if (!decor.HasIcon) check.Error("icon is missing");
            if (!decor.HasModel) check.Warning("model is missing");
            check.ShortName(decor.ShortName);

            return !check.IsRejected;
        }

        // Collects the problems of one item.
        private sealed class ItemCheck
        {
            private readonly List<DataProblem> _problems;
            private readonly string _kind;
            private readonly int _index;
            private readonly string _id;

            // Set when the ID cannot tell which item is meant, so each message has to.
            private string _place = string.Empty;

            public ItemCheck(List<DataProblem> problems, string kind, int index, string id)
            {
                _problems = problems;
                _kind = kind;
                _index = index;
                _id = id ?? string.Empty;
            }

            public bool IsRejected { get; private set; }

            // Call before any other check, so that every message gets the place.
            public void Id(Regex format, HashSet<string> usedIds)
            {
                bool isWellFormed = format.IsMatch(_id);
                if (isWellFormed && usedIds.Add(_id))
                {
                    return;
                }

                _place = _kind + " at index " + _index + ": ";
                Error(isWellFormed ? "duplicate ID" : "ID must match " + format);
            }

            public void ShortName(string shortName)
            {
                if (shortName != null && shortName.Normalize(NormalizationForm.FormC).Length > MaxShortNameLength)
                {
                    Warning("short name is longer than " + MaxShortNameLength + " characters");
                }
            }

            public void Error(string message)
            {
                IsRejected = true;
                Add(Severity.Error, message);
            }

            public void Warning(string message) => Add(Severity.Warning, message);

            private void Add(Severity severity, string message) =>
                _problems.Add(new DataProblem(severity, _id, _place + message));
        }
    }
}
