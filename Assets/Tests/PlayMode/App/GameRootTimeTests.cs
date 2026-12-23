using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>
    /// AC-1 and AC-2 of app-shell story 007: frame rate, time scale and real time in GameRoot.
    /// An error log that no test expects fails that test, so each Expect here means exactly one error.
    /// </summary>
    public class GameRootTimeTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const int FramesToWait = 5;
        private const float MaxRealDelta = 0.1f;

        private static readonly Regex TimeScaleError = new Regex("timeScale");

        private readonly List<Object> _created = new List<Object>();

        private int _originalFrameRate;

        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;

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

        [UnityTest]
        public IEnumerator ShopScene_Loaded_SetsTargetFrameRateTo30()
        {
            Application.targetFrameRate = -1;

            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);

            Assert.AreEqual(30, Application.targetFrameRate);
        }

        [UnityTest]
        public IEnumerator TimeScale_OffForSeveralFrames_LogsOneError()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            LogAssert.Expect(LogType.Error, TimeScaleError);

            Time.timeScale = 0.5f;
            yield return WaitFrames(FramesToWait);
        }

        [UnityTest]
        public IEnumerator TimeScale_OffAgainAfterReturningTo1_LogsOneMoreError()
        {
            CreateRoot();
            LogAssert.Expect(LogType.Error, TimeScaleError);
            Time.timeScale = 0.5f;
            yield return WaitFrames(FramesToWait);

            Time.timeScale = 1f;
            yield return WaitFrames(FramesToWait);

            LogAssert.Expect(LogType.Error, TimeScaleError);
            Time.timeScale = 0.5f;
            yield return WaitFrames(FramesToWait);
        }

        [UnityTest]
        public IEnumerator TimeScale_ChangedWhileOff_LogsNoMoreErrors()
        {
            CreateRoot();
            LogAssert.Expect(LogType.Error, TimeScaleError);
            Time.timeScale = 0.5f;
            yield return WaitFrames(FramesToWait);

            Time.timeScale = 2f;
            yield return WaitFrames(FramesToWait);
        }

        [UnityTest]
        public IEnumerator TimeScale_AfterError_TickStillRunsNextFrame()
        {
            ProbeRoot root = CreateRoot();
            LogAssert.Expect(LogType.Error, TimeScaleError);
            Time.timeScale = 0.5f;
            yield return null;
            int ticksInErrorFrame = root.Samples.Count;

            yield return null;

            Assert.AreEqual(1, ticksInErrorFrame, "The frame that logs the error must tick too");
            Assert.AreEqual(2, root.Samples.Count);
        }

        [UnityTest]
        public IEnumerator RealTime_TimeScaleZero_FollowsUnscaledTimeOfEachFrame()
        {
            LogAssert.Expect(LogType.Error, TimeScaleError);
            Time.timeScale = 0f;
            ProbeRoot root = CreateRoot();

            yield return WaitFrames(FramesToWait);

            Assert.GreaterOrEqual(root.Samples.Count, FramesToWait);
            double expectedTime = 0;
            foreach (Sample sample in root.Samples)
            {
                expectedTime += sample.RealDelta;

                Assert.AreEqual(Mathf.Clamp(sample.UnscaledDelta, 0f, MaxRealDelta), sample.RealDelta);
                Assert.AreEqual(expectedTime, sample.RealTime);
            }

            // Without this, frames of length 0 would pass with any source of time.
            Assert.Greater(expectedTime, 0);
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private ProbeRoot CreateRoot()
        {
            var rootObject = new GameObject("GameRoot");
            _created.Add(rootObject);
            rootObject.SetActive(false);
            var catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalogAsset);

            var root = rootObject.AddComponent<ProbeRoot>();
            SetField(root, "_cameraView", rootObject.AddComponent<CameraView>());
            SetField(root, "_catalogAsset", catalogAsset);
            SetField(root, "_mapAssets", RequiredMaps.Create(_created));
            RequiredViews.AddTo(root, _created);
            SetField(root, "_faultView", rootObject.AddComponent<FaultView>());
            SetField(root, "_tuningAssets", RequiredTuning.Create(_created));
            rootObject.SetActive(true);
            return root;
        }

        private static void SetField(GameRoot root, string name, object value) =>
            typeof(GameRoot).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, value);

        private readonly struct Sample
        {
            public Sample(float realDelta, double realTime, float unscaledDelta)
            {
                RealDelta = realDelta;
                RealTime = realTime;
                UnscaledDelta = unscaledDelta;
            }

            public float RealDelta { get; }

            public double RealTime { get; }

            public float UnscaledDelta { get; }
        }

        private sealed class ProbeRoot : GameRoot
        {
            public List<Sample> Samples { get; } = new List<Sample>();

            protected override void Tick()
            {
                base.Tick();
                Samples.Add(new Sample(RealDelta, RealTime, Time.unscaledDeltaTime));
            }
        }
    }
}
