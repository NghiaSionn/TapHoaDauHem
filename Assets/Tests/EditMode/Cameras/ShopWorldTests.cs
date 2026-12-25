using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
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
    [TestFixture("map_tier1", 4)]
    [TestFixture("map_tier2", 6)]
    public class ShopWorldTests
    {
        // A little more than the temporary shopkeeper with the bounce.
        private const float ShopkeeperHeight = 1.7f;
        private const float ShelfHeight = 1.45f; // with its sign
        private const float CounterHeight = 0.9f;

        private static readonly float[] Aspects = { 1f, 1.1f, 4f / 3f, 16f / 9f, 20f / 9f };

        private readonly string _mapId;
        private readonly int _shelfCount;
        private Scene _scene;
        private ShopMap _map;
        private CameraTuning _tuning;
        private List<SpotMarker> _markers;

        public ShopWorldTests(string mapId, int shelfCount)
        {
            _mapId = mapId;
            _shelfCount = shelfCount;
        }

        [OneTimeSetUp]
        public void OpenShop()
        {
            _scene = EditorSceneManager.OpenPreviewScene(ShopSceneCheck.GamePath);
            FindAll<ShopSizeView>().Single().Bind(isBig: _mapId == ShopSize.BigMapId);
            _markers = FindAll<SpotMarker>().Where(marker => marker.gameObject.activeInHierarchy).ToList();
            Assert.AreEqual(_shelfCount, _markers.Count(marker => marker.Kind == SpotKind.Shelf));
            var problems = new List<DataProblem>();
            MapRules.TryBuild(Load<ShopMapAsset>(_mapId).ToSource(), out _map, problems);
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

        // Art bible, part 6: whatever stands in front of the shop, the camera looks over it to the edge of the floor. A
        // straight line from the camera to that edge is the lowest where the camera is the farthest away.
        [Test]
        public void World_InFrontOfTheShop_NothingHidesItsFloor()
        {
            const float lowThing = 0.6f; // as high as the cut wall, right at the edge
            float edge = _map.Origin.Y;
            float camera = _map.Anchors.CameraFrame.MinZ - _tuning.Back;
            float slope = _tuning.Height / (edge - camera);

            Assert.Greater(edge, camera);
            Assert.IsEmpty(
                from part in FindAll<MeshRenderer>()
                where part.gameObject.activeInHierarchy
                let mesh = part.GetComponent<MeshFilter>().sharedMesh
                where mesh != null // units and guests get theirs in the game
                from corner in mesh.vertices
                let point = part.transform.TransformPoint(corner)
                where point.x > _map.Origin.X && point.x < 5f && point.z > camera && point.z < edge
                where point.y > Mathf.Max(lowThing, slope * (edge - point.z)) + 0.01f
                group point by part.name into tooHigh
                select $"{tooHigh.Key} at {tooHigh.First()}");
        }

        // AC-3

        [TestCaseSource(nameof(Aspects))]
        public void Play_InTheMiddleOfTheShop_ShowsTheFirstFourShelves(float aspect) =>
            Assert.GreaterOrEqual(CountShelves(LookAt(new NVector2(0.5f, -0.125f), aspect)), 4);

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
            float farthest = FindAll<Camera>().Single(eye => eye.enabled).farClipPlane;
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
