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
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>Funny customers story 003: the big things, the tricks and the bubble in the real shop.</summary>
    /// <remarks>The frames of these tests have a length of their own, so a second of the shop takes no second.</remarks>
    public class GameRootFunnyGuestsTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const float Frame = 0.05f;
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

        private static readonly string[] Everybody =
        {
            "chicken", "stilts", "balloons", "pillow", "wardrobe", "umbrella", "bush", "lion",
        };

        // AC-FUN-04, and the thing is gone with the guest.
        [UnityTest]
        public IEnumerator Chicken_ComesIn_LooksAroundAndTheNextCustomerHasNoHen()
        {
            yield return LoadShop();
            CustomerInfo man = Invite("chicken");

            RunUntil(() => Tricks().CustomerId == man.Id && Tricks().StartedAt > 0);
            Run(0.3f);

            Assert.AreEqual(1, Models("prop_fun_chicken"));
            Assert.Greater(Quaternion.Angle(Quaternion.identity, ModelOf("prop_fun_chicken").Body.localRotation), 20f);
            Assert.AreEqual("Ai thấy con gà tui đâu hông?", Words().text);
            RunUntil(() => Customers().All.All(customer => customer.GuestId == null));
            Run(20f);
            Assert.AreEqual(0, Models("prop_fun_chicken"));
        }

        [UnityTest]
        public IEnumerator EachGuest_InTheDoor_HasTheThingAndNothingHidesIt([ValueSource(nameof(Everybody))] string name)
        {
            yield return LoadShop();
            CustomerInfo guest = Invite(name);
            RunUntil(() => Bubble().IsShown);
            Run(0.5f);

            Assert.AreEqual(1, Models("prop_fun_" + name));
            CustomerModel model = ModelOf("prop_fun_" + name);
            Assert.AreEqual(name == "stilts" ? 0.65f : 0f, model.Rise);
            Rect thing = OnTheScreen(model.Thing.GetComponent<Renderer>().bounds);
            Rect bubble = OnTheScreen(Body());
            Rect head = OnTheScreen(new Bounds(model.Head.position + Vector3.up * 0.2f, Vector3.one * 0.3f));

            // The box around the thing is bigger than the thing.
            Assert.IsFalse(Shrink(thing, 0.85f).Overlaps(bubble), $"The bubble {bubble} hides the thing {thing}");
            Assert.IsFalse(head.Overlaps(bubble), $"The bubble {bubble} hides the head {head}");
            Assert.GreaterOrEqual(bubble.xMin, 0f);
            Assert.GreaterOrEqual(bubble.yMin, 0f);
            Assert.LessOrEqual(bubble.xMax, Screen.width);
            Assert.LessOrEqual(bubble.yMax, Screen.height);
        }

        [UnityTest]
        public IEnumerator EveryLine_InTheBubble_HasAtMostTwoRowsAndIsWhole()
        {
            yield return LoadShop();
            var write = (Action<string>)Delegate.CreateDelegate(
                typeof(Action<string>), View(), typeof(SpeechBubbleView).GetMethod("Write", Hidden));
            string[] lines = Read<FunnyGuestsAsset>("_funnyGuestsAsset").Read().SelectMany(guest => guest.Lines).ToArray();
            Body().gameObject.SetActive(true);

            foreach (string line in lines)
            {
                write(line);
                Words().ForceMeshUpdate();
                Assert.LessOrEqual(Words().textInfo.lineCount, 2, line);
                Assert.AreEqual(line.Length, Words().textInfo.characterCount, line);
                Assert.LessOrEqual(Words().textBounds.size.y, Body().sizeDelta.y, line);
                Assert.LessOrEqual(Words().textBounds.size.x, Body().sizeDelta.x, line);
            }

            Assert.AreEqual(48, lines.Length);
        }

        [UnityTest]
        public IEnumerator Clothes_OfAnyCustomer_AllocateNothing()
        {
            yield return LoadShop();
            CustomerModel model = Read<CustomersView>("_customersView").GetComponentsInChildren<CustomerModel>(true)[0];
            TestDelegate dress = () =>
            {
                model.SetThing("fun_lion");
                model.SetThing((string)null);
                model.SetGuest(model.HasGuest("reg_co_ba") ? "reg_co_ba" : "nobody");
            };
            dress();

            Assert.That(dress, Is.Not.AllocatingGCMemory());
        }

        // The next customer is this one.
        private CustomerInfo Invite(string name)
        {
            string others = string.Join(",", Everybody.Where(other => other != name)
                .Select(other => $"{{\"id\":\"fun_{other}\",\"visits\":2}}"));
            Assert.IsTrue(Read<FunnyGuests>("_funnyGuests").TryRestore(
                $"{{\"v\":1,\"wait\":1,\"people\":[{others}]}}", new LoadReport()));
            RunUntil(() => Customers().All.Any(customer => customer.GuestId != null));
            CustomerInfo guest = Customers().All.First(customer => customer.GuestId != null);
            Assert.AreEqual("fun_" + name, guest.GuestId);
            return guest;
        }

        private static ITrickRead Tricks() => Read<FunnyGuests>("_funnyGuests");

        private static CustomerModel ModelOf(string mesh) => Read<CustomersView>("_customersView")
            .GetComponentsInChildren<MeshFilter>(false).First(part => part.sharedMesh.name == mesh)
            .GetComponentInParent<CustomerModel>();

        private static Rect Shrink(Rect rect, float share) =>
            new Rect(rect.center - rect.size * share / 2f, rect.size * share);

        private static Rect OnTheScreen(Bounds bounds)
        {
            var points = new Vector3[8];
            for (int i = 0; i < points.Length; i++)
            {
                var corner = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
                points[i] = Camera.main.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents, corner));
            }

            return Around(points);
        }

        private static Rect OnTheScreen(RectTransform part)
        {
            var corners = new Vector3[4];
            part.GetWorldCorners(corners);
            return Around(corners);
        }

        private static Rect Around(Vector3[] points) => Rect.MinMaxRect(
            points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));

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
