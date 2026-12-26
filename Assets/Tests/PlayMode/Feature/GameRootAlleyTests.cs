using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>The life of the alley in the real shop. design/quick-specs/alley-life.md.</summary>
    public class GameRootAlleyTests : GameRootTestBase
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        // The biggest one is a rider that is alone on the road.
        private const int TrianglesOfARider = 4000;

        private GameRoot _root;
        private GameClock _clock;
        private AlleyView _view;

        [UnitySetUp]
        public IEnumerator OpenShop()
        {
            yield return SceneManager.LoadSceneAsync("Shop", LoadSceneMode.Additive);
            yield return null;
            _root = GameObject.Find("GameRoot").GetComponent<GameRoot>();
            KeepCustomersAway(_root);
            _clock = Read<GameClock>(_root, "_clock");
            _view = Read<AlleyView>(_root, "_alleyView");
        }

        [UnityTearDown]
        public IEnumerator CloseShop()
        {
            yield return SceneManager.UnloadSceneAsync("Shop");
        }

        // AC-ALY-01, AC-ALY-02
        [UnityTest]
        public IEnumerator Rider_Rides_StandsWithTheClockAndHidesWhileDecorating()
        {
            Transform rider = WaitForRider();
            Assert.AreEqual(1, Riders().Count(r => r.gameObject.activeSelf));
            Vector3 before = rider.position;
            Step(1f);
            Vector3 way = rider.position - before;
            Assert.Greater(Mathf.Abs(way.x), 1.2f);
            Assert.Greater(Vector3.Dot(way.normalized, rider.forward), 0.99f, "It looks where it goes");

            _clock.AddPause(PauseReason.Settings);
            before = rider.position;
            Step(1f);
            yield return null;
            Assert.AreEqual(before, rider.position);
            Assert.IsTrue(rider.gameObject.activeSelf);
            _clock.RemovePause(PauseReason.Settings);

            _clock.AddPause(PauseReason.Decor);
            yield return null;
            Assert.IsFalse(Riders().Any(r => r.gameObject.activeSelf));
            _clock.RemovePause(PauseReason.Decor);
        }

        // AC-ALY-03
        [UnityTest]
        public IEnumerator Phases_TheMotorbikeComesHomeAndTheCatMoves()
        {
            var bike = Read<Transform>(_view, "_homeBike");
            var cat = Read<Transform>(_view, "_cat");
            var spots = Read<Transform[]>(_view, "_catSpots");
            Assert.IsFalse(bike.gameObject.activeSelf);
            Assert.AreEqual(spots[0].position, cat.position);

            SetTime(79.95);
            Step(0.2f);
            Assert.AreEqual(spots[0].position, cat.position, "First it goes away from the old place");
            Assert.Less(cat.localScale.x, 1f);
            Assert.IsFalse(bike.gameObject.activeSelf);
            Step(1f);
            Assert.IsTrue(bike.gameObject.activeSelf);
            Assert.AreEqual(Vector3.one, bike.localScale);
            Assert.AreEqual(spots[1].position, cat.position);
            Assert.AreEqual(Vector3.one, cat.localScale);

            for (int i = 0; i < 1600 && _clock.Phase != DayPhase.Night; i++) Step(0.1f);
            Step(1f);
            Assert.AreEqual(spots[2].position, cat.position);
            Assert.IsTrue(bike.gameObject.activeSelf);

            for (int i = 0; i < 1600 && _clock.Phase != DayPhase.Morning; i++) Step(0.1f);
            Step(1f);
            Assert.AreEqual(spots[0].position, cat.position);
            Assert.IsFalse(bike.gameObject.activeSelf);
            yield return null;
        }

        [Test]
        public void Riders_AreSmallEnough_AndTouchNothing()
        {
            foreach (Transform rider in Riders())
            {
                // The light mesh that only throws the shadow is never seen, so it is not part of the rider.
                int triangles = rider.GetComponentsInChildren<MeshFilter>(true)
                    .Where(filter => filter.GetComponent<MeshRenderer>().shadowCastingMode != ShadowCastingMode.ShadowsOnly)
                    .Sum(filter => (int)filter.sharedMesh.GetIndexCount(0) / 3);
                Assert.LessOrEqual(triangles, TrianglesOfARider, rider.name);
                Assert.IsEmpty(rider.GetComponentsInChildren<Collider>(true));
            }
        }

        // AC-ALY-05
        [UnityTest]
        public IEnumerator Frame_WithARider_AllocatesNothing()
        {
            WaitForRider();
            yield return null;
            var traffic = Read<AlleyTraffic>(_root, "_alleyTraffic");
            TestDelegate frame = () =>
            {
                traffic.Tick();
                _view.LateTick();
            };

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        private Transform WaitForRider()
        {
            for (int i = 0; i < 400; i++)
            {
                Step(0.1f);
                Transform rider = Riders().FirstOrDefault(r => r.gameObject.activeSelf);
                if (rider != null) return rider;
            }

            Assert.Fail("Nobody came in 40 seconds");
            return null;
        }

        private Transform[] Riders() => Read<Transform[]>(_view, "_riders");

        private void Step(float seconds)
        {
            var traffic = Read<AlleyTraffic>(_root, "_alleyTraffic");
            for (float left = seconds; left > 0.001f; left -= 0.1f)
            {
                _clock.Tick(0.1f);
                traffic.Tick();
                _view.LateTick();
            }
        }

        private void SetTime(double timeOfDay) =>
            typeof(GameClock).GetMethod("SetDay", Hidden).Invoke(_clock, new object[] { timeOfDay, 2 });

        private static T Read<T>(object owner, string field) =>
            (T)owner.GetType().GetField(field, Hidden).GetValue(owner);
    }
}
