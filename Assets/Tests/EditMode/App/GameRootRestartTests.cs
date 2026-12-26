using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.EditMode.App
{
    /// <summary>
    /// ADR-0001: domain reload is off, so a second Play must start in the same state as the first.
    /// The project's own Play Mode setting is used, and locals of the test only survive without a reload.
    /// </summary>
    public class GameRootRestartTests
    {
        private const string ShopPath = "Assets/TapHoa/Scenes/Shop.unity";
        private const int PlayCount = 2;

        // One view switched on and one switched off.
        private const int ProbeViewCount = 2;

        // Sample assets of the probes, made again for each Play.
        private readonly List<Object> _created = new List<Object>();

        private string _saveFolder;

        // Both plays must start as new shops, and never touch the developer's own save files.
        [SetUp]
        public void SetUp()
        {
            _saveFolder = Path.Combine(Application.temporaryCachePath, "SaveTests", Guid.NewGuid().ToString("N"));
            SessionState.SetString(GameRoot.SaveFolderKey, _saveFolder);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (EditorApplication.isPlaying)
            {
                yield return new ExitPlayMode();
            }

            // Closes the shop scene. The test never saves it.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
            SessionState.EraseString(GameRoot.SaveFolderKey);
            if (Directory.Exists(_saveFolder))
            {
                Directory.Delete(_saveFolder, true);
            }
        }

        [UnityTest]
        public IEnumerator Play_Twice_StartsTheSameAndLeavesNoListeners()
        {
            EditorSceneManager.OpenScene(ShopPath);
            var listenersWhilePlaying = new List<int>();
            var listenersAfterStop = new List<int>();
            var rootsTakingCommands = new List<int>();

            for (int i = 0; i < PlayCount; i++)
            {
                yield return new EnterPlayMode(false);
                ProbeSource source = AddProbesToShop();
                yield return null;

                listenersWhilePlaying.Add(source.ListenerCount);
                rootsTakingCommands.Add(FindRoots().Count(TakesCommands));

                yield return new ExitPlayMode();

                listenersAfterStop.Add(source.ListenerCount);
            }

            CollectionAssert.AreEqual(new[] { ProbeViewCount, ProbeViewCount }, listenersWhilePlaying);
            CollectionAssert.AreEqual(new[] { 0, 0 }, listenersAfterStop);

            // The GameRoot of the shop and the probe.
            CollectionAssert.AreEqual(new[] { 2, 2 }, rootsTakingCommands);
        }

        // Added while playing: Unity cannot reliably reload scripts without a file of their own from a scene.
        private ProbeSource AddProbesToShop()
        {
            var activeView = new GameObject("Active View").AddComponent<ProbeView>();
            var inactiveObject = new GameObject("Inactive View");
            inactiveObject.SetActive(false);
            var inactiveView = inactiveObject.AddComponent<ProbeView>();

            var rootObject = new GameObject("Probe Root");
            rootObject.SetActive(false);
            var root = rootObject.AddComponent<ProbeRoot>();
            root.ProbeViews = new[] { activeView, inactiveView };
            var serialized = new SerializedObject(root);
            serialized.FindProperty("_cameraView").objectReferenceValue =
                Camera.main.GetComponent<CameraView>();
            SerializedProperty views = serialized.FindProperty("_views");
            views.arraySize = root.ProbeViews.Length;
            for (int i = 0; i < root.ProbeViews.Length; i++)
            {
                views.GetArrayElementAtIndex(i).objectReferenceValue = root.ProbeViews[i];
            }

            var catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalogAsset);
            serialized.FindProperty("_catalogAsset").objectReferenceValue = catalogAsset;
            var mapAsset = ScriptableObject.CreateInstance<ShopMapAsset>();
            _created.Add(mapAsset);
            SerializedProperty mapSlots = serialized.FindProperty("_mapAssets");
            mapSlots.arraySize = 1;
            mapSlots.GetArrayElementAtIndex(0).objectReferenceValue = mapAsset;
            serialized.FindProperty("_faultView").objectReferenceValue = rootObject.AddComponent<FaultView>();

            var tuningAssets = new TuningAsset[]
            {
                ScriptableObject.CreateInstance<MoneyTuningAsset>(),
                ScriptableObject.CreateInstance<ClockTuningAsset>(),
                ScriptableObject.CreateInstance<SaveTuningAsset>(),
                ScriptableObject.CreateInstance<SharedTuningAsset>(),
                ScriptableObject.CreateInstance<ShopkeeperTuningAsset>(),
                ScriptableObject.CreateInstance<CameraTuningAsset>(),
                ScriptableObject.CreateInstance<ShelfTuningAsset>(),
                ScriptableObject.CreateInstance<InteractionTuningAsset>(),
                ScriptableObject.CreateInstance<OrderingTuningAsset>(),
                ScriptableObject.CreateInstance<CarryTuningAsset>(),
                ScriptableObject.CreateInstance<UnlockTuningAsset>(),
                ScriptableObject.CreateInstance<CustomerTuningAsset>(),
                ScriptableObject.CreateInstance<RegularTuningAsset>(),
                ScriptableObject.CreateInstance<FunnyTuningAsset>(),
                ScriptableObject.CreateInstance<PhotoTuningAsset>(),
                ScriptableObject.CreateInstance<LightingAsset>(),
                ScriptableObject.CreateInstance<FallTuningAsset>(),
                ScriptableObject.CreateInstance<TierTuningAsset>(),
                ScriptableObject.CreateInstance<AlleyTuningAsset>(),
                ScriptableObject.CreateInstance<GiftTuningAsset>(),
                ScriptableObject.CreateInstance<LevelTuningAsset>(),
                ScriptableObject.CreateInstance<HelperTuningAsset>(),
                ScriptableObject.CreateInstance<LitterTuningAsset>(),
                ScriptableObject.CreateInstance<ThiefTuningAsset>(),
                ScriptableObject.CreateInstance<StarTuningAsset>(),
                ScriptableObject.CreateInstance<TrophyTuningAsset>(),
                ScriptableObject.CreateInstance<LookTuningAsset>(),
                ScriptableObject.CreateInstance<EatTuningAsset>(),
                ScriptableObject.CreateInstance<BasketTuningAsset>(),
                ScriptableObject.CreateInstance<QrPayTuningAsset>(),
                ScriptableObject.CreateInstance<ThoughtTuningAsset>(),
                ScriptableObject.CreateInstance<CrazeTuningAsset>(),
                ScriptableObject.CreateInstance<CallTuningAsset>(),
                ScriptableObject.CreateInstance<FestivalTuningAsset>(),
                ScriptableObject.CreateInstance<CheckoutTuningAsset>(),
                ScriptableObject.CreateInstance<DecorateTuningAsset>(),
                ScriptableObject.CreateInstance<PanelTuningAsset>(),
                ScriptableObject.CreateInstance<HudTuningAsset>(),
                ScriptableObject.CreateInstance<GuideTuningAsset>(),
                ScriptableObject.CreateInstance<AudioTuningAsset>(),
            };
            _created.AddRange(tuningAssets);
            SerializedProperty tuningSlots = serialized.FindProperty("_tuningAssets");
            tuningSlots.arraySize = tuningAssets.Length;
            for (int i = 0; i < tuningAssets.Length; i++)
            {
                tuningSlots.GetArrayElementAtIndex(i).objectReferenceValue = tuningAssets[i];
            }

            AddRequiredViews(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            rootObject.SetActive(true);
            return root.Source;
        }

        // Views of its own: those of the shop already belong to the other root.
        private static void AddRequiredViews(SerializedObject root)
        {
            var ui = new GameObject("Probe UI", typeof(Canvas), typeof(CanvasScaler));
            ui.SetActive(false);
            var metrics = ui.AddComponent<ScreenMetrics>();
            SetReference(metrics, "_safeArea", AddChild<RectTransform>(ui));
            var touchView = ui.AddComponent<TouchView>();
            SetReference(touchView, "_surface", AddChild<TouchSurface>(ui));
            SetReference(touchView, "_base", AddChild<Image>(ui));
            SetReference(touchView, "_knob", AddChild<Image>(ui));
            ui.SetActive(true);

            var shopkeeperView = new GameObject("Probe Shopkeeper").AddComponent<ShopkeeperView>();
            SetReference(shopkeeperView, "_body", shopkeeperView.transform);
            SetReference(shopkeeperView, "_noShelf", new GameObject("No Shelf").AddComponent<SpriteRenderer>());
            root.FindProperty("_screenMetrics").objectReferenceValue = metrics;
            root.FindProperty("_touchView").objectReferenceValue = touchView;
            root.FindProperty("_shopkeeperView").objectReferenceValue = shopkeeperView;
            root.FindProperty("_courierView").objectReferenceValue = CreateCouriers();
            root.FindProperty("_boxesView").objectReferenceValue = CreateBoxes();
            root.FindProperty("_customersView").objectReferenceValue = CreateCustomers();
            root.FindProperty("_checkoutView").objectReferenceValue = CreateCheckout();
            root.FindProperty("_decorView").objectReferenceValue = CopyFromShop<DecorView>(null);
            root.FindProperty("_decorGridView").objectReferenceValue = CopyFromShop<DecorGridView>(null);
            root.FindProperty("_hudView").objectReferenceValue = CopyFromShop<HudView>(ui.transform);
            root.FindProperty("_panelView").objectReferenceValue = CopyFromShop<PanelView>(ui.transform);
            root.FindProperty("_decorUiView").objectReferenceValue = CopyFromShop<DecorUiView>(ui.transform);
            root.FindProperty("_guideArrowView").objectReferenceValue = CopyFromShop<GuideArrowView>(ui.transform);
            root.FindProperty("_audio").objectReferenceValue = CopyFromShop<GameAudio>(ui.transform);
            root.FindProperty("_speechView").objectReferenceValue = CopyFromShop<SpeechBubbleView>(ui.transform);
            root.FindProperty("_thoughtView").objectReferenceValue = CopyFromShop<ThoughtView>(ui.transform);
            root.FindProperty("_photoCameraView").objectReferenceValue = CopyFromShop<PhotoCameraView>(null);
            root.FindProperty("_photoScreenView").objectReferenceValue = CopyFromShop<PhotoScreenView>(ui.transform);
            root.FindProperty("_fallenGoodsView").objectReferenceValue = CopyFromShop<FallenGoodsView>(null);
            root.FindProperty("_shopLighting").objectReferenceValue = CopyFromShop<ShopLighting>(null);
            root.FindProperty("_laundryView").objectReferenceValue = CopyFromShop<LaundryView>(null);
            root.FindProperty("_alleyView").objectReferenceValue = CopyFromShop<AlleyView>(null);
            root.FindProperty("_houseView").objectReferenceValue = CopyFromShop<HouseView>(null);
            root.FindProperty("_shopSizeView").objectReferenceValue = CopyFromShop<ShopSizeView>(null);
            root.FindProperty("_coverView").objectReferenceValue = CopyFromShop<CoverView>(ui.transform);
            root.FindProperty("_settingsView").objectReferenceValue = CopyFromShop<SettingsView>(ui.transform);
            root.FindProperty("_giftView").objectReferenceValue = CopyFromShop<GiftView>(ui.transform);
            root.FindProperty("_errandView").objectReferenceValue = CopyFromShop<ErrandView>(ui.transform);
            root.FindProperty("_levelView").objectReferenceValue = CopyFromShop<LevelView>(ui.transform);
            root.FindProperty("_bookView").objectReferenceValue = CopyFromShop<BookView>(ui.transform);
            root.FindProperty("_ledgerView").objectReferenceValue = CopyFromShop<LedgerView>(ui.transform);
            root.FindProperty("_helperView").objectReferenceValue = CopyFromShop<HelperView>(null);
            root.FindProperty("_stockerView").objectReferenceValue = CopyFromShop<StockerView>(null);
            root.FindProperty("_litterView").objectReferenceValue = CopyFromShop<LitterView>(null);
            root.FindProperty("_cleanerView").objectReferenceValue = CopyFromShop<CleanerView>(null);
            root.FindProperty("_thiefView").objectReferenceValue = CopyFromShop<ThiefView>(null);
            root.FindProperty("_callView").objectReferenceValue = CopyFromShop<CallView>(null);
            root.FindProperty("_festivalView").objectReferenceValue = CopyFromShop<FestivalView>(null);
            root.FindProperty("_starsView").objectReferenceValue = CopyFromShop<StarsView>(ui.transform);
            root.FindProperty("_shopLookView").objectReferenceValue = CopyFromShop<ShopLookView>(null);
            root.FindProperty("_lookScreenView").objectReferenceValue = CopyFromShop<LookScreenView>(ui.transform);
            root.FindProperty("_regularsAsset").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<RegularsAsset>("Assets/TapHoa/Data/Regulars.asset");
            root.FindProperty("_funnyGuestsAsset").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<FunnyGuestsAsset>("Assets/TapHoa/Data/FunnyGuests.asset");
            root.FindProperty("_flyView").objectReferenceValue = CopyFromShop<FlyView>(ui.transform);
        }

        // These have too many parts to make by hand. Each holds all of its own.
        private static T CopyFromShop<T>(Transform parent) where T : GameView =>
            Object.Instantiate(Object.FindAnyObjectByType<T>(FindObjectsInactive.Include), parent);

        private static CourierView CreateCouriers()
        {
            var view = new GameObject("Probe Couriers").AddComponent<CourierView>();
            Transform template = AddPart("Template", view.transform);
            SetReference(view, "_template", template);
            SetReference(view, "_seat", AddPart("Seat", template));
            SetReference(view, "_alleyEnd", AddPart("Alley End", view.transform));
            SetReference(view, "_stop", AddPart("Stop", view.transform));
            return view;
        }

        private static BoxesView CreateBoxes()
        {
            var view = new GameObject("Probe Boxes").AddComponent<BoxesView>();
            var box = AddPart("Template", view.transform).gameObject.AddComponent<BoxModel>();
            Transform lid = AddPart("Lid", box.transform);
            SetReference(box, "_sides", AddPart("Sides", box.transform));
            SetReference(box, "_lid", lid);
            SetReference(box, "_closed", AddPart("Closed", lid).gameObject);
            SetReference(box, "_open", AddPart("Open", lid).gameObject);
            SetReference(view, "_template", box);
            return view;
        }

        private static CustomersView CreateCustomers()
        {
            var view = new GameObject("Probe Customers").AddComponent<CustomersView>();
            var model = AddPart("Template", view.transform).gameObject.AddComponent<CustomerModel>();
            Transform body = AddPart("Body", model.transform);
            SetReference(model, "_body", body);
            SetReference(model, "_head", AddPart("Head", body));
            SetReference(model, "_leftArm", AddPart("Left Arm", body));
            SetReference(model, "_rightArm", AddPart("Right Arm", body));
            SetReference(model, "_hands", AddPart("Hands", body));
            SetReference(model, "_bag", AddPart("Bag", body).gameObject);
            SetReference(
                model, "_heart", AddPart("Heart", model.transform).gameObject.AddComponent<SpriteRenderer>());
            SetReference(view, "_template", model);
            return view;
        }

        private static CheckoutView CreateCheckout()
        {
            var view = new GameObject("Probe Checkout").AddComponent<CheckoutView>();
            SetReference(view, "_scanner", AddPart("Scanner", view.transform));
            SetReference(view, "_drawer", AddPart("Drawer", view.transform));
            return view;
        }

        private static Transform AddPart(string name, Transform parent)
        {
            Transform part = new GameObject(name).transform;
            part.SetParent(parent, false);
            return part;
        }

        private static T AddChild<T>(GameObject parent) where T : Component
        {
            var child = new GameObject(typeof(T).Name, typeof(RectTransform));
            child.transform.SetParent(parent.transform, false);
            return child.TryGetComponent(out T existing) ? existing : child.AddComponent<T>();
        }

        private static void SetReference(Component target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameRoot[] FindRoots() =>
            SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(o => o.GetComponents<GameRoot>())
                .ToArray();

        // EntryGuard runs a command only when IsReady is true and IsFaulted is false.
        private static bool TakesCommands(GameRoot root)
        {
            bool ran = false;
            root.Run(() => ran = true);
            return ran;
        }

        private sealed class ProbeSource
        {
            public event Action Changed;

            public int ListenerCount => Changed?.GetInvocationList().Length ?? 0;
        }

        private sealed class ProbeRoot : GameRoot
        {
            public ProbeView[] ProbeViews { get; set; }

            public ProbeSource Source { get; private set; }

            protected override void Assemble()
            {
                base.Assemble();
                Source = new ProbeSource();
                foreach (ProbeView view in ProbeViews)
                {
                    view.Bind(Source);
                }
            }
        }

        private sealed class ProbeView : GameView
        {
            private ProbeSource _source;

            public void Bind(ProbeSource source)
            {
                _source = source;
                _source.Changed += OnChanged;
            }

            public override void Unbind()
            {
                if (_source != null)
                {
                    _source.Changed -= OnChanged;
                }
            }

            private void OnChanged()
            {
            }
        }
    }
}
