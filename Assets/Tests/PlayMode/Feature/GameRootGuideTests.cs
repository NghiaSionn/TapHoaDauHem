using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;
using NVector2 = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>The guide arrow in the real shop: over things, at the edge, over the UI and in the panel.</summary>
    /// <remarks>The frames have a length of their own, so a second of the shop takes no second.</remarks>
    public class GameRootGuideTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const float Frame = 0.05f;

        // In dp: half an arrow, one hop, and a rest for rounding.
        private const float Half = 16f;
        private const float Hop = 8f;
        private const float Rest = 0.5f;

        private int _originalFrameRate;
        private Action _step;

        [SetUp]
        public void SetUp() => _originalFrameRate = Application.targetFrameRate;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
            Application.targetFrameRate = _originalFrameRate;
        }

        [UnityTest]
        public IEnumerator NewShop_TheArrowHopsOverTheFirstBox()
        {
            yield return LoadShop();

            // Near the box but not at it, so it is on a screen of any shape.
            typeof(Shopkeeper).GetProperty("Position").SetValue(
                Read<Shopkeeper>("_shopkeeper"),
                Read<IReadOnlyList<NVector2>>("_boxSpots")[0] + new NVector2(-1f, 1f));
            Run(3f);
            Vector2 box = Pixels(Read<IReadOnlyList<NVector2>>("_boxSpots")[0], 0.9f);
            var heights = new List<float>();
            for (int i = 0; i < 16; i++)
            {
                _step();
                Assert.IsTrue(Arrow().gameObject.activeInHierarchy);
                Assert.AreEqual(box.x, Arrow().position.x, 0.5f);
                Assert.AreEqual(0f, Angle(), 0.1f, "It points down");
                heights.Add((Arrow().position.y - box.y) / Dp());
            }

            Assert.AreEqual(Half, heights.Min(), 1f, "The lowest point lies between two frames");
            Assert.AreEqual(Half + Hop, heights.Max(), Rest);
        }

        [UnityTest]
        public IEnumerator StepDone_TheArrowFliesToTheNextThing()
        {
            yield return LoadShop();
            Run(0.5f);
            Vector2 start = Arrow().position;
            Finish(1);
            _step();
            Vector2 last = Arrow().position;
            Assert.Less(Vector2.Distance(start, last), 12f * Dp(), "It leaves from where it was");
            Run(0.6f);
            Vector2 desk = Pixels(FloorSpace.ToFloor(Part("_computer").position), 0.9f);
            Assert.Less(Vector2.Distance(desk, Arrow().position), (Half + Hop + 1f) * Dp());
        }

        // The counter and the shelf, each at its own height.
        [UnityTest]
        public IEnumerator CustomerWaitsOrBoxInTheHands_TheArrowIsOverTheRightPlace()
        {
            yield return LoadShop();
            var view = Read<GuideArrowView>("_guideArrowView");
            var guide = new FixedGuide();
            view.GetType().GetField("_guide", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, guide);
            guide.Point(GuideTargetKind.Counter, null);
            Run(0.5f);
            AssertAbove(GameObject.Find("Shop/Counter/Top").transform.position, 0.9f);
            string shelfId = Read<Shelves>("_shelves").All[0].Id;
            guide.Point(GuideTargetKind.Shelf, shelfId);

            // GDD: it flies there in 0.35 seconds.
            Run(0.4f);
            AssertAbove(Field<IReadOnlyDictionary<string, Transform>>(view, "_shelves")[shelfId].position, 1.9f);

            void AssertAbove(Vector3 place, float height)
            {
                Vector2 top = Pixels(FloorSpace.ToFloor(place), height);
                Assert.AreEqual(top.x, Arrow().position.x, 1f);
                Assert.GreaterOrEqual(Arrow().position.y, top.y + (Half - Rest) * Dp());
                Assert.LessOrEqual(Arrow().position.y, top.y + (Half + Hop + Rest) * Dp());
            }
        }

        // AC-GDE-16 in the shop.
        [UnityTest]
        public IEnumerator TargetOutsideTheScreen_TheArrowWaitsAtTheEdge()
        {
            yield return LoadShop();
            ((IList<NVector2>)Read<IReadOnlyList<NVector2>>("_boxSpots"))[0] = new NVector2(60f, -3f);
            Run(1f);
            ScreenRect safe = Read<ScreenMetrics>("_screenMetrics").SafeAreaPixels;
            Assert.LessOrEqual(Arrow().position.x, safe.Max.X - 23f * Dp());
            Assert.GreaterOrEqual(Arrow().position.x, safe.Max.X - (24f + Hop + 1f) * Dp());
            Assert.AreEqual(90f, Angle(), 20f, "It points to the right");
        }

        // AC-GDE-24 and AC-PNL-16.
        [UnityTest]
        public IEnumerator PanelOpen_OnlyTheArrowInThePanelIsShown()
        {
            yield return LoadShop();
            Finish(1, 2);
            OpenPanel();

            // The window of the editor may be so narrow that the list has to scroll.
            var list = Field<ScrollRect>(Read<PanelView>("_panelView"), "_scroll");
            float hidden = list.content.rect.height - ((RectTransform)list.transform).rect.height;
            var edges = new Vector3[4];
            ((RectTransform)list.transform).GetWorldCorners(edges);
            float top = edges[1].y;
            Cell("good_candy").GetWorldCorners(edges);
            float below = (top - edges[1].y) / Dp();
            list.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(below, 0f, Mathf.Max(hidden, 0f)));
            _step();
            Assert.IsFalse(Arrow().gameObject.activeInHierarchy);
            Assert.IsTrue(PanelArrowPart().gameObject.activeInHierarchy);
            Assert.AreEqual(0f, Turn(PanelArrowPart()), 0.1f);
            RectTransform cell = Cell("good_candy");
            Assert.AreEqual(cell.TransformPoint(cell.rect.center).x, PanelArrowPart().position.x, 1f);
            var corners = new Vector3[4];
            cell.GetWorldCorners(corners);
            Assert.Less(PanelArrowPart().position.y, corners[1].y + Dp());
            Assert.Greater(PanelArrowPart().position.y, corners[0].y);

            // AC-PNL-16: it covers neither the name nor the price, and a tap goes to the cell under it.
            var name = Field<TMPro.TMP_Text>(cell.GetComponent<PanelCellView>(), "_name");
            float bottom = float.PositiveInfinity;
            for (int i = 0; i < 16; i++)
            {
                _step();
                bottom = Mathf.Min(bottom, PanelArrowPart().position.y - Half * Dp());
            }

            name.rectTransform.GetWorldCorners(corners);
            Assert.GreaterOrEqual(bottom, corners[1].y - Dp());
            yield return null;
            yield return null;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(
                new PointerEventData(EventSystem.current) { position = PanelArrowPart().position }, hits);
            Assert.AreEqual(cell, hits[0].gameObject.GetComponentInParent<PanelCellView>()?.transform);

            Read<ComputerPanel>("_panel").SelectTab(PanelTab.Decor);
            _step();
            Assert.AreEqual(180f, Turn(PanelArrowPart()), 0.1f, "It points up at the tab");
            var tab = (RectTransform)Field<Button>(Read<PanelView>("_panelView"), "_goodsTab").transform;
            Assert.AreEqual(tab.TransformPoint(tab.rect.center).x, PanelArrowPart().position.x, 1f);

            Read<ComputerPanel>("_panel").Close();
            Run(0.5f);
            Assert.IsFalse(PanelArrowPart().gameObject.activeInHierarchy);
            Assert.IsTrue(Arrow().gameObject.activeInHierarchy);
        }

        // AC-GDE-08 and AC-GDE-23.
        [UnityTest]
        public IEnumerator PieceInTheTray_TheArrowIsOverTheButtonAndThenOverTheTray()
        {
            yield return LoadShop();
            Finish(1, 2, 3, 4, 5);
            Money().Add(500, MoneyReason.Sale);
            Assert.AreEqual(DecorBuyResult.Ok, Read<DecorShop>("_decorShop").TryBuy("decor_plastic_stool"));
            Run(0.5f);
            Vector3 button = Field<Button>(Read<HudView>("_hudView"), "_decorate").transform.position;
            AssertOver(button, 32f + 2f);

            Assert.IsTrue(Read<DecorateMode>("_decorateMode").TryEnter());
            Run(1f);
            NVector2 cell = Read<DecorScreenLayout>("_decorScreenLayout").SlotCenter(0, 0f);
            AssertOver(new Vector3(cell.X, cell.Y), 36f + 2f);
            Assert.IsTrue(Read<GuideProgress>("_guide").IsDone(6));

            void AssertOver(Vector3 place, float gap)
            {
                Assert.IsTrue(Arrow().gameObject.activeInHierarchy);
                Assert.AreEqual(place.x, Arrow().position.x, 0.5f);
                float over = (Arrow().position.y - place.y) / Dp();
                Assert.GreaterOrEqual(over, gap + Half - Rest);
                Assert.LessOrEqual(over, gap + Half + Hop + Rest);
            }
        }

        [UnityTest]
        public IEnumerator Arrow_Always_LetsTouchesThrough()
        {
            yield return LoadShop();
            Run(0.5f);
            yield return null;
            yield return null;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(
                new PointerEventData(EventSystem.current) { position = Arrow().position }, hits);
            Assert.IsNotEmpty(hits);
            Assert.IsFalse(hits.Any(hit => hit.gameObject.GetComponentInParent<ArrowPart>() != null));
        }

        // The real buttons and rules end the steps, not only the fakes of the unit tests.
        [UnityTest]
        public IEnumerator Steps_DoneInTheShop_AreSavedWithIt()
        {
            yield return LoadShop();
            Money().Add(500, MoneyReason.Sale);
            Assert.AreEqual(OrderResult.Ok, Read<Ordering>("_ordering").TryOrder("good_candy"));
            Assert.AreEqual(DecorBuyResult.Ok, Read<DecorShop>("_decorShop").TryBuy("decor_plastic_stool"));
            Assert.IsTrue(Read<DecorateMode>("_decorateMode").TryEnter());
            Run(0.5f);
            Read<DecorateMode>("_decorateMode").Exit();
            Run(0.6f);
            Read<SaveService>("_saveService").SaveNowBlocking();
            yield return SceneManager.UnloadSceneAsync(ShopScene);

            yield return LoadShop();
            var guide = Read<GuideProgress>("_guide");
            CollectionAssert.AreEqual(new[] { 4, 5, 6 }, Enumerable.Range(1, 7).Where(guide.IsDone));
        }

        // ADR-0001.
        [UnityTest]
        public IEnumerator Frame_WithTheArrow_AllocatesNothing()
        {
            yield return LoadShop();
            Finish(1, 2);
            Run(1f);
            Assert.IsTrue(Arrow().gameObject.activeInHierarchy);
            var view = Read<GuideArrowView>("_guideArrowView");
            var guide = Read<GuideProgress>("_guide");
            TestDelegate frame = () =>
            {
                guide.Tick(Frame);
                view.LateTick();
            };
            Assert.That(frame, Is.Not.AllocatingGCMemory());
            OpenPanel();
            Run(1f);
            TestDelegate whole = () => _step();
            Assert.That(whole, Is.Not.AllocatingGCMemory());
        }

        private void OpenPanel()
        {
            NVector2 place = Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Include)
                .Single(marker => marker.name.Contains("omputer")).Center;
            typeof(Shopkeeper).GetProperty("Position").SetValue(Read<Shopkeeper>("_shopkeeper"), place);
            for (int i = 0; i < 40 && !Read<ComputerPanel>("_panel").IsOpen; i++) _step();
            Run(0.5f);
            Assert.AreEqual(PanelState.Open, Read<ComputerPanel>("_panel").State);
        }

        private static void Finish(params int[] steps)
        {
            string flags = string.Join(",", Enumerable.Range(1, 7).Select(i => steps.Contains(i) ? "true" : "false"));
            Assert.IsTrue(Read<GuideProgress>("_guide").TryRestore($"{{\"v\":1,\"done\":[{flags}]}}", new LoadReport()));
        }

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Frame); i > 0; i--) _step();
        }

        private static float Dp() => Read<ScreenMetrics>("_screenMetrics").PixelsPerDp;

        private static Vector2 Pixels(NVector2 floor, float height)
        {
            NVector2 pixels = Read<CameraView>("_cameraView").FloorToScreen(floor, height);
            return new Vector2(pixels.X, pixels.Y);
        }

        private static Transform Arrow() => Field<ArrowPart>(Read<GuideArrowView>("_guideArrowView"), "_arrow").transform;

        private static Transform PanelArrowPart() => Field<ArrowPart>(Read<PanelView>("_panelView"), "_arrow").transform;

        private static Transform Part(string field) => Field<Transform>(Read<GuideArrowView>("_guideArrowView"), field);

        private static float Angle() => Turn(Arrow());

        // From pointing down: 90 is right, 180 is up.
        private static float Turn(Transform arrow) => arrow.GetChild(0).localEulerAngles.z;

        private static RectTransform Cell(string id) => (RectTransform)Read<PanelView>("_panelView")
            .GetComponentsInChildren<PanelCellView>(true).Single(cell => cell.name == id).transform;

        private static IWallet Money() => (IWallet)typeof(GameRoot)
            .GetProperty("Wallet", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            GameRoot root = Root();

            // The buttons of this view are for testing on a phone and are not in the game that players get.
            Object.FindAnyObjectByType<SaveTestView>()?.gameObject.SetActive(false);
            KeepCustomersAway(root);

            // From now on only the test moves the game.
            root.enabled = false;
            var time = Read<RealTimeCounter>("_realTime");
            Action tick = Method(root, "Tick"), views = Method(root, "UpdateViews");
            _step = () =>
            {
                time.Advance(Frame);
                tick();
                views();
            };
        }

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static T Field<T>(object owner, string field) => (T)owner.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        private static T Read<T>(string field) => (T)typeof(GameRoot)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static Action Method(GameRoot root, string name) => (Action)Delegate.CreateDelegate(
            typeof(Action), root,
            typeof(GameRoot).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic));

        private sealed class FixedGuide : IGuideProgress
        {
            private GuideTarget _target;

            public event Action<int> StepDone { add { } remove { } }

            public bool TryGetTarget(out GuideTarget target)
            {
                target = _target;
                return true;
            }

            public void Point(GuideTargetKind kind, string id) => _target = (GuideTarget)Activator.CreateInstance(
                typeof(GuideTarget), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { kind, id, 0, PanelTab.Goods }, null);
        }
    }
}
