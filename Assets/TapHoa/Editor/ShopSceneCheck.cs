using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Compares the objects of the shop scene with the shop map: the map does not know where the furniture stands.
    /// Rules: ADR-0003, section 5; design/gdd/shop-layout.md, AC-LAY-20. Main thread only.
    /// </summary>
    /// <example><code>List&lt;DataProblem&gt; problems = ShopSceneCheck.Run(ShopSceneCheck.GamePath);</code></example>
    public static class ShopSceneCheck
    {
        /// <summary>The scene of the game.</summary>
        public const string GamePath = "Assets/TapHoa/Scenes/Shop.unity";

        private const string SceneSource = "Shop scene";

        // ADR-0003, section 5: more than this and the shopkeeper seems to stop in front of nothing. In metres.
        private const float MaxGap = 0.2f;

        // A body may end exactly at the edge of a cell. A millimetre keeps that from counting as the next cell.
        private const float Millimetre = 0.001f;

        /// <summary>
        /// Opens a scene where the user cannot see it, checks it and closes it again, also after an exception. The
        /// scenes the user has open stay as they are.
        /// </summary>
        /// <example><code>problems.AddRange(ShopSceneCheck.Run(ShopSceneCheck.GamePath));</code></example>
        public static List<DataProblem> Run(string scenePath) => Run(scenePath, Check);

        /// <summary>Does the same with another check.</summary>
        /// <example><code>ShopSceneCheck.Run(path, scene => new List&lt;DataProblem&gt;());</code></example>
        public static List<DataProblem> Run(string scenePath, Func<Scene, List<DataProblem>> check)
        {
            Scene scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                return check(scene);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>
        /// Checks an open scene against the map of tier 1 that its <see cref="GameRoot"/> names. The source of a
        /// problem is the ID of the spot, or its object name when it has no ID.
        /// </summary>
        /// <example><code>List&lt;DataProblem&gt; problems = ShopSceneCheck.Check(previewScene);</code></example>
        public static List<DataProblem> Check(Scene scene)
        {
            var problems = new List<DataProblem>();
            CheckMapSlots(scene, problems);
            CheckShelves(scene, problems);
            CheckRingViews(scene, problems);
            CheckBoxes(scene, problems);
            CheckCustomers(scene, problems);
            CheckDecor(scene, problems);
            ShopMap map = FindMap(scene, ShopLayout.FirstMapId);
            if (map == null)
            {
                Error(problems, SceneSource, $"GameRoot names no usable map {ShopLayout.FirstMapId}");
                return problems;
            }

            List<SpotMarker> markers = FindAll<SpotMarker>(scene);
            CheckIds(markers, problems);
            CheckKinds(markers, problems);

            // The player chooses where these stand, and the layout checks it.
            markers.RemoveAll(marker => marker.IsExtra);
            int before = problems.Count;
            CheckPlaces(scene, map, markers.Where(marker => !marker.IsInBigShopOnly).ToList(), problems);
            CheckBigShop(scene, markers, isSmallShopFine: problems.Count == before, problems);
            return problems;
        }

        private static void CheckPlaces(
            Scene scene, ShopMap map, List<SpotMarker> markers, List<DataProblem> problems)
        {
            foreach (SpotMarker marker in markers) CheckPlace(map, marker, markers, problems);

            CheckRings(scene, map, markers, problems);
        }

        // design/gdd/shop-tier.md: the big shop keeps every spot of the small one and adds shelves.
        private static void CheckBigShop(
            Scene scene, List<SpotMarker> markers, bool isSmallShopFine, List<DataProblem> problems)
        {
            foreach (GameRoot root in FindAll<GameRoot>(scene))
            {
                bool isAdded = false;
                foreach (ShelfView view in root.ShelfViews.Where(view => view != null))
                {
                    if (isAdded && !view.Marker.IsInBigShopOnly)
                    {
                        Error(problems, NameOf(view.Marker), "must stand before the shelves of the big shop in the list");
                    }

                    isAdded |= view.Marker.IsInBigShopOnly;
                }
            }

            if (!markers.Any(marker => marker.IsInBigShopOnly)) return;

            ShopMap map = FindMap(scene, ShopSize.BigMapId);
            if (map == null)
            {
                Error(problems, SceneSource, $"GameRoot names no usable map {ShopSize.BigMapId}");
                return;
            }

            // The same spots stand in both shops, so the same mistake would be reported twice.
            if (isSmallShopFine) CheckPlaces(scene, map, markers, problems);
        }

        // GameRoot does not start with an empty slot or with two maps of one ID.
        private static void CheckMapSlots(Scene scene, List<DataProblem> problems)
        {
            foreach (GameRoot root in FindAll<GameRoot>(scene))
            {
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (ShopMapAsset asset in root.MapAssets)
                {
                    if (asset == null) Error(problems, root.name, "a map slot is empty");
                    else if (!ids.Add(asset.ToSource().Id)) Error(problems, root.name, $"{asset.name} is listed twice");
                }
            }
        }

        private static void CheckShelves(Scene scene, List<DataProblem> problems)
        {
            foreach (GameRoot root in FindAll<GameRoot>(scene))
            {
                List<ShelfView> every = root.ShelfViews.Concat(root.ExtraShelfViews).ToList();
                List<ShelfView> views = every.Where(view => view != null).ToList();
                if (views.Count != every.Count) Error(problems, root.name, "a shelf slot is empty");

                foreach (SpotMarker marker in FindAll<SpotMarker>(scene).Where(m => m.Kind == SpotKind.Shelf))
                {
                    int count = views.Count(view => view.Marker == marker);
                    if (count != 1) Error(problems, NameOf(marker), $"GameRoot must list the shelf once, found {count}");
                }

                foreach (ShelfView view in views.Where(view => !view.HasAllParts))
                {
                    Error(problems, NameOf(view.Marker), "a part of the shelf model is not set");
                }

                foreach (ShelfView view in root.ExtraShelfViews.Where(view => view != null && !view.Marker.IsExtra))
                {
                    Error(problems, NameOf(view.Marker), "the player buys this shelf, so it must be marked as extra");
                }

                CheckRows(root, views, problems);
                CheckShelfGoods(root, views, problems);
            }
        }

        // design/gdd/shelves.md, Tuning Knobs: a unit without a place in the model could not be drawn.
        private static void CheckRows(GameRoot root, List<ShelfView> views, List<DataProblem> problems)
        {
            foreach (ShelfTuningAsset asset in root.TuningAssets.OfType<ShelfTuningAsset>())
            {
                ShelfTuning tuning = asset.Read();
                foreach (ShelfView view in views.Where(v => v.RowCount * tuning.SlotsPerRow != tuning.Capacity))
                {
                    Error(
                        problems, NameOf(view.Marker),
                        $"{view.RowCount} rows of {tuning.SlotsPerRow} are not the shelf capacity {tuning.Capacity}");
                }
            }
        }

        // design/gdd/shelves.md: what the shelves sell in a new shop. Each kind has at most one shelf.
        private static void CheckShelfGoods(GameRoot root, List<ShelfView> views, List<DataProblem> problems)
        {
            if (root.CatalogAsset == null) return;

            // Nobody could fill such a shelf.
            foreach (ShelfView view in views.Where(view => view.Marker.Good != null))
            {
                GoodAsset good = view.Marker.Good;
                if (!root.CatalogAsset.Goods.Contains(good))
                {
                    Error(problems, NameOf(view.Marker), $"{good.name} is not in the catalog");
                }
                else if (!string.IsNullOrEmpty(good.ToSource().PackId) && !view.Marker.IsInBigShopOnly
                    && !view.Marker.IsExtra)
                {
                    Error(problems, NameOf(view.Marker), $"{good.name} is not open in a new shop");
                }
            }

            // Any shelf can sell any goods, and customers carry them.
            foreach (GoodAsset good in root.CatalogAsset.Goods.Where(good => good != null))
            {
                int count = root.GoodModels.Count(model => model != null && model.Good == good && model.SignMaterial != null);
                if (count != 1) Error(problems, good.name, $"needs one model with a sign, found {count}");
            }

            foreach (IGrouping<GoodAsset, ShelfView> shelves in views.Distinct().Where(view => view.Marker.Good != null)
                .GroupBy(view => view.Marker.Good).Where(shelves => shelves.Count() > 1))
            {
                Error(problems, shelves.Key.name, $"{shelves.Count()} shelves sell these goods");
            }
        }

        private static void CheckRingViews(Scene scene, List<DataProblem> problems)
        {
            foreach (GameRoot root in FindAll<GameRoot>(scene))
            {
                List<RingView> views = root.RingViews.Where(view => view != null).ToList();
                if (views.Count != root.RingViews.Count) Error(problems, root.name, "a ring slot is empty");

                foreach (SpotMarker marker in FindAll<SpotMarker>(scene).Where(m => m.Kind != SpotKind.Shelf))
                {
                    int count = views.Count(view => view.Marker == marker);
                    if (count != 1) Error(problems, NameOf(marker), $"GameRoot must list the ring once, found {count}");
                }

                foreach (RingView view in views)
                {
                    if (view.Marker.Kind == SpotKind.Shelf)
                    {
                        Error(problems, NameOf(view.Marker), "a shelf has no ring");
                    }
                    else if (!view.HasAllParts)
                    {
                        Error(problems, NameOf(view.Marker), "a part of the ring is not set");
                    }
                }
            }
        }

        private static void CheckCustomers(Scene scene, List<DataProblem> problems)
        {
            foreach (GameRoot root in FindAll<GameRoot>(scene))
            {
                bool hasCustomers = root.CustomersView != null && root.CustomersView.HasAllParts;
                if (!hasCustomers) Error(problems, root.name, "the customers view or a part of it is not set");

                bool hasShopkeeper = root.ShopkeeperView != null && root.ShopkeeperView.HasAllParts;
                if (!hasShopkeeper) Error(problems, root.name, "the shopkeeper view or a part of it is not set");

                bool hasCheckout = root.CheckoutView != null && root.CheckoutView.HasAllParts;
                if (!hasCheckout) Error(problems, root.name, "the checkout view or a part of it is not set");
            }
        }

        private static void CheckDecor(Scene scene, List<DataProblem> problems)
        {
            foreach (GameRoot root in FindAll<GameRoot>(scene))
            {
                foreach ((string name, bool isUsable) in root.DecorViews)
                {
                    if (!isUsable) Error(problems, root.name, $"the {name} or a part of it is not set");
                }

                // A view that is not there was named above.
                if (root.CatalogAsset == null || root.DecorViews.Any(view => !view.IsUsable)) continue;

                foreach (DecorAsset decor in root.CatalogAsset.Decors.Where(decor => decor != null))
                {
                    DecorSource source = decor.ToSource();
                    int cells = source.Width * source.Depth;
                    if (cells <= root.ColoredCellCount) continue;

                    Error(problems, source.Id, $"takes {cells} cells, the grid can colour {root.ColoredCellCount}");
                }
            }
        }

        private static void CheckBoxes(Scene scene, List<DataProblem> problems)
        {
            foreach (GameRoot root in FindAll<GameRoot>(scene))
            {
                if (root.TuningAssets.Any(tuning => tuning == null)) Error(problems, root.name, "a tuning slot is empty");

                bool hasCourier = root.CourierView != null && root.CourierView.HasAllParts;
                if (!hasCourier) Error(problems, root.name, "the courier view or a part of it is not set");

                bool hasBoxes = root.BoxesView != null && root.BoxesView.HasAllParts;
                if (!hasBoxes) Error(problems, root.name, "the boxes view or a part of it is not set");

                OrderingTuningAsset asset = root.TuningAssets.OfType<OrderingTuningAsset>().FirstOrDefault();
                if (asset == null)
                {
                    Error(problems, root.name, "GameRoot has no Ordering Tuning");
                    continue;
                }

                // design/gdd/ordering.md, Tuning Knobs: every box needs a place at the door.
                OrderingTuning tuning = asset.Read();
                foreach (SpotMarker marker in FindAll<SpotMarker>(scene).Where(m => m.Kind == SpotKind.Delivery))
                {
                    int count = marker.ReadBoxSpots().Count;
                    if (count == tuning.MaxDoorBoxes) continue;

                    Error(problems, NameOf(marker), $"there must be {tuning.MaxDoorBoxes} box spots, found {count}");
                }

                bool isKnown = root.CatalogAsset == null || root.CatalogAsset.Goods.Any(
                    good => good != null && good.ToSource().Id == tuning.FirstBoxGoodId);
                if (!isKnown) Error(problems, asset.name, $"{tuning.FirstBoxGoodId} is not in the catalog");
            }
        }

        // design/gdd/interaction-ring.md, AC-RNG-16. The smallest radius is checked with the numbers themselves.
        private static void CheckRings(
            Scene scene, ShopMap map, List<SpotMarker> markers, List<DataProblem> problems)
        {
            InteractionTuningAsset asset = FindAll<GameRoot>(scene)
                .SelectMany(root => root.TuningAssets).OfType<InteractionTuningAsset>().FirstOrDefault();
            if (asset == null)
            {
                Error(problems, SceneSource, "GameRoot has no Interaction Tuning");
                return;
            }

            InteractionTuning tuning = asset.Read();
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i].Kind != SpotKind.Shelf) CheckUnderRing(map, markers[i], tuning, problems);

                for (int j = i + 1; j < markers.Count; j++) CheckSpacing(markers[i], markers[j], tuning, problems);
            }
        }

        private static void CheckSpacing(
            SpotMarker first, SpotMarker second, InteractionTuning tuning, List<DataProblem> problems)
        {
            // Two shelves may share floor. So may a shelf and the counter or the computer: no rule needs them apart.
            bool hasShelf = first.Kind == SpotKind.Shelf || second.Kind == SpotKind.Shelf;
            bool hasDelivery = first.Kind == SpotKind.Delivery || second.Kind == SpotKind.Delivery;
            if (hasShelf && !hasDelivery) return;

            float distance = NVector2.Distance(first.Center, second.Center);
            float needed = tuning.MinDistance(first.Kind, second.Kind);
            if (distance >= needed - Millimetre) return;

            Error(problems, NameOf(first), string.Format(
                CultureInfo.InvariantCulture, "{0:F2} m to {1}, at least {2:F2} m are needed", distance, NameOf(second),
                needed));
        }

        // Decor may stand on the floor and in the alley, and it would cover the ring.
        private static void CheckUnderRing(
            ShopMap map, SpotMarker marker, InteractionTuning tuning, List<DataProblem> problems)
        {
            float radius = tuning.Radius(marker.Kind) - Millimetre;
            Cell from = map.WorldToCell(marker.Center - new NVector2(radius));
            Cell to = map.WorldToCell(marker.Center + new NVector2(radius));
            for (int z = from.Z; z <= to.Z; z++)
            {
                for (int x = from.X; x <= to.X; x++)
                {
                    var cell = new Cell(x, z);
                    if (map.KindAt(cell) != CellKind.Floor && map.KindAt(cell) != CellKind.Alley) continue;

                    var half = new NVector2(ShopMap.CellSize / 2f);
                    NVector2 middle = map.CellCenter(cell);
                    NVector2 nearest = NVector2.Clamp(marker.Center, middle - half, middle + half);
                    if (NVector2.Distance(nearest, marker.Center) >= radius) continue;

                    Error(problems, NameOf(marker), $"the ring lies on cell {cell}, which can take decor");
                    return;
                }
            }
        }

        private static ShopMap FindMap(Scene scene, string mapId)
        {
            // A broken map is reported by DataCheck, so its problems are dropped here.
            var ignored = new List<DataProblem>();
            foreach (GameRoot root in FindAll<GameRoot>(scene))
            {
                foreach (ShopMapAsset asset in root.MapAssets.Where(asset => asset != null))
                {
                    if (MapRules.TryBuild(asset.ToSource(), out ShopMap map, ignored)
                        && map.Id == mapId)
                    {
                        return map;
                    }
                }
            }

            return null;
        }

        private static List<T> FindAll<T>(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToList();

        private static void CheckIds(List<SpotMarker> markers, List<DataProblem> problems)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var shelfIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (SpotMarker marker in markers)
            {
                if (string.IsNullOrWhiteSpace(marker.Id)) Error(problems, marker.name, "the spot has no ID");
                else if (!ids.Add(marker.Id)) Error(problems, marker.Id, "two spots have this ID");

                if (marker.Kind != SpotKind.Shelf) continue;
                if (string.IsNullOrWhiteSpace(marker.ShelfId)) Error(problems, NameOf(marker), "the shelf has no ID");
                else if (!shelfIds.Add(marker.ShelfId)) Error(problems, NameOf(marker), "two shelves have the same ID");
                if (marker.Good == null) Error(problems, NameOf(marker), "the shelf sells nothing");
            }
        }

        private static void CheckKinds(List<SpotMarker> markers, List<DataProblem> problems)
        {
            foreach (SpotKind kind in new[]
                { SpotKind.Counter, SpotKind.Computer, SpotKind.Delivery, SpotKind.GiftMachine })
            {
                int count = markers.Count(marker => marker.Kind == kind);
                if (count != 1) Error(problems, SceneSource, $"there must be exactly one {kind} spot, found {count}");
            }

            if (markers.All(marker => marker.Kind != SpotKind.Shelf)) Error(problems, SceneSource, "there is no shelf");
        }

        private static void CheckPlace(
            ShopMap map, SpotMarker marker, List<SpotMarker> markers, List<DataProblem> problems)
        {
            string name = NameOf(marker);
            if (marker.transform.rotation != Quaternion.identity || marker.transform.lossyScale != Vector3.one)
            {
                Error(problems, name, "the object is turned or scaled, but its measures are not");
            }

            CheckOnAisle(map, name, "the spot", marker.Center, problems);

            if (marker.Kind == SpotKind.Shelf)
            {
                CheckOnAisle(map, name, "the place where customers take goods", marker.PickSpot, problems);
            }

            if (marker.Kind == SpotKind.Delivery)
            {
                IReadOnlyList<NVector2> boxSpots = marker.ReadBoxSpots();
                for (int i = 0; i < boxSpots.Count; i++)
                {
                    CheckOnAisle(map, name, $"box spot {i}", boxSpots[i], problems);
                }
            }
            else if (IsBodyOnBlocked(map, marker, problems))
            {
                CheckGaps(map, marker, markers, problems);
            }
        }

        private static bool IsBodyOnBlocked(ShopMap map, SpotMarker marker, List<DataProblem> problems)
        {
            if (marker.BodySize.X <= 0f || marker.BodySize.Y <= 0f)
            {
                Error(problems, NameOf(marker), "the body has no size");
                return false;
            }

            (Cell from, Cell to) = CellsUnder(map, marker);
            for (int z = from.Z; z <= to.Z; z++)
            {
                for (int x = from.X; x <= to.X; x++)
                {
                    var cell = new Cell(x, z);
                    if (map.KindAt(cell) == CellKind.Blocked) continue;

                    Error(problems, NameOf(marker), $"the body touches cell {cell}, which is not blocked on the map");
                    return false;
                }
            }

            return true;
        }

        private static (Cell From, Cell To) CellsUnder(ShopMap map, SpotMarker marker)
        {
            NVector2 half = marker.BodySize / 2f - new NVector2(Millimetre);
            return (map.WorldToCell(marker.BodyCenter - half), map.WorldToCell(marker.BodyCenter + half));
        }

        private static void CheckGaps(
            ShopMap map, SpotMarker marker, List<SpotMarker> markers, List<DataProblem> problems)
        {
            var sides = new[]
            {
                (Side: FilledSides.Left, X: -1, Z: 0), (Side: FilledSides.Right, X: 1, Z: 0),
                (Side: FilledSides.Near, X: 0, Z: -1), (Side: FilledSides.Far, X: 0, Z: 1),
            };
            foreach ((FilledSides side, int x, int z) in sides)
            {
                float gap = FindGap(map, marker, markers, x, z);
                if (gap <= MaxGap + Millimetre || (marker.FilledSides & side) != 0) continue;

                string metres = gap.ToString("F2", CultureInfo.InvariantCulture);
                problems.Add(new DataProblem(
                    Severity.Warning, NameOf(marker),
                    $"{metres} m of empty floor on the {side} side that nobody can walk on. Fill it, then mark the side"));
            }
        }

        // The widest gap between this side of the body and a cell one can walk on. 0 when another body or the end of
        // the shop comes first.
        private static float FindGap(
            ShopMap map, SpotMarker marker, List<SpotMarker> markers, int stepX, int stepZ)
        {
            (Cell from, Cell to) = CellsUnder(map, marker);
            float widest = 0f;
            for (int z = from.Z; z <= to.Z; z++)
            {
                for (int x = from.X; x <= to.X; x++)
                {
                    var next = new Cell(x + stepX, z + stepZ);
                    while (map.KindAt(next) == CellKind.Blocked && !IsUnderBody(map, next, markers))
                    {
                        next = new Cell(next.X + stepX, next.Z + stepZ);
                    }

                    if (!map.KindAt(next).IsWalkable()) continue;

                    // From the middle of the body to the near edge of that cell, without the half of the body.
                    NVector2 toCell = map.CellCenter(next) - marker.BodyCenter;
                    float distance = toCell.X * stepX + toCell.Y * stepZ - ShopMap.CellSize / 2f;
                    float half = (stepX != 0 ? marker.BodySize.X : marker.BodySize.Y) / 2f;
                    widest = Math.Max(widest, distance - half);
                }
            }

            return widest;
        }

        private static bool IsUnderBody(ShopMap map, Cell cell, List<SpotMarker> markers) =>
            markers.Any(marker =>
            {
                if (marker.BodySize.X <= 0f || marker.BodySize.Y <= 0f) return false;

                (Cell from, Cell to) = CellsUnder(map, marker);
                return cell.X >= from.X && cell.X <= to.X && cell.Z >= from.Z && cell.Z <= to.Z;
            });

        private static void CheckOnAisle(
            ShopMap map, string name, string what, NVector2 point, List<DataProblem> problems)
        {
            Cell cell = map.WorldToCell(point);
            if (map.KindAt(cell) != CellKind.Aisle)
            {
                Error(problems, name, $"{what} is on cell {cell}, which is not an aisle cell");
            }
        }

        private static string NameOf(SpotMarker marker) =>
            string.IsNullOrWhiteSpace(marker.Id) ? marker.name : marker.Id;

        private static void Error(List<DataProblem> problems, string source, string message) =>
            problems.Add(new DataProblem(Severity.Error, source, message));
    }
}
