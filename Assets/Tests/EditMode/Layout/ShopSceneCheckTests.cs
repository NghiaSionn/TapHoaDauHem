using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using NVector2 = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>
    /// AC-1 to AC-3 of shop-layout story 005. The broken scenes are the real one, opened where nobody sees it and
    /// never saved.
    /// </summary>
    public class ShopSceneCheckTests
    {
        private const string MapPath = "Assets/TapHoa/Data/map_tier1.asset";
        private const string MenuPath = "TapHoa/Kiểm dữ liệu";

        private Scene _scene;
        private GoodAsset _otherGood;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.OpenPreviewScene(ShopSceneCheck.GamePath);
            _otherGood = ScriptableObject.CreateInstance<GoodAsset>();
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            Object.DestroyImmediate(_otherGood);
        }

        // AC-1

        [Test]
        public void Check_SceneOfTheGame_FindsNothing() => Assert.IsEmpty(ShopSceneCheck.Check(_scene));

        [TestCase("spot_counter", SpotKind.Counter, -1.2f, -2.6f, -1f, -1.625f, 3f, 0.75f)]
        [TestCase("spot_computer", SpotKind.Computer, -2.6f, -2.6f, -3.7f, -2.5f, 0.55f, 0.9f)]
        [TestCase("spot_shelf_noodle", SpotKind.Shelf, -2.4f, 1.75f, -2.4f, 2.875f, 1.3f, 0.75f)]
        [TestCase("spot_shelf_soda", SpotKind.Shelf, -0.65f, 1.75f, -0.65f, 2.875f, 1.3f, 0.75f)]
        [TestCase("spot_shelf_snack", SpotKind.Shelf, 1.1f, 1.75f, 1.1f, 2.875f, 1.3f, 0.75f)]
        [TestCase("spot_shelf_candy", SpotKind.Shelf, 2.9f, 1.0375f, 2.9f, 2.125f, 0.975f, 0.675f)]
        public void Marker_WithABody_HasTheMeasuresOfTheGdd(
            string id, SpotKind kind, float x, float z, float bodyX, float bodyZ, float width, float depth)
        {
            SpotMarker marker = Find(id);

            Assert.AreEqual(kind, marker.Kind);
            AssertNear(x, z, marker.Center);
            AssertNear(bodyX, bodyZ, marker.BodyCenter);
            AssertNear(width, depth, marker.BodySize);
        }

        [TestCase("noodle")]
        [TestCase("soda")]
        [TestCase("snack")]
        [TestCase("candy")]
        [TestCase("coffee")]
        public void Marker_Shelf_SellsItsGoodAndIsPickedFromTheSameSpot(string name)
        {
            SpotMarker marker = Find("spot_shelf_" + name);

            Assert.AreEqual("shelf_" + name, marker.ShelfId);
            Assert.AreEqual("good_" + name, marker.Good.name);
            Assert.AreEqual(marker.Center, marker.PickSpot);
        }

        [Test]
        public void Marker_Delivery_HasSixBoxSpotsInOrder()
        {
            SpotMarker marker = Find("spot_delivery");

            AssertNear(3.8f, -2.4f, marker.Center);
            IReadOnlyList<NVector2> spots = marker.ReadBoxSpots();
            Assert.AreEqual(6, spots.Count);
            for (int i = 0; i < spots.Count; i++)
            {
                AssertNear(3.8f + (i % 3 - 1) * 0.55f, -2.4f + (i / 3 - 0.5f) * 0.6f, spots[i]);
            }
        }

        [Test]
        public void Scene_OfTheGame_HasNoColliders()
        {
            Assert.IsEmpty(_scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Collider>(true)));
        }

        // AC-2

        private static readonly (string Name, Action<ShopSceneCheckTests> Break, string Source, string Mention)[]
            BrokenScenes =
            {
                ("shelf moved 0.75 m", t => t.Move("spot_shelf_soda", 0f, 0.75f), "spot_shelf_soda", null),
                ("ring centre off the aisle", t => t.MoveOnlyTheCenter("spot_counter", 0f, 0.9f),
                    "spot_counter", "the spot is on cell"),
                ("body one cell to the right", t => t.Shift("spot_counter", "_bodyOffset", 0.75f, 0f),
                    "spot_counter", "body"),
                ("body without size", t => t.Set("spot_computer", "_bodySize", p => p.vector2Value = Vector2.zero),
                    "spot_computer", "no size"),
                ("pick spot on the shelf", t => t.Shift("spot_shelf_candy", "_pickOffset", 0f, 1f),
                    "spot_shelf_candy", "customers take goods"),
                ("box spot on the floor", t => t.BoxSpot(3).position += Vector3.left * 2f,
                    "spot_delivery", "box spot 3"),
                ("five box spots", t => t.Set("spot_delivery", "_boxSpots", p => p.arraySize = 5),
                    "spot_delivery", "found 5"),
                ("empty box spot", t => t.Set("spot_delivery", "_boxSpots",
                    p => p.GetArrayElementAtIndex(0).objectReferenceValue = null), "spot_delivery", "found 5"),
                ("same spot ID", t => t.Set("spot_shelf_soda", "_id", p => p.stringValue = "spot_counter"),
                    "spot_counter", "two spots"),
                ("no spot ID", t => t.Set("spot_shelf_soda", "_id", p => p.stringValue = ""),
                    "Shelf soda", "no ID"),
                ("same shelf ID", t => t.Set("spot_shelf_soda", "_shelfId", p => p.stringValue = "shelf_noodle"),
                    "spot_shelf_", "same ID"),
                ("no shelf ID", t => t.Set("spot_shelf_soda", "_shelfId", p => p.stringValue = null),
                    "spot_shelf_soda", "shelf has no ID"),
                ("shelf without goods", t => t.Set("spot_shelf_soda", "_good", p => p.objectReferenceValue = null),
                    "spot_shelf_soda", "sells nothing"),
                ("no counter", t => t.Remove("spot_counter"), "Shop scene|GameRoot", "one Counter spot, found 0"),
                ("no computer", t => t.Remove("spot_computer"), "Shop scene|GameRoot", "one Computer spot, found 0"),
                ("no delivery", t => t.Remove("spot_delivery"), "Shop scene|GameRoot", "one Delivery spot, found 0"),
                ("no shelves", t => t.RemoveShelves(), "Shop scene|GameRoot|good_", "no shelf"),
                ("no map", t => t.SetMaps(), "Shop scene", "map_tier1"),
                ("empty map slot", t => t.SetMaps(LoadMap(), LoadBigMap(), null), "GameRoot", "slot is empty"),
                ("same map twice", t => t.SetMaps(LoadMap(), LoadBigMap(), LoadMap()), "GameRoot", "listed twice"),
                ("spot turned", t => t.Find("spot_delivery").transform.Rotate(0f, 1f, 0f),
                    "spot_delivery", "turned or scaled"),
                ("spot scaled", t => t.Find("spot_counter").transform.localScale = new Vector3(1f, 2f, 1f),
                    "spot_counter", "turned or scaled"),
                ("shelf not in GameRoot", t => t.SetShelves(p => p.DeleteArrayElementAtIndex(3)),
                    "shelf_candy", "list the shelf once, found 0"),
                ("shelf twice in GameRoot", t => t.SetShelves(p => p.InsertArrayElementAtIndex(0)),
                    "spot_shelf_noodle", "list the shelf once, found 2"),
                ("empty shelf slot", t => t.SetShelves(p => p.InsertArrayElementAtIndex(4),
                    p => p.GetArrayElementAtIndex(4).objectReferenceValue = null), "GameRoot", "a shelf slot is empty"),
                ("two shelves for noodles", t => t.Set("spot_shelf_soda", "_good",
                    p => p.objectReferenceValue = t.Find("spot_shelf_noodle").Good), "good_noodle", "2 shelves sell"),
                ("shelf with two boards", t => SetOn(
                    t.Find("spot_shelf_snack").GetComponent<ShelfView>(), "_rowHeights", p => p.arraySize = 2),
                    "spot_shelf_snack", "2 rows of 6 are not the shelf capacity 18"),
                ("shelf without its picture", t => SetOn(
                    t.Find("spot_shelf_snack").GetComponent<ShelfView>(), "_icon", p => p.objectReferenceValue = null),
                    "spot_shelf_snack", "a part of the shelf model is not set"),
                ("goods that no catalog has", t => t.Set("spot_shelf_soda", "_good",
                    p => p.objectReferenceValue = t._otherGood), "spot_shelf_soda", "is not in the catalog"),

                // Unlocks story 004: a new shop sells what is open, and every shelf can sell every kind.
                ("shelf with goods of a pack", t => t.Set("spot_shelf_soda", "_good",
                    p => p.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GoodAsset>(
                        "Assets/TapHoa/Data/good_fish_sauce.asset")), "spot_shelf_soda", "is not open in a new shop"),
                ("goods without a model", t => t.SetOnRoot("_goodModels", p => p.arraySize--),
                    "good_phone_card", "needs one model with a sign, found 0"),
                ("shopkeeper without the bubble", t => SetOn(
                    t._scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ShopkeeperView>(true)).First(),
                    "_noShelf", p => p.objectReferenceValue = null),
                    "GameRoot", "the shopkeeper view or a part of it"),
                ("shopkeeper without the cash register", t => SetOn(
                    t._scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ShopkeeperView>(true)).First(),
                    "_checkoutFirst", p => p.objectReferenceValue = null),
                    "GameRoot", "the shopkeeper view or a part of it"),

                // Interaction-ring story 003, AC-3.
                ("two rings too near", t => t.MoveOnlyTheCenter("spot_computer", 0.2f, 0f),
                    "spot_computer|spot_counter", "1.20 m to spot_"),
                ("shelf area on the delivery ring", t => t.MoveOnlyTheCenter("spot_shelf_candy", 0.9f, -1.5f),
                    "spot_shelf_candy|spot_delivery", "at least 2.25 m are needed"),
                ("ring on floor that takes decor", t => t.Move("spot_delivery", -0.2f, 0f),
                    "spot_delivery", "which can take decor"),
                ("ring not in GameRoot", t => t.SetOnRoot("_ringViews", p => p.DeleteArrayElementAtIndex(1)),
                    "spot_computer", "list the ring once, found 0"),
                ("ring twice in GameRoot", t => t.SetOnRoot("_ringViews", p => p.InsertArrayElementAtIndex(0)),
                    "spot_counter", "list the ring once, found 2"),
                ("empty ring slot", t => t.SetOnRoot("_ringViews", p => p.InsertArrayElementAtIndex(3),
                    p => p.GetArrayElementAtIndex(3).objectReferenceValue = null), "GameRoot", "a ring slot is empty"),
                ("ring on a shelf", t =>
                {
                    RingView ring = t.Find("spot_shelf_soda").gameObject.AddComponent<RingView>();
                    t.SetOnRoot("_ringViews", p => p.InsertArrayElementAtIndex(3),
                        p => p.GetArrayElementAtIndex(3).objectReferenceValue = ring);
                }, "spot_shelf_soda", "a shelf has no ring"),
                ("ring without its disc", t => SetOn(
                    t.Find("spot_delivery").GetComponent<RingView>(), "_disc", p => p.objectReferenceValue = null),
                    "spot_delivery", "a part of the ring is not set"),
                ("no numbers for the rings", t => t.SetOnRoot("_tuningAssets", RemoveRingNumbers),
                    "Shop scene", "no Interaction Tuning"),

                // Ordering story 004 and carry-stock story 005.
                ("no couriers", t => t.SetOnRoot("_courierView", p => p.objectReferenceValue = null),
                    "GameRoot", "the courier view or a part of it is not set"),
                ("no boxes", t => t.SetOnRoot("_boxesView", p => p.objectReferenceValue = null),
                    "GameRoot", "the boxes view or a part of it is not set"),
                ("no numbers for the orders", t => t.SetOnRoot("_tuningAssets", RemoveOrderNumbers),
                    "GameRoot", "no Ordering Tuning"),
                ("empty tuning slot", t => t.SetOnRoot("_tuningAssets", p => p.InsertArrayElementAtIndex(0),
                    p => p.GetArrayElementAtIndex(0).objectReferenceValue = null), "GameRoot", "a tuning slot is empty"),

                // Regular customers story 003.
                ("no speech bubble", t => t.SetOnRoot("_speechView", p => p.objectReferenceValue = null),
                    "GameRoot", "the speech bubble or a part of it is not set"),
                ("no thoughts", t => t.SetOnRoot("_thoughtView", p => p.objectReferenceValue = null),
                    "GameRoot", "the thoughts of the guests or a part of it is not set"),
                ("no regulars", t => t.SetOnRoot("_regularsAsset", p => p.objectReferenceValue = null),
                    "GameRoot", "the clothes of the regulars or a part of it is not set"),
                ("a regular without clothes", t => SetOn(
                    t._scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<CustomerModel>(true)).First(),
                    "_guests", p => p.arraySize--),
                    "GameRoot", "the clothes of the regulars or a part of it is not set"),

                // Funny customers story 002.
                ("no funny guests", t => t.SetOnRoot("_funnyGuestsAsset", p => p.objectReferenceValue = null),
                    "GameRoot", "the things of the funny guests or a part of it is not set"),
                ("a funny guest without a thing", t => SetOn(
                    t._scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<CustomerModel>(true)).First(),
                    "_funnyLooks", p => p.arraySize--),
                    "GameRoot", "the things of the funny guests or a part of it is not set"),

                // Decorate mode stories 003 and 004, computer panel story 003.
                ("no decor", t => t.SetOnRoot("_decorView", p => p.objectReferenceValue = null),
                    "GameRoot", "the decor view or a part of it is not set"),
                ("no grid", t => t.SetOnRoot("_decorGridView", p => p.objectReferenceValue = null),
                    "GameRoot", "the decor grid view or a part of it is not set"),
                ("no HUD", t => t.SetOnRoot("_hudView", p => p.objectReferenceValue = null),
                    "GameRoot", "the HUD view or a part of it is not set"),
                ("no computer panel", t => t.SetOnRoot("_panelView", p => p.objectReferenceValue = null),
                    "GameRoot", "the computer panel view or a part of it is not set"),
                ("no decorate screen", t => t.SetOnRoot("_decorUiView", p => p.objectReferenceValue = null),
                    "GameRoot", "the decorate screen view or a part of it is not set"),
                ("no flying pictures", t => t.SetOnRoot("_flyView", p => p.objectReferenceValue = null),
                    "GameRoot", "the fly view or a part of it is not set"),
                ("no audio", t => t.SetOnRoot("_audio", p => p.objectReferenceValue = null),
                    "GameRoot", "the audio or a part of it is not set"),
                ("no guide arrow", t => t.SetOnRoot("_guideArrowView", p => p.objectReferenceValue = null),
                    "GameRoot", "the guide arrow view or a part of it is not set"),
                ("panel cell without its price", t => SetOn(
                    t._scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<PanelCellView>(true)).First(),
                    "_price", p => p.objectReferenceValue = null),
                    "GameRoot", "the computer panel view or a part of it is not set"),
                ("one coloured cell", t => SetOn(
                    t._scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<DecorGridView>(true)).First(),
                    "_cells", p => p.arraySize = 1), "decor_rug|decor_", "takes 4 cells, the grid can colour 1"),

                // Shop-tier story 001.
                ("no big map", t => t.SetMaps(LoadMap()), "Shop scene", "map_tier2"),
                ("shelf of the big shop in the wall", t => t.Move("spot_shelf_coffee", 0f, 0.75f),
                    "spot_shelf_coffee", null),
                ("shelf of the big shop too early in the list", t => t.SetShelves(p => p.MoveArrayElement(3, 4)),
                    "spot_shelf_candy", "before the shelves of the big shop"),
            };

        // The Range below is a constant. A new row must not be forgotten.
        [Test]
        public void BrokenScenes_AllOfThem_AreRun() => Assert.AreEqual(65, BrokenScenes.Length);

        [Test]
        public void Check_OneThingBroken_IsNamed([NUnit.Framework.Range(0, 64)] int index)
        {
            (string name, Action<ShopSceneCheckTests> breakIt, string source, string mention) = BrokenScenes[index];
            breakIt(this);

            List<DataProblem> problems = ShopSceneCheck.Check(_scene);

            Assert.IsNotEmpty(problems, name);
            foreach (DataProblem problem in problems)
            {
                Assert.AreEqual(Severity.Error, problem.Severity);
                Assert.IsTrue(source.Split('|').Any(problem.Source.Contains), $"{name}: {problem.Source}");
            }

            // Moving a shelf breaks three things at once: the ring, the pick spot and the body.
            if (mention == null) return;
            Assert.IsTrue(problems.Any(problem => problem.Message.Contains(mention)), name);

            // Two sources: goods also lose their shelf.
            if (!source.Contains("|")) Assert.AreEqual(1, problems.Count, name);
        }

        [Test]
        public void Check_TwoCounters_SaysThereAreTwo()
        {
            SpotMarker second = Object.Instantiate(Find("spot_counter"), Find("spot_counter").transform.parent);
            SetOn(second, "_id", p => p.stringValue = "spot_counter_2");

            List<DataProblem> problems = ShopSceneCheck.Check(_scene);

            // It also lies on the first ring and GameRoot does not know it.
            Assert.AreEqual(3, problems.Count);
            Assert.IsTrue(problems.Any(problem => problem.Message.Contains("one Counter spot, found 2")));
        }

        // Shopkeeper-control story 007, AC-3: the gaps of the furniture, measured without the marks.
        [Test]
        public void Check_NoSideMarkedAsFilled_WarnsAboutTheTwoGaps()
        {
            foreach (SpotMarker marker in Markers().ToList()) SetOn(marker, "_filledSides", p => p.intValue = 0);

            List<DataProblem> problems = ShopSceneCheck.Check(_scene);

            Assert.IsTrue(problems.All(problem => problem.Severity == Severity.Warning));
            CollectionAssert.AreEquivalent(
                new[] { "spot_shelf_candy 0.41 m Left", "spot_shelf_snack 0.25 m Right" },
                problems.Select(problem =>
                    $"{problem.Source} {problem.Message.Substring(0, 6)} {Regex.Match(problem.Message, "Left|Right|Near|Far")}"));
        }

        [Test]
        public void Check_WrongSideMarked_StillWarns()
        {
            Set("spot_shelf_candy", "_filledSides", p => p.intValue = (int)(FilledSides.Right | FilledSides.Far));

            StringAssert.StartsWith("0.41 m", ShopSceneCheck.Check(_scene).Single().Message);
        }

        [Test]
        public void Run_SceneOfTheGame_LeavesTheOpenScenesAlone()
        {
            int previews = EditorSceneManager.previewSceneCount;
            string open = SceneManager.GetActiveScene().path;
            int count = SceneManager.sceneCount;

            Assert.IsEmpty(ShopSceneCheck.Run(ShopSceneCheck.GamePath));

            Assert.AreEqual(previews, EditorSceneManager.previewSceneCount);
            Assert.AreEqual(open, SceneManager.GetActiveScene().path);
            Assert.AreEqual(count, SceneManager.sceneCount);
        }

        [Test]
        public void Run_CheckThrows_ClosesTheSceneAnyway()
        {
            int previews = EditorSceneManager.previewSceneCount;

            Assert.Throws<InvalidOperationException>(() => ShopSceneCheck.Run(
                ShopSceneCheck.GamePath, scene => throw new InvalidOperationException("boom")));

            Assert.AreEqual(previews, EditorSceneManager.previewSceneCount);
        }

        // AC-3

        [Test]
        public void MenuAndBuild_BrokenMap_ReportTheDataAndTheScene()
        {
            ShopMapAsset map = LoadMap();
            SetOn(map, "_id", p => p.stringValue = "map_other");
            try
            {
                LogAssert.Expect(LogType.Error, new Regex("^Data check: .*map_"));
                LogAssert.Expect(LogType.Error, new Regex("^Data check: Shop scene: "));
                LogAssert.Expect(LogType.Log, new Regex("Errors: 2, warnings: 0"));
                Assert.IsTrue(EditorApplication.ExecuteMenuItem(MenuPath));

                string message = Assert.Throws<BuildFailedException>(
                    () => new DataCheckBeforeBuild().OnPreprocessBuild(null)).Message;
                StringAssert.Contains("Errors: 2", message);
                StringAssert.Contains("Shop scene: ", message);
            }
            finally
            {
                SetOn(map, "_id", p => p.stringValue = "map_tier1");
                EditorUtility.ClearDirty(map);
            }
        }

        [Test]
        public void RunProject_GameAsItIs_FindsNothing() => Assert.IsEmpty(DataCheck.RunProject());

        private static ShopMapAsset LoadMap() => AssetDatabase.LoadAssetAtPath<ShopMapAsset>(MapPath);

        private static ShopMapAsset LoadBigMap() =>
            AssetDatabase.LoadAssetAtPath<ShopMapAsset>("Assets/TapHoa/Data/map_tier2.asset");

        private SpotMarker Find(string id) => Markers().Single(marker => marker.Id == id);

        private IEnumerable<SpotMarker> Markers() =>
            _scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<SpotMarker>(true));

        private void SetShelves(params Action<SerializedProperty>[] changes) => SetOnRoot("_shelfViews", changes);

        private void SetOnRoot(string field, params Action<SerializedProperty>[] changes)
        {
            GameRoot root = _scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<GameRoot>()).Single();
            foreach (Action<SerializedProperty> change in changes) SetOn(root, field, change);
        }

        private static void RemoveRingNumbers(SerializedProperty assets) => Remove<InteractionTuningAsset>(assets);

        private static void RemoveOrderNumbers(SerializedProperty assets) => Remove<OrderingTuningAsset>(assets);

        private static void Remove<T>(SerializedProperty assets) where T : TuningAsset
        {
            for (int i = assets.arraySize - 1; i >= 0; i--)
            {
                if (assets.GetArrayElementAtIndex(i).objectReferenceValue is T)
                {
                    assets.DeleteArrayElementAtIndex(i);
                }
            }
        }

        private Transform BoxSpot(int index) => Find("spot_delivery").transform.Find("Box Spot " + index);

        private void Move(string id, float x, float z) => Find(id).transform.position += new Vector3(x, 0f, z);

        private void MoveOnlyTheCenter(string id, float x, float z)
        {
            Move(id, x, z);
            Shift(id, "_bodyOffset", -x, -z);
        }

        private void Shift(string id, string field, float x, float z) =>
            Set(id, field, p => p.vector2Value += new Vector2(x, z));

        private void Set(string id, string field, Action<SerializedProperty> write) => SetOn(Find(id), field, write);

        private void SetMaps(params ShopMapAsset[] maps)
        {
            GameRoot root = _scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<GameRoot>(true))
                .Single(found => found != null);
            SetOn(root, "_mapAssets", p =>
            {
                p.arraySize = maps.Length;
                for (int i = 0; i < maps.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = maps[i];
            });
        }

        private void Remove(string id) => Object.DestroyImmediate(Find(id).gameObject);

        private void RemoveShelves()
        {
            foreach (SpotMarker shelf in Markers().Where(marker => marker.Kind == SpotKind.Shelf).ToList())
            {
                Object.DestroyImmediate(shelf.gameObject);
            }
        }

        private static void SetOn(Object target, string field, Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            write(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssertNear(float x, float z, NVector2 actual)
        {
            Assert.AreEqual(x, actual.X, 0.001f);
            Assert.AreEqual(z, actual.Y, 0.001f);
        }
    }
}
