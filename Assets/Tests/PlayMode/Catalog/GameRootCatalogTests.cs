using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Catalog
{
    /// <summary>
    /// AC-1 to AC-3 of item-catalog story 004: GameRoot loads the catalog before every system.
    /// An error log that no test expects fails that test, so each Expect here means exactly one error.
    /// </summary>
    public class GameRootCatalogTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const int FramesToWait = 3;

        private const string FirstId = "good_first";
        private const string SecondId = "good_second";
        private const string NoIconId = "good_no_icon";
        private const string CheapId = "good_cheap";
        private const string NoSoundId = "good_no_sound";
        private const string DecorId = "decor_first";

        private readonly List<Object> _created = new List<Object>();
        private readonly List<(string Text, LogType Type)> _logs = new List<(string Text, LogType Type)>();

        private int _originalFrameRate;
        private CultureInfo _originalCulture;

        // GameRoot sets the frame rate of the whole app.
        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
            _originalCulture = CultureInfo.CurrentCulture;
            _logs.Clear();
            Application.logMessageReceived += KeepLog;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= KeepLog;
            CultureInfo.CurrentCulture = _originalCulture;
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
        public IEnumerator Assemble_GoodAndDecor_SubclassFindsBothAndGameTicks()
        {
            ItemCatalogAsset catalog = CreateCatalog(CreateGood(FirstId));
            Set(catalog, "_decors", new[] { CreateDecor(DecorId) });
            ProbeRoot root = CreateRoot(catalog);

            root.gameObject.SetActive(true);
            yield return WaitFrames(FramesToWait);

            Assert.AreEqual(FirstId, root.FoundGood?.Id);
            Assert.AreEqual(DecorId, root.FoundDecor?.Id);
            Assert.Greater(root.TickCount, 0);
        }

        [UnityTest]
        public IEnumerator Awake_CatalogMissing_LogsFieldNameAndNeverRuns([Values] bool destroyed)
        {
            ItemCatalogAsset catalog = null;
            if (destroyed)
            {
                catalog = CreateCatalog();
                Object.DestroyImmediate(catalog);
            }

            ProbeRoot root = CreateRoot(catalog);
            LogAssert.Expect(LogType.Error, new Regex(@"not set: _catalogAsset\s"));

            root.gameObject.SetActive(true);
            yield return WaitFrames(FramesToWait);
            bool commandRan = false;
            root.Run(() => commandRan = true);

            Assert.AreEqual(0, root.TickCount);
            Assert.IsFalse(commandRan);
        }

        // AC-2

        [UnityTest]
        public IEnumerator Assemble_BrokenAndWarnedItems_RunsWithTheRestAndLogsEach()
        {
            GoodAsset noIcon = CreateGood(NoIconId);
            Set(noIcon, "_icon", null);
            GoodAsset cheap = CreateGood(CheapId);
            Set(cheap, "_sellPrice", 1); // Equal to the buy price.
            GoodAsset noSound = CreateGood(NoSoundId);
            Set(noSound, "_soundMaterial", SoundMaterial.None);
            ProbeRoot root = CreateRoot(CreateCatalog(CreateGood(FirstId), noIcon, cheap, noSound));
            LogAssert.Expect(LogType.Error, new Regex(NoIconId));
            LogAssert.Expect(LogType.Error, new Regex(CheapId));

            root.gameObject.SetActive(true);
            yield return WaitFrames(FramesToWait);

            Assert.Greater(root.TickCount, 0);
            Assert.IsTrue(root.LoadedCatalog.TryGetGood(FirstId, out _));
            Assert.IsTrue(root.LoadedCatalog.TryGetGood(NoSoundId, out _));
            Assert.IsFalse(root.LoadedCatalog.TryGetGood(NoIconId, out _));
            Assert.IsFalse(root.LoadedCatalog.TryGetGood(CheapId, out _));
            CollectionAssert.AreEquivalent(new[] { NoIconId, CheapId }, IdsLogged(LogType.Error));
            // This catalog does not have the goods of the first box either.
            CollectionAssert.AreEqual(new[] { NoSoundId, "good_noodle" }, IdsLogged(LogType.Warning));
        }

        [UnityTest]
        public IEnumerator Assemble_EmptyCatalogSlot_LogsThePositionAndLoadsTheRest()
        {
            ProbeRoot root = CreateRoot(CreateCatalog(CreateGood(FirstId), null, CreateGood(SecondId)));
            LogAssert.Expect(
                LogType.Error, new Regex($@"empty slot in {ItemCatalogAsset.GoodsListName} at index 1\b"));

            root.gameObject.SetActive(true);
            yield return WaitFrames(FramesToWait);

            Assert.Greater(root.TickCount, 0);
            Assert.IsTrue(root.LoadedCatalog.TryGetGood(FirstId, out _));
            Assert.IsTrue(root.LoadedCatalog.TryGetGood(SecondId, out _));
        }

        [UnityTest]
        public IEnumerator Assemble_EveryItemBroken_TicksWithAnEmptyCatalog()
        {
            GoodAsset noIcon = CreateGood(NoIconId);
            Set(noIcon, "_icon", null);
            GoodAsset cheap = CreateGood(CheapId);
            Set(cheap, "_sellPrice", 1);
            ProbeRoot root = CreateRoot(CreateCatalog(noIcon, cheap));
            LogAssert.Expect(LogType.Error, new Regex(NoIconId));
            LogAssert.Expect(LogType.Error, new Regex(CheapId));

            root.gameObject.SetActive(true);
            yield return WaitFrames(FramesToWait);

            Assert.Greater(root.TickCount, 0);
            Assert.IsEmpty(root.LoadedCatalog.GoodsOnSale);
            Assert.IsEmpty(root.LoadedCatalog.DecorOnSale);
        }

        // Shelves story 004: the player could buy them, but never sell them.
        [UnityTest]
        public IEnumerator Assemble_GoodsWithoutAShelf_AreLoggedAndTheGameGoesOn()
        {
            ProbeRoot root = CreateRoot(CreateCatalog(CreateGood(FirstId), CreateGood(SecondId)));
            var shelves = (ShelfView[])typeof(GameRoot)
                .GetField("_shelfViews", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(root);
            SetField(typeof(GameRoot), root, "_shelfViews", new[] { shelves[0] });
            LogAssert.Expect(LogType.Error, new Regex($"^No shelf sells {SecondId}"));

            root.gameObject.SetActive(true);
            yield return WaitFrames(FramesToWait);

            Assert.Greater(root.TickCount, 0);
        }

        // AC-3

        [UnityTest]
        public IEnumerator ShopScene_Loaded_LogsNineItemsAndNoCatalogProblem()
        {
            // A culture with a decimal comma: the line must still use a dot.
            CultureInfo.CurrentCulture = new CultureInfo("vi-VN");

            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;

            Assert.AreEqual(",", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);
            GameRoot root = SceneManager.GetSceneByName(ShopScene).GetRootGameObjects()
                .SelectMany(o => o.GetComponentsInChildren<GameRoot>())
                .Single();
            bool commandRan = false;
            root.Run(() => commandRan = true);

            Assert.IsTrue(commandRan, "GameRoot is not ready or has faulted");
            Assert.IsEmpty(_logs.Where(
                l => l.Type == LogType.Error || l.Type == LogType.Exception || l.Type == LogType.Assert));
            Assert.IsEmpty(_logs.Where(
                l => l.Type == LogType.Warning && Regex.IsMatch(l.Text, "good_|decor_|[Cc]atalog")));
            Assert.AreEqual(1, _logs.Count(l => Regex.IsMatch(l.Text, @"^Catalog: 9 items, \d+\.\d{2} ms$")));
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private void KeepLog(string text, string stackTrace, LogType type) => _logs.Add((text, type));

        // The item IDs in the logs of this type, one entry for each ID a log names.
        private string[] IdsLogged(LogType type) =>
            _logs.Where(l => l.Type == type)
                .SelectMany(l => Regex.Matches(l.Text, "good_[a-z_]+").Cast<Match>())
                .Select(m => m.Value)
                .ToArray();

        /// <summary>Returns goods that pass every check with no warning.</summary>
        private GoodAsset CreateGood(string id)
        {
            var good = ScriptableObject.CreateInstance<GoodAsset>();
            _created.Add(good);

            Set(good, "_id", id);
            Set(good, "_shortName", "Mì");
            Set(good, "_buyPrice", 1);
            Set(good, "_sellPrice", 2);
            Set(good, "_unitsPerBox", 6);
            Set(good, "_icon", CreateIcon());
            Set(good, "_soundMaterial", SoundMaterial.Wrapper);
            return good;
        }

        /// <summary>Returns a decor item that passes every check with no warning.</summary>
        private DecorAsset CreateDecor(string id)
        {
            var decor = ScriptableObject.CreateInstance<DecorAsset>();
            _created.Add(decor);
            var model = new Mesh();
            _created.Add(model);

            Set(decor, "_id", id);
            Set(decor, "_shortName", "Ghế");
            Set(decor, "_buyPrice", 1);
            Set(decor, "_width", 1);
            Set(decor, "_depth", 1);
            Set(decor, "_icon", CreateIcon());
            Set(decor, "_model", model);
            return decor;
        }

        private Sprite CreateIcon()
        {
            var icon = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), Vector2.zero);
            _created.Add(icon);
            return icon;
        }

        private ItemCatalogAsset CreateCatalog(params GoodAsset[] goods)
        {
            var catalog = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalog);
            Set(catalog, "_goods", goods);
            return catalog;
        }

        /// <summary>Returns a switched off root with a camera, the tuning every root needs and this catalog.</summary>
        private ProbeRoot CreateRoot(ItemCatalogAsset catalog)
        {
            var rootObject = new GameObject("GameRoot");
            _created.Add(rootObject);
            rootObject.SetActive(false);
            var root = rootObject.AddComponent<ProbeRoot>();

            SetField(typeof(GameRoot), root, "_cameraView", rootObject.AddComponent<CameraView>());
            SetField(typeof(GameRoot), root, "_catalogAsset", catalog);
            SetField(typeof(GameRoot), root, "_mapAssets", RequiredMaps.Create(_created));
            RequiredViews.AddTo(root, _created);
            RequiredViews.AddShelves(root, catalog, _created);
            SetField(typeof(GameRoot), root, "_faultView", rootObject.AddComponent<FaultView>());
            SetField(typeof(GameRoot), root, "_tuningAssets", RequiredTuning.Create(_created));
            return root;
        }

        private static void Set(Object asset, string field, object value) =>
            SetField(asset.GetType(), asset, field, value);

        private static void SetField(System.Type type, object target, string field, object value) =>
            type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private sealed class ProbeRoot : GameRoot
        {
            public GoodDef FoundGood { get; private set; }

            public DecorDef FoundDecor { get; private set; }

            public IItemCatalog LoadedCatalog => Catalog;

            public int TickCount { get; private set; }

            // The lookup comes right after the base method, where a system would be created.
            protected override void Assemble()
            {
                base.Assemble();
                Catalog.TryGetGood(FirstId, out GoodDef good);
                Catalog.TryGetDecor(DecorId, out DecorDef decor);
                FoundGood = good;
                FoundDecor = decor;
            }

            protected override void Tick()
            {
                base.Tick();
                TickCount++;
            }
        }
    }
}
