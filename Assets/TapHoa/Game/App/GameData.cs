using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Game.App
{
    /// <summary>
    /// Turns the assets of the scene into data for the rule systems, at startup. Rules: ADR-0003, section 3. Main
    /// thread only.
    /// </summary>
    internal static class GameData
    {
        /// <summary>
        /// Reads every tuning asset. Checks all of them first, so one exception names all that break a rule. In the
        /// editor it also logs the warnings.
        /// </summary>
        /// <exception cref="InvalidOperationException">A rule is broken, or two assets give the same type.</exception>
        /// <example><code>_tunedValues = GameData.ReadTuning(_tuningAssets, _log);</code></example>
        public static TunedValue[] ReadTuning(TuningAsset[] assets, ILog log)
        {
            var problems = new List<DataProblem>();
            foreach (TuningAsset asset in assets)
            {
                asset.Check(problems);
            }

            string errors = TunedValue.Describe(problems, Severity.Error);
            if (errors.Length > 0)
            {
                throw new InvalidOperationException("Tuning rules broken: " + errors);
            }

#if UNITY_EDITOR
            string warnings = TunedValue.Describe(problems, Severity.Warning);
            if (warnings.Length > 0)
            {
                log.Warning("Tuning warnings: " + warnings);
            }
#endif

            var tunedValues = new TunedValue[assets.Length];
            var types = new HashSet<Type>();
            for (int i = 0; i < tunedValues.Length; i++)
            {
                tunedValues[i] = assets[i].CreateTunedValue();
                Type type = tunedValues[i].ValueType;
                if (!types.Add(type))
                {
                    throw new InvalidOperationException($"More than one tuning asset for {type.Name}");
                }
            }

            return tunedValues;
        }

        /// <summary>
        /// Builds the catalog. A broken item is left out and logged in every build, and the game goes on
        /// (ADR-0003, section 3).
        /// </summary>
        /// <param name="asset">The list of every item.</param>
        /// <param name="log">Gets every problem.</param>
        /// <param name="logsTime">True to log also how long it took.</param>
        /// <example><code>Catalog = GameData.BuildCatalog(_catalogAsset, _log, IsDevelopmentBuild);</code></example>
        public static IItemCatalog BuildCatalog(ItemCatalogAsset asset, ILog log, bool logsTime)
        {
            var goods = new List<GoodSource>();
            var decors = new List<DecorSource>();
            var packs = new List<PackSource>();
            var emptySlots = new List<(string ListName, int Index)>();
            var problems = new List<DataProblem>();
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            asset.ReadSources(goods, decors, emptySlots);
            asset.ReadPacks(packs, emptySlots);
            ItemCatalog catalog = CatalogRules.Build(goods, decors, packs, problems);
            stopwatch.Stop();

            foreach ((string listName, int index) in emptySlots)
            {
                log.Error($"Catalog: empty slot in {listName} at index {index}");
            }

            foreach (DataProblem problem in problems)
            {
                string text = $"Catalog: {problem.Source}: {problem.Message}";
                if (problem.Severity == Severity.Error) log.Error(text);
                else log.Warning(text);
            }

            if (logsTime)
            {
                string time = stopwatch.Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture);
                log.Info($"Catalog: {goods.Count + decors.Count} items, {time} ms");
            }

            return catalog;
        }

        /// <summary>
        /// Builds every shop map. A walkable cell that is cut off from the door is logged, and the game goes on.
        /// </summary>
        /// <exception cref="InvalidOperationException">A map breaks any other rule. Names every problem.</exception>
        /// <example><code>List&lt;ShopMap&gt; maps = GameData.BuildMaps(_mapAssets, _log);</code></example>
        public static List<ShopMap> BuildMaps(ShopMapAsset[] assets, ILog log)
        {
            var maps = new List<ShopMap>();
            var problems = new List<DataProblem>();
            foreach (ShopMapAsset asset in assets)
            {
                if (MapRules.TryBuild(asset.ToSource(), out ShopMap map, problems)) maps.Add(map);
            }

            string text = string.Join("; ", problems.Select(problem => $"{problem.Source}: {problem.Message}"));
            if (maps.Count < assets.Length)
            {
                throw new InvalidOperationException("Map rules broken: " + text);
            }

            if (problems.Count > 0)
            {
                log.Error("Map: " + text);
            }

            return maps;
        }
    }
}
