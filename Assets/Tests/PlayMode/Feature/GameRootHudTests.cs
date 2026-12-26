using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
using TapHoa.Tests.PlayMode.Control;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;
using NVector2 = System.Numerics.Vector2;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>The HUD in the real shop: money that flies, the notices and the decorate button.</summary>
    /// <remarks>The frames of most tests have a length of their own, so a second of the shop takes no second.</remarks>
    public class GameRootHudTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const float Frame = 0.05f;
        private const string BrokenText = "Sổ sách tiệm cũ bị ướt mất rồi, mở tiệm mới nha!";
        private const string NewerText = "Sổ cũ của bản game mới hơn, đọc hổng được. Mở tiệm mới nha!";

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
        public IEnumerator Payment_FliesFromTheCustomerToThePill()
        {
            yield return LoadShop();
            Run(0.5f);
            Assert.AreEqual("60k", Shown());
            Assert.IsEmpty(Pluses());

            // The rules have paid already, and only the picture waits.
            NVector2 place = LayoutOf().Anchors.CounterSpot;
            Pay(15, place);
            _step();
            TMP_Text plus = Pluses().Single();
            Assert.AreEqual("+15k", plus.text);
            Assert.AreEqual("60k", Shown());
            NVector2 head = Read<CameraView>("_cameraView").FloorToScreen(place, 1.75f);
            Assert.Less(Vector2.Distance(new Vector2(head.X, head.Y), plus.transform.position), 0.5f);

            Run(0.25f);
            Assert.Less(Vector2.Distance(new Vector2(head.X, head.Y), plus.transform.position), 0.5f, "It stands");
            Run(0.3f);
            Assert.Greater(plus.transform.position.y, head.Y + 10f, "On its way");
            Assert.AreEqual("60k", Shown());

            Vector3 coin = View<RectTransform>("_coin").position;
            Vector3 last = default;
            for (int i = 0; i < 12 && Pluses().Length > 0; i++)
            {
                last = plus.transform.position;
                _step();
            }

            Assert.IsEmpty(Pluses());
            Assert.Less(Vector2.Distance(coin, last), 0.3f * Vector2.Distance(coin, new Vector2(head.X, head.Y)));
            _step();
            Assert.Greater(View<RectTransform>("_pill").localScale.x, 1.03f, "It hops");
            Run(0.5f);
            Assert.AreEqual("75k", Shown());
            Assert.AreEqual(1f, View<RectTransform>("_pill").localScale.x, 0.001f);
        }

        [UnityTest]
        public IEnumerator Payment_OutsideTheScreen_StartsAtItsEdge()
        {
            yield return LoadShop();
            Pay(15, new NVector2(200f, -3f));
            _step();
            _step();
            ScreenRect safe = Read<ScreenMetrics>("_screenMetrics").SafeAreaPixels;
            Vector3 place = Pluses().Single().transform.position;
            Assert.Less(place.x, safe.Max.X);
            Assert.Greater(place.x, safe.Max.X - (safe.Max.X - safe.Min.X) / 4f);
        }

        [UnityTest]
        public IEnumerator Payments_SevenAtOnce_EachHasItsOwnText()
        {
            yield return LoadShop();
            for (int i = 1; i <= 7; i++) Pay(i, LayoutOf().Anchors.CounterSpot);

            var seen = new HashSet<string>();
            for (int i = 0; i < 60; i++)
            {
                _step();
                TMP_Text[] texts = Pluses();
                Assert.AreEqual(texts.Length, texts.Select(text => text.text).Distinct().Count());
                seen.UnionWith(texts.Select(text => text.text));
            }

            CollectionAssert.AreEquivalent(Enumerable.Range(1, 7).Select(i => $"+{i}k"), seen);
            Assert.AreEqual("88k", Shown());
            Assert.IsEmpty(Pluses());
        }

        // ADR-0001. Only in the editor, a new text allocates, so the frames that write one are left out.
        [UnityTest]
        public IEnumerator Payment_OnItsWay_AllocatesNothing()
        {
            yield return LoadShop();
            Run(0.5f);
            TestDelegate frame = () => _step();
            for (int round = 0; round < 2; round++)
            {
                Pay(15, LayoutOf().Anchors.CounterSpot);
                _step();
                for (int i = 0; i < 12; i++)
                {
                    if (round == 0) _step();
                    else Assert.That(frame, Is.Not.AllocatingGCMemory(), $"Frame {i}");
                }

                Assert.IsNotEmpty(Pluses(), "Still on its way");
                Run(1f);
            }
        }

        // AC-HUD-07, with a number in the air.
        [UnityTest]
        public IEnumerator Decorating_HidesTheButtonAndKeepsTheMoney()
        {
            yield return LoadShop();
            Run(0.5f);
            Pay(15, LayoutOf().Anchors.CounterSpot);
            _step();
            Assert.IsTrue(Read<DecorateMode>("_decorateMode").TryEnter());
            Run(0.5f);
            Assert.IsNotEmpty(Pluses());
            Assert.IsFalse(Button().gameObject.activeInHierarchy);
            Assert.IsTrue(View<RectTransform>("_pill").gameObject.activeInHierarchy);
            Run(1f);
            Assert.IsEmpty(Pluses());
            Assert.AreEqual("75k", Shown());
        }

        // AC-HUD-13.
        [UnityTest]
        public IEnumerator Button_PanelOpensAndCloses_MovesInAFifthOfASecond()
        {
            yield return LoadShop();
            Run(0.5f);
            Vector3 corner = Button().transform.position;
            ScreenRect safe = Read<ScreenMetrics>("_screenMetrics").SafeAreaPixels;
            float dp = Read<ScreenMetrics>("_screenMetrics").PixelsPerDp;
            float panelLeft = safe.Max.X - (safe.Max.X - safe.Min.X) * 0.6f;

            StandAtTheComputer();
            for (int i = 0; i < 40 && !Read<ComputerPanel>("_panel").IsOpen; i++) _step();
            Run(0.25f);
            Vector3 beside = Button().transform.position;
            Assert.AreEqual(panelLeft - 16f * dp, beside.x + 32f * dp, 0.5f);
            Assert.AreEqual(corner.y, beside.y, 0.5f);

            Read<ComputerPanel>("_panel").Close();
            Run(0.1f);
            Assert.Greater(Button().transform.position.x, beside.x + 1f);
            Assert.Less(Button().transform.position.x, corner.x - 1f, "The panel closes faster than the button moves");
            Run(0.15f);
            Assert.AreEqual(corner.x, Button().transform.position.x, 0.5f);
        }

        // AC-HUD-15. Rule 13 of design/gdd/save-load.md has the words.
        [UnityTest]
        public IEnumerator BrokenSave_ShowsTheHudAndThenTheNotice()
        {
            WriteSave("not a save file");
            LogAssert.ignoreFailingMessages = true;
            yield return LoadShop(false);
            Assert.AreEqual(LoadOutcome.BothFilesBroken, Read<SaveService>("_saveService").Outcome);

            // The first frame of the scene has a length that nobody knows, so the HUD comes out once more.
            Read<HudView>("_hudView").GetType().GetField("_reveal", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(Read<HudView>("_hudView"), 0f);
            _step();
            Assert.Less(View<RectTransform>("_pill").localScale.x, 0.95f);
            Assert.Less(View<RectTransform>("_decorateBody").localScale.x, 0.95f);
            Assert.IsNull(NoticeText());
            Run(0.2f);
            Assert.AreEqual(1f, View<RectTransform>("_pill").localScale.x, 0.001f);
            Assert.IsTrue(Button().gameObject.activeInHierarchy);
            Assert.AreEqual(BrokenText, NoticeText());

            // The shop goes on behind it.
            Assert.IsFalse(Read<GameClock>("_clock").IsPaused);
            Run(5.5f);
            Assert.AreEqual(BrokenText, NoticeText());
            Run(0.6f);
            Assert.IsNull(NoticeText());
        }

        [UnityTest]
        public IEnumerator SaveOfANewerGame_ShowsItsOwnNotice()
        {
            WriteSave("{\"format_version\":99,\"sections\":[]}");
            LogAssert.ignoreFailingMessages = true;
            yield return LoadShop(false);
            Assert.AreEqual(LoadOutcome.NewerVersion, Read<SaveService>("_saveService").Outcome);
            Run(0.5f);
            Assert.AreEqual(NewerText, NoticeText());
        }

        [UnityTest]
        public IEnumerator NewShop_ShowsNoNotice()
        {
            yield return LoadShop();
            Run(1f);
            Assert.IsNull(NoticeText());
            Assert.IsNotNull(Field<Object>(Object.FindAnyObjectByType<FaultView>(), "_texts"), "The fault line has words");
            Assert.IsNotNull(Field<Object>(Object.FindAnyObjectByType<FaultView>(), "_font"), "The fault line has the font");
        }

        // AC-HUD-14 and AC-HUD-19: a tap, the joystick next to it, and the panel over it.
        [UnityTest]
        public IEnumerator Notice_ATapTakesItAwayAndThePanelOnlyCoversIt()
        {
            yield return LoadShop();
            Run(0.5f);
            NoticeQueue notices = Read<NoticeQueue>("_notices");
            notices.Show(NoticeId.SaveBroken);
            notices.Show(NoticeId.SaveFromNewerVersion);
            Run(0.5f);
            Assert.AreEqual(BrokenText, NoticeText());

            StandAtTheComputer();
            Run(1f);
            Assert.IsNull(NoticeText());
            Read<ComputerPanel>("_panel").Close();
            Run(0.4f);
            Assert.AreEqual(BrokenText, NoticeText());

            yield return null;
            yield return null;
            RectTransform pill = Pill();
            ScreenRect safe = Read<ScreenMetrics>("_screenMetrics").SafeAreaPixels;
            float dp = Read<ScreenMetrics>("_screenMetrics").PixelsPerDp;
            float half = pill.rect.width * dp / 2f;
            Assert.GreaterOrEqual(pill.position.x - half, safe.Min.X + 224f * dp, "beside the level");
            Assert.LessOrEqual(pill.position.x + half, safe.Max.X - 136f * dp, "beside the small photo");
            Assert.LessOrEqual(pill.rect.width * dp, (safe.Max.X - safe.Min.X) * 0.7f + 1f);
            Assert.GreaterOrEqual(pill.rect.height, 48f);
            Assert.IsTrue(TopAt(pill.position).transform.IsChildOf(pill));
            string surface = Object.FindAnyObjectByType<TouchSurface>().name;
            Assert.AreEqual(surface, TopAt(pill.position + Vector3.down * pill.rect.height * dp).name);

            pill.GetComponent<Button>().onClick.Invoke();
            _step();
            Assert.AreEqual(NewerText, NoticeText());
            pill.GetComponent<Button>().onClick.Invoke();
            _step();
            Assert.IsNull(NoticeText());
        }

        // AC-HUD-14: the shop behind the line can still be played.
        [UnityTest]
        public IEnumerator Notice_WhileWalking_TheJoystickStillWorks()
        {
            using var input = new FakeInput();
            yield return LoadShop();
            Root().enabled = true;
            yield return new WaitForSecondsRealtime(0.5f);
            Read<NoticeQueue>("_notices").Show(NoticeId.SaveBroken);
            yield return new WaitForSecondsRealtime(0.3f);
            NVector2 start = Read<Shopkeeper>("_shopkeeper").Position;
            var finger = new Vector2(Screen.width * 0.25f, Screen.height * 0.35f);
            input.Touch(1, TouchPhase.Began, finger);
            yield return null;
            for (int i = 1; i <= 4; i++)
            {
                input.Touch(1, TouchPhase.Moved, finger + new Vector2(0f, Screen.height * 0.05f * i));
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.4f);
            Assert.Greater(NVector2.Distance(start, Read<Shopkeeper>("_shopkeeper").Position), 0.2f);
            Assert.IsFalse(Read<GameClock>("_clock").IsPaused);
            Assert.AreEqual(BrokenText, NoticeText());
            input.Touch(1, TouchPhase.Ended, finger);
            yield return null;
            yield return null;

            Vector2 pill = Pill().position;
            input.Touch(2, TouchPhase.Began, pill);
            yield return null;
            yield return null;
            input.Touch(2, TouchPhase.Ended, pill);
            yield return null;
            yield return null;
            Assert.IsNull(NoticeText());
        }

        [UnityTest]
        public IEnumerator Notice_SentWhileThePanelIsOpen_WaitsForItsWholeTime()
        {
            yield return LoadShop();
            Run(0.5f);
            StandAtTheComputer();
            Run(1f);
            Read<NoticeQueue>("_notices").Show(NoticeId.SaveBroken);
            Run(10f);
            Assert.IsNull(NoticeText());
            Read<ComputerPanel>("_panel").Close();
            Run(0.4f);
            Assert.AreEqual(BrokenText, NoticeText());
            Run(5.4f);
            Assert.AreEqual(BrokenText, NoticeText());
            Run(0.6f);
            Assert.IsNull(NoticeText());
        }

        [UnityTest]
        public IEnumerator Notice_WhileDecorating_IsShown()
        {
            yield return LoadShop();
            Run(0.5f);
            Assert.IsTrue(Read<DecorateMode>("_decorateMode").TryEnter());
            Run(0.5f);
            Read<NoticeQueue>("_notices").Show(NoticeId.SaveBroken);
            _step();
            Assert.AreEqual(BrokenText, NoticeText());
        }

        [UnityTest]
        public IEnumerator MoneySpent_ShrinksThePillAndLetsTouchesThrough()
        {
            yield return LoadShop();
            Run(0.5f);
            Assert.IsTrue(Money().TrySpend(20, MoneyReason.Restock));
            _step();
            Assert.AreEqual("40k", Shown());
            _step();
            Assert.Less(View<RectTransform>("_pill").localScale.x, 0.999f);
            Run(0.4f);
            Assert.AreEqual(1f, View<RectTransform>("_pill").localScale.x, 0.001f);

            // The joystick may start on the pill.
            yield return null;
            yield return null;
            var pill = View<RectTransform>("_pill");
            string surface = Object.FindAnyObjectByType<TouchSurface>().name;
            Assert.AreEqual(surface, TopAt(pill.TransformPoint(pill.rect.center)).name);
        }

        // AC-HUD-08 and AC-HUD-17, with real touches and real frames.
        [UnityTest]
        public IEnumerator DecorateButton_OnlyATapThatStaysOnIt_Counts()
        {
            using var input = new FakeInput();
            yield return LoadShop();
            Root().enabled = true;
            yield return new WaitForSecondsRealtime(0.5f);
            Vector2 button = Button().transform.position;
            Vector2 middle = new Vector2(Screen.width, Screen.height) / 2f;
            var body = View<RectTransform>("_decorateBody");

            yield return Slide(input, 1, middle, button);
            Assert.IsFalse(Read<DecorateMode>("_decorateMode").IsActive, "The joystick went over it");
            yield return Slide(input, 2, button, middle);
            Assert.IsFalse(Read<DecorateMode>("_decorateMode").IsActive, "The finger went away");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(1f, body.localScale.x, 0.001f);
            Assert.AreEqual(1f, Button().transform.localScale.x, 0.001f, "Its full size again");

            input.Touch(4, TouchPhase.Began, button);
            yield return null;
            input.Touch(4, TouchPhase.Moved, button + new Vector2(-300f, 200f));
            yield return null;
            yield return null;
            Assert.AreEqual(1f, Button().transform.localScale.x, 0.001f, "The finger left, but it is still down");
            input.Touch(4, TouchPhase.Ended, button + new Vector2(-300f, 200f));
            yield return null;

            input.Touch(3, TouchPhase.Began, button);
            yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(0.9f, Button().transform.localScale.x, 0.001f, "Pressed");
            Assert.IsFalse(Read<DecorateMode>("_decorateMode").IsActive, "Not before the finger is up");
            input.Touch(3, TouchPhase.Ended, button);
            yield return null;
            yield return null;
            Assert.IsTrue(Read<DecorateMode>("_decorateMode").IsActive);
        }

        private static IEnumerator Slide(FakeInput input, int finger, Vector2 from, Vector2 to)
        {
            input.Touch(finger, TouchPhase.Began, from);
            yield return null;
            yield return null;
            for (int i = 1; i <= 4; i++)
            {
                input.Touch(finger, TouchPhase.Moved, Vector2.Lerp(from, to, i / 4f));
                yield return null;
            }

            input.Touch(finger, TouchPhase.Ended, to);
            yield return null;
            yield return null;
        }

        private void WriteSave(string text)
        {
            Directory.CreateDirectory(SaveFolder);
            File.WriteAllText(Path.Combine(SaveFolder, "shop.json"), text);
            File.WriteAllText(Path.Combine(SaveFolder, "shop.bak.json"), text);
        }

        // As the checkout does it: the money first, then the news.
        private static void Pay(int amount, NVector2 place)
        {
            int added = Money().Add(amount, MoneyReason.Sale);
            var checkout = Read<Checkout>("_checkout");
            var paid = (PaidInfo)Activator.CreateInstance(
                typeof(PaidInfo), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { amount, added, 1, place, 1, 0, false }, null);
            ((Action<PaidInfo>)typeof(Checkout).GetField("Paid", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(checkout)).Invoke(paid);
        }

        private void StandAtTheComputer()
        {
            NVector2 place = Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Include)
                .Single(marker => marker.name.Contains("omputer")).Center;
            typeof(Shopkeeper).GetProperty("Position").SetValue(Read<Shopkeeper>("_shopkeeper"), place);
            _step();
        }

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Frame); i > 0; i--) _step();
        }

        private static string Shown() => View<TMP_Text>("_money").text;

        private static TMP_Text[] Pluses() => View<TMP_Text[]>("_plusTexts")
            .Where(text => text.gameObject.activeInHierarchy).ToArray();

        private static Button Button() => View<Button>("_decorate");

        private static RectTransform Pill() =>
            (RectTransform)Field<Button>(View<NoticeView>("_notice"), "_pill").transform;

        private static string NoticeText() => Pill().gameObject.activeInHierarchy
            ? Field<TMP_Text>(View<NoticeView>("_notice"), "_words").text
            : null;

        private static GameObject TopAt(Vector2 pixels)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pixels }, hits);
            Assert.IsNotEmpty(hits);
            return hits[0].gameObject;
        }

        private static ShopLayout LayoutOf() => Read<ShopLayout>("_layout");

        private static IWallet Money() => (IWallet)typeof(GameRoot)
            .GetProperty("Wallet", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private IEnumerator LoadShop(bool waits = true)
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            if (waits) yield return null;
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

        private static T View<T>(string field) => Field<T>(Read<HudView>("_hudView"), field);

        private static T Field<T>(object owner, string field) => (T)owner.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        private static T Read<T>(string field) => Field<T>(Root(), field, typeof(GameRoot));

        private static T Field<T>(object owner, string field, Type type) => (T)type
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        private static Action Method(GameRoot root, string name) => (Action)Delegate.CreateDelegate(
            typeof(Action), root,
            typeof(GameRoot).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic));
    }
}
