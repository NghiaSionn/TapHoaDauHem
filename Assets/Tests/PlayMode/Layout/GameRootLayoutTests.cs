using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using NVector2 = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Layout
{
    /// <summary>
    /// Shop-layout story 006: GameRoot makes the layout and the pathfinder. An error log that no test expects fails
    /// that test, so each Expect here means exactly one error.
    /// </summary>
    public class GameRootLayoutTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const int FramesToWait = 3;

        private readonly List<Object> _created = new List<Object>();

        private int _originalFrameRate;

        // GameRoot sets the frame rate of the whole app.
        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();

            if (SceneManager.GetSceneByName(ShopScene).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(ShopScene);
            }

            Application.targetFrameRate = _originalFrameRate;
        }

        // AC-1

        [UnityTest]
        public IEnumerator Shop_FirstTime_IsEmptyAndEveryShelfCanBeReached()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            GameRoot root = GameObject.Find("GameRoot").GetComponent<GameRoot>();
            var layout = Read<IShopLayoutRead>(root, "Layout");
            var pathfinder = Read<IPathfinder>(root, "Pathfinder");

            Assert.AreEqual(16, layout.Width);
            Assert.AreEqual(11, layout.Depth);
            Assert.IsEmpty(layout.Placed);
            Assert.IsEmpty(layout.Tray);
            SpotMarker[] shelves = Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Exclude)
                .Where(marker => marker.Kind == SpotKind.Shelf).ToArray();
            Assert.AreEqual(4, shelves.Length);
            var path = new List<NVector2>();
            foreach (SpotMarker shelf in shelves)
            {
                Assert.IsTrue(pathfinder.TryFindPath(layout.Anchors.AlleyPoint, shelf.PickSpot, path), shelf.Id);
                Assert.AreEqual(shelf.PickSpot, path.Last());
            }
        }

        // AC-2

        [UnityTest]
        public IEnumerator Shop_PlaceCloseAndReopen_HasTheDecorBack()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            GameRoot root = GameObject.Find("GameRoot").GetComponent<GameRoot>();
            var layout = (ShopLayout)Read<IShopLayoutRead>(root, "Layout");
            string decor = AnyDecor(root);
            layout.AddToTray(decor, 31);
            layout.AddToTray(decor, 32);
            Cell cell = FirstValidCell(layout, decor);
            Assert.IsTrue(layout.PlaceFromTray(0, cell, Facing.Deg270).Ok);
            string before = layout.Capture();

            Leave(root);
            yield return SceneManager.UnloadSceneAsync(ShopScene);
            StringAssert.Contains("layout", File.ReadAllText(Path.Combine(SaveFolder, "shop.json")));
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);

            root = GameObject.Find("GameRoot").GetComponent<GameRoot>();
            var reopened = (ShopLayout)Read<IShopLayoutRead>(root, "Layout");
            Assert.AreNotSame(layout, reopened);
            Assert.AreEqual(before, reopened.Capture());
            Assert.AreEqual(cell, reopened.Placed.Single().Origin);
            Assert.AreEqual(Facing.Deg270, reopened.Placed.Single().Facing);
            Assert.AreEqual(31, reopened.Placed.Single().PricePaid);
            Assert.AreEqual(32, reopened.Tray.Single().PricePaid);
        }

        // AC-3

        [UnityTest]
        public IEnumerator Assemble_NoMap_LogsTheMissingMapAndNeverTicks()
        {
            LogAssert.Expect(LogType.Error, new Regex("map_tier1 is missing"));

            yield return AssertNeverTicks();
        }

        [UnityTest]
        public IEnumerator Assemble_EmptyMapSlot_LogsTheSlotAndNeverTicks()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"not set: _mapAssets\[1\]\s"));

            yield return AssertNeverTicks(CreateMap(), null);
        }

        [UnityTest]
        public IEnumerator Assemble_BrokenMaps_LogsEveryProblemAndNeverTicks()
        {
            ShopMapAsset first = CreateMap("_depth", 10);
            ShopMapAsset second = CreateMap("_id", "map_tier2");
            SetField(typeof(ShopMapAsset), second, "_door", new Vector2(-1f, 2.9f));
            LogAssert.Expect(
                LogType.Error, new Regex("Map rules broken: map_tier1: .*depth.*; map_tier2: .*door"));

            yield return AssertNeverTicks(first, second);
        }

        [UnityTest]
        public IEnumerator Assemble_TwoMapsWithOneId_LogsTheIdAndNeverTicks()
        {
            LogAssert.Expect(LogType.Error, new Regex("Two maps have the ID map_tier1"));

            yield return AssertNeverTicks(CreateMap(), CreateMap());
        }

        [UnityTest]
        public IEnumerator Assemble_NoSharedTuning_LogsItsTypeAndNeverTicks()
        {
            LogAssert.Expect(LogType.Error, new Regex("No tuning asset for SharedTuning"));
            TuningAsset[] assets = RequiredTuning.Create(_created).Where(a => !(a is SharedTuningAsset)).ToArray();

            ProbeRoot root = StartRoot(assets, CreateMap());
            yield return WaitFrames();

            Assert.AreEqual(0, root.TickCount);
        }

        [UnityTest]
        public IEnumerator Assemble_MapWithACellCutOff_LogsOneErrorAndPlaysOn()
        {
            ShopMapAsset map = CreateMap();
            var rows = (string[])typeof(ShopMapAsset)
                .GetField("_rows", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(map);
            rows[8] = "XLLLLLSSSLLL...S";
            LogAssert.Expect(LogType.Error, new Regex("Map: map_tier1: 1 walkable cells"));

            ProbeRoot root = StartRoot(RequiredTuning.Create(_created), map);
            yield return WaitFrames();

            Assert.Greater(root.TickCount, 0);
            Assert.AreEqual(16, Read<IShopLayoutRead>(root, "Layout").Width);
        }

        private IEnumerator AssertNeverTicks(params ShopMapAsset[] maps)
        {
            ProbeRoot root = StartRoot(RequiredTuning.Create(_created), maps);
            yield return WaitFrames();

            Assert.AreEqual(0, root.TickCount);
        }

        private static IEnumerator WaitFrames()
        {
            for (int i = 0; i < FramesToWait; i++)
            {
                yield return null;
            }
        }

        private ShopMapAsset CreateMap(string field = null, object value = null)
        {
            ShopMapAsset asset = RequiredMaps.Create(_created)[0];
            if (field != null) SetField(typeof(ShopMapAsset), asset, field, value);
            return asset;
        }

        private ProbeRoot StartRoot(TuningAsset[] assets, params ShopMapAsset[] maps)
        {
            var rootObject = new GameObject("GameRoot");
            _created.Add(rootObject);
            rootObject.SetActive(false);
            var root = rootObject.AddComponent<ProbeRoot>();
            var catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalogAsset);

            SetField(typeof(GameRoot), root, "_cameraView", rootObject.AddComponent<CameraView>());
            SetField(typeof(GameRoot), root, "_catalogAsset", catalogAsset);
            SetField(typeof(GameRoot), root, "_mapAssets", maps);
            RequiredViews.AddTo(root, _created);
            SetField(typeof(GameRoot), root, "_faultView", rootObject.AddComponent<FaultView>());
            SetField(typeof(GameRoot), root, "_tuningAssets", assets);
            rootObject.SetActive(true);
            return root;
        }

        private static string AnyDecor(GameRoot root) =>
            Read<IItemCatalog>(root, "Catalog").DecorOnSale.First(decor => decor.CanRotate).Id;

        private static Cell FirstValidCell(IShopLayoutRead layout, string decor) =>
            Enumerable.Range(0, layout.Width * layout.Depth)
                .Select(i => new Cell(i % layout.Width, i / layout.Width))
                .First(cell => layout.IsValid(decor, cell, Facing.Deg270));

        // Unity's own message, as when the player presses Home.
        private static void Leave(GameRoot root) => typeof(GameRoot)
            .GetMethod("OnApplicationPause", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(root, new object[] { true });

        // Protected: only a subclass sees it, and the root of the scene is not one.
        private static T Read<T>(GameRoot root, string property) => (T)typeof(GameRoot)
            .GetProperty(property, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(root);

        private static void SetField(System.Type type, object target, string field, object value) =>
            type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private sealed class ProbeRoot : GameRoot
        {
            public int TickCount { get; private set; }

            protected override void Tick()
            {
                base.Tick();
                TickCount++;
            }
        }
    }
}
