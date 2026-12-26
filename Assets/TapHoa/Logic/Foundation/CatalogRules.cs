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
        private const int MinPackPrice = 50;
        private const int MaxPackPrice = 2000;
        private const int MaxPackLevel = 100;

        // One for each shelf of the first shop: a shelf always needs goods it can sell (ADR-0003, section 7).
        private const int MinOpenGoods = 4;

        // \z, not $: $ also matches before a newline at the end.
        private static readonly Regex GoodId = new Regex(@"^good_[a-z0-9_]+\z");
        private static readonly Regex DecorId = new Regex(@"^decor_[a-z0-9_]+\z");
        private static readonly Regex PackId = new Regex(@"^pack_[a-z0-9_]+\z");

        /// <summary>
        /// The same without packs: every item is open from the start, whatever its <c>PackId</c> says.
        /// </summary>
        /// <param name="goods">Raw goods. Neither the list nor an element may be null.</param>
        /// <param name="decors">Raw decor. Neither the list nor an element may be null.</param>
        /// <param name="problems">Every error and warning about an item is added here, none about its pack.</param>
        /// <example><code>ItemCatalog catalog = CatalogRules.Build(goods, decors, problems);</code></example>
        public static ItemCatalog Build(
            IReadOnlyList<GoodSource> goods, IReadOnlyList<DecorSource> decors, List<DataProblem> problems) =>
            Build(goods, decors, null, problems);

        /// <summary>
        /// Checks every item and returns a catalog of those without an error. Of two items with the same ID only
        /// the first can get in. An item whose pack is missing or broken gets in and is open from the start. Bad data
        /// never makes it throw, and it logs nothing: read <paramref name="problems"/>.
        /// </summary>
        /// <param name="goods">Raw goods. Neither the list nor an element may be null.</param>
        /// <param name="decors">Raw decor. Neither the list nor an element may be null.</param>
        /// <param name="packs">Raw packs, or null for a catalog without packs. No element may be null.</param>
        /// <param name="problems">Every error and warning found is added here.</param>
        /// <example><code>
        /// ItemCatalog catalog = CatalogRules.Build(goods, decors, packs, problems);
        /// bool hasError = problems.Exists(p => p.Severity == Severity.Error);
        /// </code></example>
        public static ItemCatalog Build(
            IReadOnlyList<GoodSource> goods, IReadOnlyList<DecorSource> decors, IReadOnlyList<PackSource> packs,
            List<DataProblem> problems)
        {
            Dictionary<string, PackSource> knownPacks = CheckPacks(goods, decors, packs, problems);
            // One set serves both kinds: their prefixes keep valid IDs apart.
            var usedIds = new HashSet<string>(StringComparer.Ordinal);
            var goodDefs = new List<GoodDef>(goods.Count);
            var decorDefs = new List<DecorDef>(decors.Count);

            for (int i = 0; i < goods.Count; i++)
            {
                if (IsGoodValid(goods[i], i, usedIds, problems))
                {
                    goodDefs.Add(new GoodDef(goods[i], FindPack(goods[i].PackId, knownPacks)));
                }
            }

            for (int i = 0; i < decors.Count; i++)
            {
                if (IsDecorValid(decors[i], i, usedIds, problems))
                {
                    decorDefs.Add(new DecorDef(decors[i], FindPack(decors[i].PackId, knownPacks)));
                }
            }

            return new ItemCatalog(goodDefs, decorDefs, new List<PackSource>(knownPacks.Values));
        }

        /// <summary>
        /// Adds an error for each pack that breaks a rule, for each item in a pack that does not exist, and when too
        /// few goods are open from the start. <see cref="Build(IReadOnlyList{GoodSource}, IReadOnlyList{DecorSource}, IReadOnlyList{PackSource}, List{DataProblem})"/>
        /// calls it.
        /// </summary>
        /// <returns>The packs without an error, by ID.</returns>
        /// <param name="goods">Raw goods. Neither the list nor an element may be null.</param>
        /// <param name="decors">Raw decor. Neither the list nor an element may be null.</param>
        /// <param name="packs">Raw packs, or null to check nothing.</param>
        /// <param name="problems">Every error and warning about packs is added here.</param>
        /// <example><code>CatalogRules.CheckPacks(goods, decors, packs, problems);</code></example>
        public static Dictionary<string, PackSource> CheckPacks(
            IReadOnlyList<GoodSource> goods, IReadOnlyList<DecorSource> decors, IReadOnlyList<PackSource> packs,
            List<DataProblem> problems)
        {
            var known = new Dictionary<string, PackSource>(StringComparer.Ordinal);
            if (packs == null) return known;

            // Every pack of the list, so an item in a broken pack is not reported a second time.
            var listed = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < packs.Count; i++)
            {
                if (IsPackValid(packs[i], i, goods, decors, listed, problems)) known.Add(packs[i].Id, packs[i]);
            }

            int openGoods = 0;
            foreach (GoodSource good in goods)
            {
                CheckLink(good.Id, good.PackId, listed, problems);
                if (string.IsNullOrEmpty(good.PackId) && !good.Discontinued) openGoods++;
            }

            foreach (DecorSource decor in decors) CheckLink(decor.Id, decor.PackId, listed, problems);

            if (packs.Count > 0 && openGoods < MinOpenGoods)
            {
                problems.Add(new DataProblem(
                    Severity.Error, "packs",
                    "only " + openGoods + " goods are open from the start, there must be " + MinOpenGoods + " or more"));
            }

            return known;
        }

        private static string FindPack(string packId, Dictionary<string, PackSource> knownPacks) =>
            !string.IsNullOrEmpty(packId) && knownPacks.ContainsKey(packId) ? packId : null;

        private static void CheckLink(
            string itemId, string packId, HashSet<string> listed, List<DataProblem> problems)
        {
            if (string.IsNullOrEmpty(packId) || listed.Contains(packId)) return;

            problems.Add(new DataProblem(
                Severity.Error, itemId ?? string.Empty, "its pack " + packId + " is not in the catalog"));
        }

        private static bool IsPackValid(
            PackSource pack, int index, IReadOnlyList<GoodSource> goods, IReadOnlyList<DecorSource> decors,
            HashSet<string> listed, List<DataProblem> problems)
        {
            var check = new ItemCheck(problems, "pack", index, pack.Id);
            check.Id(PackId, listed);
            if (pack.Id != null) listed.Add(pack.Id);
            if (pack.Price < MinPackPrice || pack.Price > MaxPackPrice)
            {
                check.Error("price must be from " + MinPackPrice + " to " + MaxPackPrice);
            }

            if (pack.Level < 1 || pack.Level > MaxPackLevel) check.Error("level must be from 1 to " + MaxPackLevel);

            bool hasItem = false;
            foreach (GoodSource good in goods) hasItem |= good.PackId == pack.Id;
            foreach (DecorSource decor in decors) hasItem |= decor.PackId == pack.Id;
            if (pack.Kind != ShelfKind.Wood) CheckShelfPack(pack, goods, hasItem, check);
            else if (!hasItem) check.Error("no item belongs to this pack");
            check.ShortName(pack.ShortName);

            return !check.IsRejected;
        }

        private static void CheckShelfPack(
            PackSource pack, IReadOnlyList<GoodSource> goods, bool hasItem, ItemCheck check)
        {
            if (hasItem) check.Error("a pack with a kind of shelf holds no goods and no decor");
            if (pack.ShelfGoods == null || pack.ShelfGoods.Count == 0)
            {
                check.Error("the kind of shelf is for no goods");
                return;
            }

            foreach (string id in pack.ShelfGoods)
            {
                bool isKnown = false;
                foreach (GoodSource good in goods) isKnown |= good.Id == id;
                if (!isKnown) check.Error("the kind of shelf is for " + id + ", which is not in the catalog");
            }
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

            // What the machine gives was never bought, so it has no price to give back.
            if (decor.Rarity != DecorRarity.None)
            {
                if (decor.BuyPrice != 0) check.Error("a toy of the gift machine has no price, it must be 0");
                if (!string.IsNullOrEmpty(decor.PackId)) check.Error("a toy of the gift machine is in no pack");
            }
            else if (decor.BuyPrice < MinPrice) check.Error("buy price must be 1 or more");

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
