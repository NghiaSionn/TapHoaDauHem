using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using NVector2 = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Rings
{
    /// <summary>Interaction-ring story 003: the spots in the real shop.</summary>
    public class GameRootRingsTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const string Counter = "spot_counter";

        private int _originalFrameRate;

        [SetUp]
        public void SetUp() => _originalFrameRate = Application.targetFrameRate;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
            Application.targetFrameRate = _originalFrameRate;
        }

        // AC-1

        [UnityTest] // AC-RNG-13
        public IEnumerator Shop_JustLoaded_CounterWorksWithoutAStep()
        {
            yield return LoadShop();

            CollectionAssert.AreEqual(new[] { Counter }, Rings().InsideSpots);
            Assert.IsTrue(Rings().IsActivated(Counter));
            Assert.Greater(Size(Counter), 1.2f);
            Assert.AreEqual(1.1f, Size("spot_computer"), 0.001f);
            Assert.AreEqual(1.9f, Size("spot_delivery"), 0.001f);
        }

        [UnityTest]
        public IEnumerator Shop_Spots_AreTheMarkersOfTheScene()
        {
            yield return LoadShop();
            SpotMarker[] markers = Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Include);

            Assert.AreEqual(13, markers.Length);
            bool IsOfThePlayer(string spotId) => spotId.StartsWith("spot_shelf_extra_", System.StringComparison.Ordinal);
            CollectionAssert.AreEquivalent(
                markers.Where(marker => !IsOfThePlayer(marker.Id)).Select(marker => (marker.Id, marker.Kind, marker.Center)),
                Rings().Spots.Where(spot => !IsOfThePlayer(spot.Id)).Select(spot => (spot.Id, spot.Kind, spot.Center)));

            // Nobody reaches a shelf that the player has not bought.
            Assert.AreEqual(3, Rings().Spots.Count(spot => IsOfThePlayer(spot.Id) && spot.Center.X > 1e6f));

            // Nobody in the small shop gets into the spots of the big one.
            float wall = Root().MapAssets[0].ToSource().Origin.X;
            foreach (SpotMarker marker in markers.Where(marker => marker.IsInBigShopOnly))
            {
                Assert.Less(marker.Center.X + Rings().Radius(marker.Id), wall, marker.Id);
            }
        }

        // AC-2

        [UnityTest]
        public IEnumerator Shop_Decorating_HidesTheRingsAndLeavesTheCounter()
        {
            yield return LoadShop();
            var events = new List<string>();
            Rings().Entered += spot => events.Add($"in {spot.SpotId} {spot.CausedByLock}");
            Rings().Exited += spot => events.Add($"out {spot.SpotId} {spot.CausedByLock}");
            var clock = Read<GameClock>("_clock");

            clock.AddPause(PauseReason.Decor);
            yield return null;
            yield return null;
            Assert.IsTrue(Views().All(view => !Ring(view).gameObject.activeInHierarchy));

            clock.RemovePause(PauseReason.Decor);
            yield return null;
            yield return null;
            Assert.IsTrue(Views().All(view => Ring(view).gameObject.activeInHierarchy));
            CollectionAssert.AreEqual(new[] { $"out {Counter} True", $"in {Counter} True" }, events);
        }

        // The rings look at the place after this frame's step, not at the one before.
        [UnityTest]
        public IEnumerator Shop_StepOverTheEdge_ExitsInTheSameFrame()
        {
            yield return LoadShop();

            // The frame after loading is long, and the shopkeeper would stop within it.
            yield return null;
            yield return null;
            var keeper = Read<Shopkeeper>("_shopkeeper");
            Put(Marker(Counter).Center + new NVector2(0.699f, 0f));
            typeof(Shopkeeper).GetField("_velocity", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(keeper, new NVector2(3.6f, 0f));

            Entry(Root(), "Update")();

            Assert.Greater(NVector2.Distance(keeper.Position, Marker(Counter).Center), 0.7001f, "No step was made");
            Assert.IsEmpty(Rings().InsideSpots);
        }

        [UnityTest]
        public IEnumerator Shop_ShopkeeperPutInTheDelivery_LeavesOneAndEntersTheOther()
        {
            yield return LoadShop();
            Put(Marker("spot_delivery").Center);

            Entry(Root(), "Update")();

            CollectionAssert.AreEqual(new[] { "spot_delivery" }, Rings().InsideSpots);
        }

        [UnityTest]
        public IEnumerator Frame_GoingInAndOut_AllocatesNothing()
        {
            yield return LoadShop();
            GameRoot root = Root();
            Action update = Entry(root, "Update"), late = Entry(root, "LateUpdate");
            NVector2 counter = Marker(Counter).Center, delivery = Marker("spot_delivery").Center;
            Rings().SetProgress(Counter, 0.5f);
            KeepFavoursAway(root);
            var keeper = Read<Shopkeeper>("_shopkeeper");
            var place = (Action<NVector2>)Delegate.CreateDelegate(
                typeof(Action<NVector2>), keeper, typeof(Shopkeeper).GetProperty("Position").GetSetMethod(true));
            void Walk()
            {
                for (int i = 0; i < 60; i++)
                {
                    place(i % 20 < 10 ? counter : delivery);
                    update();
                    late();
                }
            }

            // The first call of a new listener allocates once, so the warm-up needs the listener too.
            int entered = 0;
            Rings().Entered += _ => entered++;
            Walk();
            entered = 0;

            Assert.That(Walk, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(6, entered);
        }

        [UnityTest]
        public IEnumerator Destroy_TheRoot_LetsGoOfTheRings()
        {
            yield return LoadShop();
            RingView[] views = Views();

            Object.DestroyImmediate(Root().gameObject);

            FieldInfo rings = typeof(RingView).GetField("_rings", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsTrue(views.All(view => rings.GetValue(view) == null));
        }

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            KeepCustomersAway(Root());
        }

        private static void Put(NVector2 place) =>
            typeof(Shopkeeper).GetProperty("Position").SetValue(Read<Shopkeeper>("_shopkeeper"), place);

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static InteractionRings Rings() => Read<InteractionRings>("_rings");

        private static RingView[] Views() => Read<RingView[]>("_ringViews");

        private static SpotMarker Marker(string id) => Views().Single(view => view.Marker.Id == id).Marker;

        private static Transform Ring(RingView view) => view.transform.Find("Ring");

        private static float Size(string id) => Marker(id).transform.Find("Ring").localScale.x;

        private static T Read<T>(string field) => (T)typeof(GameRoot)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static Action Entry(GameRoot root, string method) => (Action)Delegate.CreateDelegate(
            typeof(Action), root, typeof(GameRoot).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));
    }
}
