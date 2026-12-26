using System.Collections;
using System.Collections.Generic;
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

namespace TapHoa.Tests.PlayMode.Money
{
    /// <summary>
    /// AC-2 and AC-3 of money story 004: GameRoot makes the wallet from the money asset.
    /// An error log that no test expects fails that test, so each Expect here means exactly one error.
    /// </summary>
    public class GameRootWalletTests : GameRootTestBase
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

        // Story 004, AC-2

        [UnityTest]
        public IEnumerator Shop_LoadedTwice_StartsBothTimesWithANewWalletOfSixty()
        {
            for (int i = 0; i < 2; i++)
            {
                yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
                yield return null;

                var root = GameObject.Find("GameRoot").GetComponent<GameRoot>();
                bool isRunning = false;
                root.Run(() => isRunning = true);
                IWallet wallet = WalletOf(root);

                Assert.IsTrue(isRunning);
                Assert.AreEqual(60, wallet.Balance);
                Assert.AreEqual(0, wallet.DecorSpent);

                wallet.TrySpend(20, MoneyReason.DecorPurchase);
                wallet.Add(30, MoneyReason.Sale);
                Assert.AreEqual(70, wallet.Balance);
                yield return SceneManager.UnloadSceneAsync(ShopScene);

                // Without a save file the next start is a new shop again.
                DeleteOwnSaveFolder();
                UseOwnSaveFolder();
            }
        }

        [UnityTest]
        public IEnumerator Assemble_StartMoneyInAsset_IsTheBalanceAndLaterEditsAreNot()
        {
            MoneyTuningAsset asset = CreateMoney(75);
            ProbeRoot root = StartRoot(asset, CreateAsset<ClockTuningAsset>(), CreateAsset<SaveTuningAsset>(),
                CreateAsset<SharedTuningAsset>(), CreateAsset<ShopkeeperTuningAsset>(),
                CreateAsset<CameraTuningAsset>(),
                CreateAsset<ShelfTuningAsset>(), CreateAsset<InteractionTuningAsset>(),
                CreateAsset<OrderingTuningAsset>(), CreateAsset<CarryTuningAsset>(),
                CreateAsset<CustomerTuningAsset>(), CreateAsset<RegularTuningAsset>(),
                CreateAsset<FunnyTuningAsset>(),
                CreateAsset<PhotoTuningAsset>(), CreateAsset<LightingAsset>(), CreateAsset<FallTuningAsset>(),
                CreateAsset<TierTuningAsset>(),
                CreateAsset<AlleyTuningAsset>(),
                CreateAsset<GiftTuningAsset>(),
                CreateAsset<LevelTuningAsset>(), CreateAsset<HelperTuningAsset>(),
                CreateAsset<LitterTuningAsset>(), CreateAsset<ThiefTuningAsset>(),
                CreateAsset<StarTuningAsset>(), CreateAsset<TrophyTuningAsset>(), CreateAsset<LookTuningAsset>(),
                CreateAsset<EatTuningAsset>(), CreateAsset<BasketTuningAsset>(), CreateAsset<QrPayTuningAsset>(), CreateAsset<ThoughtTuningAsset>(), CreateAsset<CrazeTuningAsset>(), CreateAsset<CallTuningAsset>(), CreateAsset<FestivalTuningAsset>(),
                CreateAsset<CheckoutTuningAsset>(),
                CreateAsset<DecorateTuningAsset>(), CreateAsset<PanelTuningAsset>(),
                CreateAsset<HudTuningAsset>(), CreateAsset<UnlockTuningAsset>(),
                CreateAsset<GuideTuningAsset>(),
                CreateAsset<AudioTuningAsset>());
            Assert.AreEqual(75, root.BalanceAtLoad);

            SetField(typeof(MoneyTuningAsset), asset, "_startMoney", 90);
#if UNITY_EDITOR
            root.RereadTuning();
            Assert.AreEqual(90, root.TunedStartMoney);
#endif
            yield return WaitFrames(FramesToWait);

            Assert.Greater(root.TickCount, 0);
            Assert.AreEqual(75, WalletOf(root).Balance);
        }

        // Story 004, AC-3

        [UnityTest]
        public IEnumerator Assemble_NoMoneyAsset_LogsItsTypeAndNeverTicks()
        {
            LogAssert.Expect(LogType.Error, new Regex("No tuning asset for MoneyTuning"));

            yield return AssertNeverTicks();
        }

        [UnityTest]
        public IEnumerator Assemble_EmptySlot_LogsTheSlotAndNeverTicks()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"not set: _tuningAssets\[0\]\s"));

            yield return AssertNeverTicks((MoneyTuningAsset)null);
        }

        [UnityTest]
        public IEnumerator Assemble_NegativeStartMoney_LogsTheAssetAndNeverTicks()
        {
            MoneyTuningAsset asset = CreateMoney(-1);
            LogAssert.Expect(LogType.Error, new Regex($"rules broken: {asset.name}: "));

            yield return AssertNeverTicks(asset);
        }

        private IEnumerator AssertNeverTicks(params TuningAsset[] assets)
        {
            ProbeRoot root = StartRoot(assets);
            yield return WaitFrames(FramesToWait);

            Assert.AreEqual(0, root.TickCount);
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private MoneyTuningAsset CreateMoney(int startMoney)
        {
            var asset = ScriptableObject.CreateInstance<MoneyTuningAsset>();
            _created.Add(asset);
            asset.name = "SampleMoney";
            SetField(typeof(MoneyTuningAsset), asset, "_startMoney", startMoney);
            return asset;
        }

        private T CreateAsset<T>() where T : TuningAsset
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        /// <summary>Creates a root with a camera, an empty catalog and these assets, and switches it on.</summary>
        private ProbeRoot StartRoot(params TuningAsset[] assets)
        {
            var rootObject = new GameObject("GameRoot");
            _created.Add(rootObject);
            rootObject.SetActive(false);
            var root = rootObject.AddComponent<ProbeRoot>();
            var catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalogAsset);

            SetField(typeof(GameRoot), root, "_cameraView", rootObject.AddComponent<CameraView>());
            SetField(typeof(GameRoot), root, "_catalogAsset", catalogAsset);
            SetField(typeof(GameRoot), root, "_mapAssets", RequiredMaps.Create(_created));
            RequiredViews.AddTo(root, _created);
            SetField(typeof(GameRoot), root, "_faultView", rootObject.AddComponent<FaultView>());
            SetField(typeof(GameRoot), root, "_tuningAssets", assets);
            rootObject.SetActive(true);
            return root;
        }

        // Protected: only a subclass sees it, and the root of the scene is not one.
        private static IWallet WalletOf(GameRoot root) => (IWallet)typeof(GameRoot)
            .GetProperty("Wallet", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(root);

        private static void SetField(System.Type type, object target, string field, object value) =>
            type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private sealed class ProbeRoot : GameRoot
        {
            public int BalanceAtLoad { get; private set; }

            public int TickCount { get; private set; }

            public int TunedStartMoney => GetTuned<MoneyTuning>().Value.StartMoney;

            protected override void Assemble()
            {
                base.Assemble();
                SaveService.Loaded += () => BalanceAtLoad = Wallet.Balance;
            }

            protected override void Tick()
            {
                base.Tick();
                TickCount++;
            }
        }
    }
}
