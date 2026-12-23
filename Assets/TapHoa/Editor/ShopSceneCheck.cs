using System;
using System.Collections.Generic;
using System.Linq;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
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

        // design/gdd/ordering.md: six boxes may wait at the door.
        private const int BoxSpotCount = 6;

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
            ShopMap map = FindFirstMap(scene);
            if (map == null)
            {
                Error(problems, SceneSource, $"GameRoot names no usable map {ShopLayout.FirstMapId}");
                return problems;
            }

            List<SpotMarker> markers = FindAll<SpotMarker>(scene);
            CheckIds(markers, problems);
            CheckKinds(markers, problems);
            foreach (SpotMarker marker in markers)
            {
                CheckPlace(map, marker, problems);
            }

            return problems;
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

        private static ShopMap FindFirstMap(Scene scene)
        {
            // A broken map is reported by DataCheck, so its problems are dropped here.
            var ignored = new List<DataProblem>();
            foreach (GameRoot root in FindAll<GameRoot>(scene))
            {
                foreach (ShopMapAsset asset in root.MapAssets.Where(asset => asset != null))
                {
                    if (MapRules.TryBuild(asset.ToSource(), out ShopMap map, ignored)
                        && map.Id == ShopLayout.FirstMapId)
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
            foreach (SpotKind kind in new[] { SpotKind.Counter, SpotKind.Computer, SpotKind.Delivery })
            {
                int count = markers.Count(marker => marker.Kind == kind);
                if (count != 1) Error(problems, SceneSource, $"there must be exactly one {kind} spot, found {count}");
            }

            if (markers.All(marker => marker.Kind != SpotKind.Shelf)) Error(problems, SceneSource, "there is no shelf");
        }

        private static void CheckPlace(ShopMap map, SpotMarker marker, List<DataProblem> problems)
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
                if (boxSpots.Count != BoxSpotCount)
                {
                    Error(problems, name, $"there must be {BoxSpotCount} box spots, found {boxSpots.Count}");
                }

                for (int i = 0; i < boxSpots.Count; i++)
                {
                    CheckOnAisle(map, name, $"box spot {i}", boxSpots[i], problems);
                }
            }
            else
            {
                CheckBody(map, marker, problems);
            }
        }

        private static void CheckBody(ShopMap map, SpotMarker marker, List<DataProblem> problems)
        {
            if (marker.BodySize.X <= 0f || marker.BodySize.Y <= 0f)
            {
                Error(problems, NameOf(marker), "the body has no size");
                return;
            }

            // A body may end exactly at the edge of a cell. A millimetre keeps that from counting as the next cell.
            const float Millimetre = 0.001f;
            NVector2 half = marker.BodySize / 2f - new NVector2(Millimetre);
            Cell from = map.WorldToCell(marker.BodyCenter - half);
            Cell to = map.WorldToCell(marker.BodyCenter + half);
            for (int z = from.Z; z <= to.Z; z++)
            {
                for (int x = from.X; x <= to.X; x++)
                {
                    var cell = new Cell(x, z);
                    if (map.KindAt(cell) == CellKind.Blocked) continue;

                    Error(problems, NameOf(marker), $"the body touches cell {cell}, which is not blocked on the map");
                    return;
                }
            }
        }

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
