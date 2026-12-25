using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEditor;
using Object = UnityEngine.Object;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Every check of the game data, shared by the menu and the check before a build. It runs the checks of the
    /// startup (<see cref="CatalogRules"/> and <see cref="TuningAsset.Check"/>) and those only the editor can do.
    /// Rules: ADR-0003, section 3. Changes no asset and logs nothing. Main thread only.
    /// </summary>
    /// <example><code>
    /// List&lt;DataProblem&gt; problems = DataCheck.Run(DataCheck.ProjectFolder, DataCheck.ReadShippedIds());
    /// </code></example>
    public static class DataCheck
    {
        /// <summary>The folder that holds the data of the game.</summary>
        /// <example><code>DataCheck.Run(DataCheck.ProjectFolder, shippedIds);</code></example>
        public const string ProjectFolder = "Assets/TapHoa";

        private const string ShippedIdsName = "shipped_ids.txt";
        private const string ShippedIdsPath = ProjectFolder + "/Data/" + ShippedIdsName;
        private const PlaceableCells KnownCells = PlaceableCells.Floor | PlaceableCells.Alley;

        /// <summary>Returns the text of the list of shipped IDs, or null when the file is missing.</summary>
        /// <example><code>string shippedIds = DataCheck.ReadShippedIds();</code></example>
        public static string ReadShippedIds() =>
            File.Exists(ShippedIdsPath) ? File.ReadAllText(ShippedIdsPath) : null;

        /// <summary>Checks all data of the game and the shop scene. The menu and every build use it.</summary>
        /// <example><code>List&lt;DataProblem&gt; problems = DataCheck.RunProject();</code></example>
        public static List<DataProblem> RunProject()
        {
            List<DataProblem> problems = Run(ProjectFolder, ReadShippedIds());
            problems.AddRange(ShopSceneCheck.Run(ShopSceneCheck.GamePath));
            problems.AddRange(ShopSceneCheck.Run(ShopSceneCheck.GamePath, UiSceneCheck.Check));
            problems.AddRange(FontCheck.Run(ProjectFolder));
            problems.AddRange(ShopSceneCheck.Run(ShopSceneCheck.GamePath, FontCheck.CheckScene));
            return problems;
        }

        /// <summary>
        /// Checks the data under a folder. The source of a problem is the file name of its asset without the
        /// extension, or shipped_ids.txt. Without exactly one item catalog the checks that need it are skipped,
        /// and the source of that problem is the folder, or the names of all the catalogs.
        /// An exception from a check is not caught.
        /// </summary>
        /// <param name="rootFolder">An asset folder without a slash at the end.</param>
        /// <param name="shippedIds">One ID on each line. Null means that the file is missing.</param>
        /// <example><code>
        /// List&lt;DataProblem&gt; problems = DataCheck.Run("Assets/TapHoa", "good_noodle\ngood_soda\n");
        /// </code></example>
        public static List<DataProblem> Run(string rootFolder, string shippedIds)
        {
            var problems = new List<DataProblem>();
            List<GoodAsset> goods = LoadAll<GoodAsset>(rootFolder);
            List<DecorAsset> decors = LoadAll<DecorAsset>(rootFolder);

            CheckAllLoad(rootFolder, problems);
            foreach (GoodAsset good in goods) CheckFileName(good, good.ToSource().Id, problems);
            foreach (PackAsset pack in LoadAll<PackAsset>(rootFolder)) CheckFileName(pack, pack.Id, problems);
            foreach (DecorAsset decor in decors) CheckFileName(decor, decor.ToSource().Id, problems);

            if (shippedIds == null) Error(problems, ShippedIdsName, "the file is missing");

            List<ItemCatalogAsset> catalogs = LoadAll<ItemCatalogAsset>(rootFolder);
            if (catalogs.Count == 1)
            {
                CheckCatalog(catalogs[0], goods, decors, problems);
                CheckPacks(catalogs[0], LoadAll<PackAsset>(rootFolder), problems);
                if (shippedIds != null) CheckShippedIds(catalogs[0], shippedIds, problems);
            }
            else
            {
                string source = catalogs.Count == 0 ? rootFolder : string.Join(", ", catalogs.Select(NameOf));
                Error(problems, source, "there must be exactly one item catalog, found " + catalogs.Count);
            }

            foreach (TuningAsset tuning in LoadAll<TuningAsset>(rootFolder)) tuning.Check(problems);
            if (catalogs.Count == 1) CheckRegulars(catalogs[0], LoadAll<RegularsAsset>(rootFolder), problems);
            foreach (FunnyGuestsAsset asset in LoadAll<FunnyGuestsAsset>(rootFolder))
            {
                FunnyGuest.Check(asset.Read(), NameOf(asset), problems);
            }

            foreach (UiTextAsset texts in LoadAll<UiTextAsset>(rootFolder)) texts.Check(problems);

            CheckMaps(rootFolder, problems);
            SoundCheck.Run(rootFolder, problems);
            return problems;
        }

        private static void CheckRegulars(
            ItemCatalogAsset catalogAsset, List<RegularsAsset> assets, List<DataProblem> problems)
        {
            if (assets.Count == 0) return;

            var goods = new List<GoodSource>();
            var decors = new List<DecorSource>();
            var packs = new List<PackSource>();
            var emptySlots = new List<(string ListName, int Index)>();
            catalogAsset.ReadSources(goods, decors, emptySlots);
            catalogAsset.ReadPacks(packs, emptySlots);

            // Its problems were found above.
            ItemCatalog catalog = CatalogRules.Build(goods, decors, packs, new List<DataProblem>());
            foreach (RegularsAsset asset in assets)
            {
                foreach (string name in asset.ReadNames())
                {
                    if (string.IsNullOrEmpty(name)) Error(problems, NameOf(asset), "a regular has no name");
                }

                RegularTopics.Check(asset.ReadGuests(), asset.ReadTopics(), catalog, NameOf(asset), problems);
            }
        }

        private static void CheckMaps(string rootFolder, List<DataProblem> problems)
        {
            List<SharedTuningAsset> shared = LoadAll<SharedTuningAsset>(rootFolder);
            foreach (ShopMapAsset asset in LoadAll<ShopMapAsset>(rootFolder))
            {
                ShopMapSource source = asset.ToSource();
                CheckFileName(asset, source.Id, problems);
                if (!MapRules.TryBuild(source, out ShopMap map, problems)) continue;

                foreach (SharedTuningAsset tuning in shared)
                {
                    MapRules.CheckClearance(map, tuning.Read().PathClearance, problems);
                }
            }
        }

        private static void CheckCatalog(
            ItemCatalogAsset catalog, List<GoodAsset> allGoods, List<DecorAsset> allDecors,
            List<DataProblem> problems)
        {
            CheckSlots(catalog, problems);

            List<GoodAsset> goods = catalog.Goods.Where(good => good != null).ToList();
            List<DecorAsset> decors = catalog.Decors.Where(decor => decor != null).ToList();
            CheckItemRules(
                goods, good => good.ToSource(),
                (sources, found) => CatalogRules.Build(sources, Array.Empty<DecorSource>(), found), problems);
            CheckItemRules(
                decors, decor => decor.ToSource(),
                (sources, found) => CatalogRules.Build(Array.Empty<GoodSource>(), sources, found), problems);
            CheckAllowedCells(decors, problems);

            foreach (Object unlisted in allGoods.Except(goods).Cast<Object>().Concat(allDecors.Except(decors)))
            {
                Error(problems, NameOf(unlisted), "the item asset is not in the catalog");
            }

            // Last: an item with any error gets no range warning.
            CheckSafeRanges(goods, decors, problems);
        }

        // One pass over the whole catalog: each rule here is about more than one asset. The ID is the file name.
        private static void CheckPacks(
            ItemCatalogAsset catalog, List<PackAsset> allPacks, List<DataProblem> problems)
        {
            var goods = new List<GoodSource>();
            var decors = new List<DecorSource>();
            var packs = new List<PackSource>();
            var emptySlots = new List<(string ListName, int Index)>();
            catalog.ReadSources(goods, decors, emptySlots);
            catalog.ReadPacks(packs, emptySlots);
            CatalogRules.CheckPacks(goods, decors, packs, problems);
            CatalogSafeRange.CheckMargin(goods, NameOf(catalog), problems);

            foreach (PackAsset unlisted in allPacks.Except(catalog.Packs))
            {
                Error(problems, NameOf(unlisted), "the pack asset is not in the catalog");
            }
        }

        private static void CheckSafeRanges(
            List<GoodAsset> goods, List<DecorAsset> decors, List<DataProblem> problems)
        {
            foreach (GoodAsset good in goods)
            {
                if (!HasError(problems, NameOf(good)))
                {
                    CatalogSafeRange.Check(good.ToSource(), NameOf(good), problems);
                }
            }

            foreach (DecorAsset decor in decors)
            {
                if (!HasError(problems, NameOf(decor)))
                {
                    CatalogSafeRange.Check(decor.ToSource(), NameOf(decor), problems);
                }
            }
        }

        private static void CheckSlots(ItemCatalogAsset catalog, List<DataProblem> problems)
        {
            var emptySlots = new List<(string ListName, int Index)>();
            catalog.ReadSources(new List<GoodSource>(), new List<DecorSource>(), emptySlots);
            catalog.ReadPacks(new List<PackSource>(), emptySlots);
            foreach ((string listName, int index) in emptySlots)
            {
                Error(problems, NameOf(catalog), "empty slot in " + listName + " at index " + index);
            }

            if (catalog.FallbackModel == null)
            {
                Error(problems, NameOf(catalog), "the fallback model is not set");
            }
        }

        // CatalogRules only knows IDs, which cannot name a file. It goes through a list in order, so building one
        // item longer each time shows which problems belong to the last asset.
        private static void CheckItemRules<TAsset, TSource>(
            List<TAsset> assets, Func<TAsset, TSource> read, Action<List<TSource>, List<DataProblem>> build,
            List<DataProblem> problems)
            where TAsset : Object
        {
            var sources = new List<TSource>(assets.Count);
            var found = new List<DataProblem>();
            int known = 0;
            foreach (TAsset asset in assets)
            {
                sources.Add(read(asset));
                found.Clear();
                build(sources, found);
                for (int i = known; i < found.Count; i++)
                {
                    problems.Add(new DataProblem(found[i].Severity, NameOf(asset), found[i].Message));
                }

                known = found.Count;
            }
        }

        private static void CheckAllowedCells(List<DecorAsset> decors, List<DataProblem> problems)
        {
            foreach (DecorAsset decor in decors)
            {
                PlaceableCells cells = decor.ToSource().AllowedCells;
                if (cells == PlaceableCells.None || (cells & ~KnownCells) != 0)
                {
                    Error(problems, NameOf(decor), "allowed cells must be Floor, Alley or both");
                }
            }
        }

        // Against the listed assets, not the built catalog: that one leaves out items with an error. A line is an ID, or
        // "item = pack": an item must stay in the pack it was shipped with, or become open for everybody.
        private static void CheckShippedIds(
            ItemCatalogAsset catalog, string shippedIds, List<DataProblem> problems)
        {
            // The pack of each listed item. A pack itself has none.
            var packOf = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (GoodAsset good in catalog.Goods.Where(good => good != null)) Add(good.ToSource().Id, good.ToSource().PackId);
            foreach (DecorAsset decor in catalog.Decors.Where(decor => decor != null)) Add(decor.ToSource().Id, decor.ToSource().PackId);
            foreach (PackAsset pack in catalog.Packs.Where(pack => pack != null)) Add(pack.Id, null);
            void Add(string id, string packId) => packOf[id ?? string.Empty] = packId ?? string.Empty;

            string[][] lines = shippedIds.Split('\n')
                .Select(line => line.Split('=').Select(part => part.Trim()).ToArray())
                .Where(parts => parts[0].Length > 0)
                .ToArray();
            foreach (string id in lines.SelectMany(parts => parts).Distinct(StringComparer.Ordinal))
            {
                if (!packOf.ContainsKey(id))
                {
                    Error(problems, ShippedIdsName, "shipped ID " + id + " is not in the catalog");
                }
            }

            foreach (IGrouping<string, string[]> item in lines.GroupBy(parts => parts[0], StringComparer.Ordinal))
            {
                if (!packOf.TryGetValue(item.Key, out string pack) || pack.Length == 0) continue;
                if (item.Any(parts => parts.Length > 1 && parts[1] == pack)) continue;

                Error(problems, ShippedIdsName, "shipped item " + item.Key + " must not move into " + pack);
            }
        }

        // An asset that lost its script has no type, so LoadAll leaves it out and no other check sees it.
        private static void CheckAllLoad(string folder, List<DataProblem> problems)
        {
            foreach (string path in AssetPaths(folder))
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                {
                    Error(
                        problems, Path.GetFileNameWithoutExtension(path),
                        "the asset cannot be loaded, its script may be missing");
                }
            }
        }

        private static void CheckFileName(Object asset, string id, List<DataProblem> problems)
        {
            if (!string.Equals(NameOf(asset), id, StringComparison.Ordinal))
            {
                Error(problems, NameOf(asset), "the file name differs from the ID \"" + id + "\"");
            }
        }

        internal static List<T> LoadAll<T>(string folder) where T : Object =>
            AssetPaths(folder)
                .Where(path => typeof(T).IsAssignableFrom(AssetDatabase.GetMainAssetTypeAtPath(path)))
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .ToList();

        // Ordered, so the report is the same on every run.
        private static IEnumerable<string> AssetPaths(string folder) =>
            AssetDatabase.GetAllAssetPaths()
                .Where(path => path.StartsWith(folder + "/", StringComparison.Ordinal)
                    && path.EndsWith(".asset", StringComparison.Ordinal))
                .OrderBy(path => path, StringComparer.Ordinal);

        private static string NameOf(Object asset) =>
            Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(asset));

        private static bool HasError(List<DataProblem> problems, string source) =>
            problems.Exists(problem => problem.Severity == Severity.Error && problem.Source == source);

        private static void Error(List<DataProblem> problems, string source, string message) =>
            problems.Add(new DataProblem(Severity.Error, source, message));
    }
}
