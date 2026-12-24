using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.EditMode.Cameras
{
    /// <summary>
    /// AC-1 to AC-3 of camera story 004: what the camera sees of the real shop. Reads the scene, the map and the
    /// numbers of the game.
    /// </summary>
    public class ShopWorldTests
    {
        // A little more than the temporary shopkeeper with the bounce.
        private const float ShopkeeperHeight = 1.7f;
        private const float ShelfHeight = 1.45f; // with its sign
        private const float CounterHeight = 0.9f;

        private static readonly float[] Aspects = { 1f, 1.1f, 4f / 3f, 16f / 9f, 20f / 9f };

        private Scene _scene;
        private ShopMap _map;
        private CameraTuning _tuning;
        private List<SpotMarker> _markers;

        [OneTimeSetUp]
        public void OpenShop()
        {
            _scene = EditorSceneManager.OpenPreviewScene(ShopSceneCheck.GamePath);
            _markers = FindAll<SpotMarker>();
            var problems = new List<DataProblem>();
            MapRules.TryBuild(Load<ShopMapAsset>("map_tier1").ToSource(), out _map, problems);
            _tuning = Load<CameraTuningAsset>("CameraTuning").Read();
        }

        [OneTimeTearDown]
        public void CloseShop() => EditorSceneManager.ClosePreviewScene(_scene);

        // AC-1

        [TestCaseSource(nameof(Aspects))]
        public void Shopkeeper_InEveryCornerOfTheWay_IsWhollyOnTheScreen(float aspect)
        {
            int corners = 0;
            for (int z = 0; z < _map.Depth; z++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    var cell = new Cell(x, z);
                    if (!_map.KindAt(cell).IsWalkable()) continue;

                    foreach (NVector2 corner in CornersOf(_map.CellCenter(cell), new NVector2(ShopMap.CellSize)))
                    {
                        TestEye eye = LookAt(corner, aspect);
                        Assert.IsTrue(eye.Sees(FloorSpace.ToUnity(corner)), $"Feet at {corner}");
                        Assert.IsTrue(eye.Sees(FloorSpace.ToUnity(corner, ShopkeeperHeight)), $"Head at {corner}");
                        corners++;
                    }
                }
            }

            Assert.Greater(corners, 100);
        }

        // AC-2

        [TestCaseSource(nameof(Aspects))]
        public void Play_InEveryCornerOfTheFrame_ShowsGroundEverywhereAndTheCounterOrTwoShelves(float aspect)
        {
            foreach (NVector2 corner in FrameCorners())
            {
                TestEye eye = LookAt(corner, aspect);
                AssertGroundInEveryCorner(eye, corner.ToString());

                bool seesCounter = SeesWhole(eye, _markers.Single(m => m.Kind == SpotKind.Counter), CounterHeight);
                int shelves = CountShelves(eye);
                Assert.IsTrue(seesCounter || shelves >= 2, $"At {corner}: {shelves} shelves");
            }
        }

        // Phones, one of them with a strip at the bottom, and a tablet.
        [TestCase(16f / 9f, 360f, 112f)]
        [TestCase(20f / 9f, 360f, 136f)]
        [TestCase(4f / 3f, 768f, 112f)]
        public void Decor_ShowsGroundEverywhere(float aspect, float heightDp, float coveredDp)
        {
            NVector2 near = _map.Origin;
            var whole = new FloorRect(
                near.X, near.X + _map.Width * ShopMap.CellSize, near.Y, near.Y + _map.Depth * ShopMap.CellSize);
            float fov = CameraMath.VerticalFov(_tuning.BaseFov, aspect);
            CameraPose pose = CameraMath.Decor(whole, _tuning, fov, aspect, heightDp, coveredDp);

            AssertGroundInEveryCorner(new TestEye(pose, aspect), "Decorating");
        }

        // Art bible: the camera looks over what stands in front of the shop.
        [Test]
        public void World_InFrontOfTheShop_NothingIsHigherThan60Centimetres()
        {
            FloorRect frame = _map.Anchors.CameraFrame;
            var front = new Bounds();
            front.SetMinMax(
                new Vector3(_map.Origin.X, 0.61f, frame.MinZ - _tuning.Back), new Vector3(5f, 100f, _map.Origin.Y));

            Assert.IsEmpty(FindAll<MeshRenderer>().Where(r => HasTriangleIn(r, front)).Select(r => r.name));
        }

        // One mesh holds the whole street, so its own bounds say nothing.
        private static bool HasTriangleIn(MeshRenderer part, Bounds space)
        {
            if (!part.bounds.Intersects(space)) return false;

            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] corners = mesh.vertices;
            int[] triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var bounds = new Bounds(part.transform.TransformPoint(corners[triangles[i]]), Vector3.zero);
                bounds.Encapsulate(part.transform.TransformPoint(corners[triangles[i + 1]]));
                bounds.Encapsulate(part.transform.TransformPoint(corners[triangles[i + 2]]));
                if (bounds.Intersects(space)) return true;
            }

            return false;
        }

        // AC-3

        [TestCaseSource(nameof(Aspects))]
        public void Play_InTheMiddleOfTheShop_ShowsAllFourShelves(float aspect) =>
            Assert.AreEqual(4, CountShelves(LookAt(new NVector2(0.5f, -0.125f), aspect)));

        private TestEye LookAt(NVector2 place, float aspect) => new TestEye(
            CameraMath.Play(
                place, _map.Anchors.CameraFrame, _tuning, CameraMath.VerticalFov(_tuning.BaseFov, aspect)),
            aspect);

        private IEnumerable<NVector2> FrameCorners()
        {
            FloorRect frame = _map.Anchors.CameraFrame;
            yield return new NVector2(frame.MinX, frame.MinZ);
            yield return new NVector2(frame.MaxX, frame.MinZ);
            yield return new NVector2(frame.MinX, frame.MaxZ);
            yield return new NVector2(frame.MaxX, frame.MaxZ);
        }

        private void AssertGroundInEveryCorner(TestEye eye, string where)
        {
            Bounds ground = FindAll<MeshRenderer>().Single(r => r.name == "Ground" && r.enabled).bounds;
            float farthest = FindAll<Camera>().Single().farClipPlane;
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int y in new[] { -1, 1 })
                {
                    Ray ray = eye.RayThrough(x, y);
                    Assert.Less(ray.direction.y, 0f, $"{where}: over the horizon");
                    float distance = (ray.origin.y - ground.max.y) / -ray.direction.y;
                    Vector3 hit = ray.GetPoint(distance);
                    Assert.Less(distance, farthest, where);
                    Assert.IsTrue(
                        ground.min.x < hit.x && hit.x < ground.max.x && ground.min.z < hit.z && hit.z < ground.max.z,
                        $"{where}: no ground at {hit}");
                }
            }
        }

        private int CountShelves(TestEye eye) =>
            _markers.Count(m => m.Kind == SpotKind.Shelf && SeesWhole(eye, m, ShelfHeight));

        private static bool SeesWhole(TestEye eye, SpotMarker marker, float height) =>
            CornersOf(marker.BodyCenter, marker.BodySize).All(corner =>
                eye.Sees(FloorSpace.ToUnity(corner)) && eye.Sees(FloorSpace.ToUnity(corner, height)));

        private static IEnumerable<NVector2> CornersOf(NVector2 center, NVector2 size)
        {
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 }) yield return center + new NVector2(x, z) * size / 2f;
            }
        }

        private List<T> FindAll<T>() where T : Component =>
            _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToList();

        private static T Load<T>(string name) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/TapHoa/Data/{name}.asset");
    }
}
