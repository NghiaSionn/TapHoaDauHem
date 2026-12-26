using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using TapHoa.Tests.PlayMode.Control;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>Regular customers story 003: the clothes and the speech bubble in the real shop.</summary>
    /// <remarks>The frames of these tests have a length of their own, so a second of the shop takes no second.</remarks>
    public class GameRootRegularsTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const float Frame = 0.05f;
        private const float WidestBubble = 184f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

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
        public IEnumerator ThirdCustomer_NewShop_LooksLikeCoBaAndSpeaksOverTheHead()
        {
            yield return LoadShop();
            CustomerInfo aunt = WaitForGuest();

            Assert.AreEqual("reg_co_ba", aunt.GuestId);
            RunUntil(() => Bubble().IsShown);
            Run(0.5f);
            Assert.AreEqual(1, Models("char_regular_co_ba"));
            // She may blink just now.
            Assert.AreEqual(1, Models("char_regular_co_ba_head") + Models("char_regular_co_ba_head_blink")
                + Models("char_regular_co_ba_head_happy"));
            Assert.AreEqual(0, Models("char_regular_be_ti_windmill"));
            StringAssert.StartsWith("Cô Ba", Words().text);
            Assert.IsTrue(Body().gameObject.activeInHierarchy);
            Assert.Greater(Body().position.y, HeadPixels(aunt).Y);
            AssertWholeOnTheScreen();

            // The next guest may start to speak in the very step in which the aunt is done.
            do
            {
                RunUntil(() => !Bubble().IsShown);
                _step();
            }
            while (Bubble().IsShown);

            Assert.IsFalse(Body().gameObject.activeInHierarchy);
        }

        // AC-REG-17
        [UnityTest]
        public IEnumerator Drag_OnTheBubble_WalksAsIfItWereNotThere()
        {
            using (var input = new FakeInput())
            {
                yield return LoadShop();
                WaitForGuest();
                RunUntil(() => Bubble().IsShown);
                Run(0.3f);
                Vector2 middle = Body().TransformPoint(Body().rect.center);
                NVector2 start = Read<Shopkeeper>("_shopkeeper").Position;

                input.Touch(1, UnityEngine.InputSystem.TouchPhase.Began, middle);
                yield return null;
                yield return null;
                input.Touch(1, UnityEngine.InputSystem.TouchPhase.Moved, middle + Vector2.up * -200f);
                yield return null;
                yield return null;
                Run(0.3f);

                Assert.IsTrue(Bubble().IsShown);
                Assert.IsTrue(Read<Shopkeeper>("_shopkeeper").IsMoving);
                Assert.AreNotEqual(start, Read<Shopkeeper>("_shopkeeper").Position);
            }
        }

        // AC-REG-18. The sizes are in dp, so they are the same on every screen.
        [UnityTest]
        public IEnumerator EveryLine_InTheBubble_HasAtMostTwoRowsAndIsWhole()
        {
            yield return LoadShop();
            var write = (Action<string>)Delegate.CreateDelegate(
                typeof(Action<string>), View(), typeof(SpeechBubbleView).GetMethod("Write", Hidden));
            string[] lines = Read<RegularsAsset>("_regularsAsset").ReadTopics().SelectMany(topic => topic.Lines).ToArray();
            Body().gameObject.SetActive(true);

            foreach (string line in lines)
            {
                write(line);
                Words().ForceMeshUpdate();
                Assert.LessOrEqual(Words().textInfo.lineCount, 2, line);
                Assert.AreEqual(line.Length, Words().textInfo.characterCount, line);
                Assert.LessOrEqual(Body().sizeDelta.x, WidestBubble, line);
                Assert.LessOrEqual(Words().textBounds.size.y, Body().sizeDelta.y, line);
                Assert.LessOrEqual(Words().textBounds.size.x, Body().sizeDelta.x, line);
            }

            Assert.AreEqual(254, lines.Length);
        }

        private CustomerInfo WaitForGuest()
        {
            RunUntil(() => Customers().All.Any(customer => customer.GuestId != null));
            return Customers().All.First(customer => customer.GuestId != null);
        }

        private void Run(float seconds)
        {
            for (float time = 0f; time < seconds; time += Frame) _step();
        }

        private void RunUntil(Func<bool> isDone)
        {
            for (int i = 0; i < 6000; i++)
            {
                if (isDone()) return;
                _step();
            }

            Assert.Fail("It never happened");
        }

        private static void AssertWholeOnTheScreen()
        {
            var corners = new Vector3[4];
            Body().GetWorldCorners(corners);
            Assert.GreaterOrEqual(corners[0].x, 0f);
            Assert.GreaterOrEqual(corners[0].y, 0f);
            Assert.LessOrEqual(corners[2].x, Screen.width);
            Assert.LessOrEqual(corners[2].y, Screen.height);
        }

        private static NVector2 HeadPixels(CustomerInfo guest) =>
            Read<CameraView>("_cameraView").FloorToScreen(guest.Position, 1f);

        private static int Models(string mesh) => Read<CustomersView>("_customersView")
            .GetComponentsInChildren<MeshFilter>(false).Count(part => part.sharedMesh != null && part.sharedMesh.name == mesh);

        private static ISpeechBubble Bubble() => Read<SpeechBubble>("_speech");

        private static ICustomersRead Customers() => Read<Customers>("_customers");

        private static SpeechBubbleView View() => Read<SpeechBubbleView>("_speechView");

        private static RectTransform Body() => Part<RectTransform>("_body");

        private static TMP_Text Words() => Part<TMP_Text>("_words");

        private static T Part<T>(string field) => (T)typeof(SpeechBubbleView).GetField(field, Hidden).GetValue(View());

        private IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            GameRoot root = Root();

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

        private static T Read<T>(string field) => (T)typeof(GameRoot).GetField(field, Hidden).GetValue(Root());

        private static Action Method(GameRoot root, string name) =>
            (Action)Delegate.CreateDelegate(typeof(Action), root, typeof(GameRoot).GetMethod(name, Hidden));
    }
}
