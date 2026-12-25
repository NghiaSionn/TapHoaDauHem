using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TapHoa.Tests.PlayMode.Feature
{
    // design/gdd/day-night-clock.md, rules 9 to 14, in the real shop.
    public sealed class GameRootLightTests : GameRootTestBase
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const float ColourStep = 1f / 255f;

        private GameClock _clock;
        private ShopLighting _lighting;

        [UnitySetUp]
        public IEnumerator OpenShop()
        {
            yield return SceneManager.LoadSceneAsync("Shop", LoadSceneMode.Additive);
            yield return null;
            var root = Object.FindAnyObjectByType<GameRoot>();
            _clock = Read<GameClock>(root, "_clock");
            _lighting = Object.FindAnyObjectByType<ShopLighting>();
        }

        [UnityTearDown]
        public IEnumerator CloseShop()
        {
            yield return SceneManager.UnloadSceneAsync("Shop");
        }

        // AC-15 and AC-17
        [UnityTest]
        public IEnumerator Frame_AfternoonAndNight_ShowTheirSunAndLamp()
        {
            Light sun = Read<Light>(_lighting, "_sun");
            SetTime(110);
            yield return null;
            Color32 golden = sun.color;
            Assert.AreEqual(new Color32(0xFF, 0xC9, 0x8A, 0xFF), golden);
            Assert.AreEqual(0f, Lamp(), ColourStep);

            SetTime(200);
            yield return null;
            Assert.Greater(Lamp(), 0.5f);
            Assert.Less(sun.intensity, 1f);

            Camera eye = Object.FindAnyObjectByType<CameraView>().GetComponent<Camera>();
            Assert.Greater(eye.backgroundColor.b, eye.backgroundColor.r);
        }

        // Rule 9: the painted sun is clearest in the golden hour and gone at night.
        [UnityTest]
        public IEnumerator Frame_EachPhase_PaintedLightFollows()
        {
            var painted = Read<Renderer>(_lighting, "_painted");
            foreach ((double time, float clear) in new[] { (40.0, 0.3f), (110.0, 1f), (200.0, 0f) })
            {
                SetTime(time);
                yield return null;
                Assert.AreEqual(clear, Shader.GetGlobalVector("_TapHoaPainted").w, 0.01f);
                Assert.AreEqual(clear > 0f, painted.enabled);
            }
        }

        // Rule 14
        [UnityTest]
        public IEnumerator Frame_ClockPassesTheMorning_WashingGoesAway()
        {
            Transform clothes = Read<Transform>(Object.FindAnyObjectByType<LaundryView>(), "_clothes");
            Assert.IsTrue(clothes.gameObject.activeSelf);

            SetTime(79.9);
            _clock.Tick(0.2f);
            Assert.IsTrue(clothes.gameObject.activeSelf);
            for (int i = 0; i < 4; i++) _clock.Tick(0.1f);
            yield return null;

            Assert.IsFalse(clothes.gameObject.activeSelf);
        }

        private void SetTime(double timeOfDay) =>
            typeof(GameClock).GetMethod("SetDay", Hidden).Invoke(_clock, new object[] { timeOfDay, 2 });

        private static float Lamp() => Shader.GetGlobalVector("_TapHoaLampColor").x;

        private static T Read<T>(object owner, string field) =>
            (T)owner.GetType().GetField(field, Hidden).GetValue(owner);
    }
}
