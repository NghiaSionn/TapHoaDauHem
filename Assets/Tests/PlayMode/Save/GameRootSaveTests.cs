using System;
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
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Save
{
    /// <summary>
    /// Save-load story 004: GameRoot loads and saves real files. An error that no test expects fails that test.
    /// </summary>
    public class GameRootSaveTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        // Story 004, AC-1: the money is on the disk this soon after spending it.
        private const float MaxWaitSeconds = 5f;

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

        private string MainPath => Path.Combine(SaveFolder, "shop.json");

        private string BackupPath => Path.Combine(SaveFolder, "shop.bak.json");

        // Story 004, AC-1 and AC-2

        [UnityTest]
        public IEnumerator Shop_SpendCloseAndReopen_HasTheMoneyBack()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            GameRoot root = GameObject.Find("GameRoot").GetComponent<GameRoot>();
            Assert.AreEqual(60, WalletOf(root).Balance);
            Assert.AreEqual(LoadOutcome.NewGame, ServiceOf(root).Outcome);
            Assert.IsFalse(File.Exists(MainPath));

            root.Run(() => WalletOf(root).TrySpend(10, MoneyReason.Restock));
            yield return WaitForFile();
            Assert.AreEqual(50, BalanceIn(MainPath));
            yield return SceneManager.UnloadSceneAsync(ShopScene);
            File.WriteAllText(Path.Combine(SaveFolder, "shop.tmp"), "cut sh");
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);

            root = GameObject.Find("GameRoot").GetComponent<GameRoot>();
            Assert.AreEqual(50, WalletOf(root).Balance);
            Assert.AreEqual(LoadOutcome.LoadedMain, ServiceOf(root).Outcome);
            Assert.IsFalse(File.Exists(Path.Combine(SaveFolder, "shop.tmp")));
        }

        // design/gdd/money.md, rule 10

        [UnityTest]
        public IEnumerator Shop_ReopenedAfterHalfAnHour_HasSoldTheGoodsOnTheShelves()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            GameRoot root = GameObject.Find("GameRoot").GetComponent<GameRoot>();
            root.Run(() => WalletOf(root).TrySpend(10, MoneyReason.Restock));
            yield return WaitForFile();
            yield return SceneManager.UnloadSceneAsync(ShopScene);
            var json = new JsonUtilityJson();
            json.TryRead(File.ReadAllText(MainPath), out SaveFileData file);
            file.last_save_time = DateTime.UtcNow.AddMinutes(-30).ToString("o");
            File.WriteAllText(MainPath, json.Write(file));
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);

            // Fifteen could go, and twelve stood there: three of each kind, for 5, 10, 6 and 2.
            root = GameObject.Find("GameRoot").GetComponent<GameRoot>();
            Assert.AreEqual(50 + 69, WalletOf(root).Balance);
        }

        [TestCase(-7, 130, 3)]
        [TestCase(-10, 0, 4)]
        [TestCase(60, 130, 3)]
        public void Awake_SavedMinutesAgo_HasTheClockAfterTheAbsence(int savedAt, double timeOfDay, int day)
        {
            PutFile(DateTime.UtcNow.AddMinutes(savedAt), balance: 45);

            ProbeRoot root = StartRoot();

            GameClock clock = ClockOf(root);
            Assert.AreEqual(45, WalletOf(root).Balance);
            Assert.AreEqual(timeOfDay, clock.TimeOfDay);
            Assert.AreEqual(day, clock.DayCount);
            Assert.AreEqual(500.25, clock.GameTime);
            CollectionAssert.AreEqual(new[] { "loaded 45", $"now {clock.Phase}" }, root.Events);
        }

        [Test]
        public void Awake_NewGame_IsTheMorningOfDayOne()
        {
            ProbeRoot root = StartRoot();

            Assert.AreEqual(1, ClockOf(root).DayCount);
            Assert.AreEqual(0, ClockOf(root).TimeOfDay);
            CollectionAssert.AreEqual(new[] { "loaded 60", "now Morning" }, root.Events);
        }

        // Story 004, AC-3

        [UnityTest]
        public IEnumerator Background_ThenQuit_SavesOnceBeforeTheClockStops()
        {
            ProbeRoot root = StartRoot();
            root.Run(() => WalletOf(root).TrySpend(10, MoneyReason.Restock));
            yield return WaitForFile();
            yield return null;
            root.Events.Clear();
            root.Run(() => WalletOf(root).Add(3, MoneyReason.Sale));

            Send(root, "OnApplicationPause", true);
            Send(root, "OnApplicationPause", true);
            Send(root, "OnApplicationQuit");

            CollectionAssert.AreEqual(new[] { "captured, running" }, root.Events);
            Assert.IsTrue(ClockOf(root).HasPause(PauseReason.Background));
            Assert.AreEqual(53, BalanceIn(MainPath));
            Assert.AreEqual(50, BalanceIn(BackupPath));
        }

        // The save on the way out had to wait for a slow write, which is over by the time the app closes.
        [Test]
        public void Quit_AfterAPauseThatCouldNotSave_Saves()
        {
            ProbeRoot root = StartRoot();
            Send(root, "OnApplicationPause", true);
            root.Events.Clear();
            typeof(SaveService).GetField("_isRequested", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(ServiceOf(root), true);

            Send(root, "OnApplicationQuit");
            Send(root, "OnApplicationQuit");

            CollectionAssert.AreEqual(new[] { "captured, paused" }, root.Events);
        }

        [Test]
        public void Quit_WithoutAPauseBefore_Saves()
        {
            ProbeRoot root = StartRoot();

            Send(root, "OnApplicationQuit");

            Assert.AreEqual(60, BalanceIn(MainPath));
        }

        [Test]
        public void Background_AfterAFault_SavesNothing()
        {
            ProbeRoot root = StartRoot();
            LogAssert.Expect(LogType.Error, new Regex("broken command"));
            root.Run(() => throw new InvalidOperationException("broken command"));

            Send(root, "OnApplicationPause", true);
            Send(root, "OnApplicationQuit");

            Assert.IsFalse(File.Exists(MainPath));
        }

        [Test]
        public void Background_AfterAFailedAssembly_SavesNothing()
        {
            LogAssert.Expect(LogType.Error, new Regex("No tuning asset for SaveTuning"));
            var assets = RequiredTuning.Create(_created).Where(a => !(a is SaveTuningAsset)).ToArray();
            ProbeRoot root = StartRoot(assets);

            Send(root, "OnApplicationPause", true);
            Send(root, "OnApplicationQuit");

            Assert.IsEmpty(Directory.GetFiles(SaveFolder));
        }

        [Test]
        public void OnDestroy_WaitsForTheRunningWrite()
        {
            ProbeRoot root = StartRoot();
            var storage = new HungStorage();
            typeof(GameRoot).GetField("_storage", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(root, storage);

            Object.DestroyImmediate(root.gameObject);

            CollectionAssert.AreEqual(new[] { 1000 }, storage.Waits);
        }

        // Story 006, AC-1

        [Test]
        public void ReleaseBuild_HasNoTestScreensAndNoTestSection()
        {
            ProbeRoot root = StartRoot(isDevelopmentBuild: false);

            Send(root, "OnApplicationQuit");

            Assert.AreEqual(0, root.transform.childCount);
            Assert.AreEqual(60, BalanceIn(MainPath));
            StringAssert.DoesNotContain("\"test\"", File.ReadAllText(MainPath));
        }

        private IEnumerator WaitForFile()
        {
            float end = Time.realtimeSinceStartup + MaxWaitSeconds;
            while (!File.Exists(MainPath) && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.IsTrue(File.Exists(MainPath));
        }

        private void PutFile(DateTime savedAt, int balance)
        {
            var file = new SaveFileData
            {
                format_version = 1,
                game_version = "0.1.0",
                last_save_time = savedAt.ToString("o"),
                sections = new[]
                {
                    Section("money", $"{{\"v\":1,\"balance\":{balance},\"decor_spent\":0}}"),
                    Section("clock", "{\"v\":1,\"game_time\":500.25,\"time_of_day\":130.0,\"day_count\":3}"),
                    Section("probe", "{}"),
                    Section("test", $"{{\"v\":1,\"purchases\":0,\"balance\":{balance},\"filler\":\"\"}}"),
                },
            };
            Directory.CreateDirectory(SaveFolder);
            File.WriteAllText(MainPath, new JsonUtilityJson().Write(file));
        }

        private static SaveSectionData Section(string key, string data) =>
            new SaveSectionData { key = key, data = data };

        private static int BalanceIn(string path)
        {
            new JsonUtilityJson().TryRead(File.ReadAllText(path), out SaveFileData file);
            string money = file.sections.Single(s => s.key == "money").data;
            return int.Parse(Regex.Match(money, "\"balance\":(\\d+)").Groups[1].Value);
        }

        private ProbeRoot StartRoot(TuningAsset[] assets = null, bool isDevelopmentBuild = true)
        {
            var rootObject = new GameObject("GameRoot");
            _created.Add(rootObject);
            rootObject.SetActive(false);
            var catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalogAsset);

            var root = rootObject.AddComponent<ProbeRoot>();
            root.IsDevelopment = isDevelopmentBuild;
            SetField(root, "_cameraView", rootObject.AddComponent<CameraView>());
            SetField(root, "_catalogAsset", catalogAsset);
            SetField(root, "_mapAssets", RequiredMaps.Create(_created));
            RequiredViews.AddTo(root, _created);
            SetField(root, "_faultView", rootObject.AddComponent<FaultView>());
            SetField(root, "_tuningAssets", assets ?? RequiredTuning.Create(_created));
            rootObject.SetActive(true);
            return root;
        }

        private static void SetField(GameRoot root, string name, object value) => typeof(GameRoot)
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, value);

        private static object FieldOf(GameRoot root, string name) => typeof(GameRoot)
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(root);

        private static GameClock ClockOf(GameRoot root) => (GameClock)FieldOf(root, "_clock");

        private static SaveService ServiceOf(GameRoot root) => (SaveService)FieldOf(root, "_saveService");

        private static IWallet WalletOf(GameRoot root) => (IWallet)typeof(GameRoot)
            .GetProperty("Wallet", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(root);

        // Unity's own messages. Nothing else in a test can send the app away.
        private static void Send(GameRoot root, string message, params object[] arguments) => typeof(GameRoot)
            .GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(root, arguments);

        private sealed class ProbeRoot : GameRoot, ISaveSection
        {
            public List<string> Events { get; } = new List<string>();

            public bool IsDevelopment { get; set; }

            public string Key => "probe";

            public int LoadOrder => 0;

            public bool CanRestoreFromBackup => false;

            protected override bool IsDevelopmentBuild => IsDevelopment;

            public string Capture()
            {
                Events.Add(Clock.IsPaused ? "captured, paused" : "captured, running");
                return "{}";
            }

            public bool TryRestore(string json, LoadReport report) => true;

            public void SetNewGame()
            {
            }

            public void SetDamaged() => Events.Add("damaged");

            protected override void Assemble()
            {
                base.Assemble();
                SaveService.Register(this);
                SaveService.Loaded += () => Events.Add("loaded " + Wallet.Balance);
                Clock.PhaseChanged += change => Events.Add((change.Instant ? "now " : "") + change.To);
            }
        }
    }
}
