using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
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

namespace TapHoa.Tests.PlayMode.Clock
{
    /// <summary>
    /// AC-2 to AC-4 of day-night-clock story 005: the clock in GameRoot, and the app in the background.
    /// An error or exception that no test expects fails that test.
    /// </summary>
    public class GameRootClockTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const int FramesToWait = 5;
        private const int LongFrameMilliseconds = 150;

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

        // Story 005, AC-2

        [UnityTest]
        public IEnumerator Shop_Loaded_RunsTheClockFromTheMorningOfDayOne()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            GameClock clock = ClockOf(GameObject.Find("GameRoot").GetComponent<GameRoot>());

            yield return WaitFrames(FramesToWait);

            Assert.Greater(clock.GameTime, 0);
            Assert.AreEqual(clock.GameTime, clock.TimeOfDay, 1e-6);
            Assert.AreEqual(DayPhase.Morning, clock.Phase);
            Assert.AreEqual(1, clock.DayCount);
            Assert.IsFalse(clock.IsPaused);
        }

        [UnityTest]
        public IEnumerator Awake_ListenerOfASubclass_HearsOneInstantMorning()
        {
            ProbeRoot root = StartRoot();

            CollectionAssert.AreEqual(new[] { "now Morning" }, root.Events);
            yield return WaitFrames(FramesToWait);
            CollectionAssert.AreEqual(new[] { "now Morning" }, root.Events);
        }

        // The clock ticks first, with the raw time of the same frame.
        [UnityTest]
        public IEnumerator Tick_EachFrame_HasTheTimeOfThisFrame()
        {
            ProbeRoot root = StartRoot();

            yield return WaitFrames(FramesToWait);

            Assert.GreaterOrEqual(root.Frames.Count, FramesToWait);
            double sum = 0;
            foreach ((float unscaledDelta, float gameDelta, double gameTime) in root.Frames)
            {
                Assert.AreEqual(Mathf.Clamp(unscaledDelta, 0f, 0.25f), gameDelta);
                sum += gameDelta;
                Assert.AreEqual(sum, gameTime, 1e-6);
            }
        }

        // Between the 0.1 seconds of the real delta and the 0.25 seconds of the clock.
        [UnityTest]
        public IEnumerator Tick_LongFrame_IsNotLimitedLikeTheRealDelta()
        {
            ProbeRoot root = StartRoot();
            yield return WaitFrames(FramesToWait);

            root.Frames.Clear();
            Thread.Sleep(LongFrameMilliseconds);
            yield return WaitFrames(2);

            Assert.Greater(root.Frames.Max(f => f.GameDelta), 0.14f);
        }

        // Story 005, AC-3

        [UnityTest]
        public IEnumerator Background_FifteenMinutesEachWayTwice_AddsOneDayAndRunsOn()
        {
            ProbeRoot root = StartRoot();
            var wallClock = UseFakeWallClock(root);
            GameClock clock = ClockOf(root);
            yield return WaitFrames(FramesToWait);
            double gameTime = clock.GameTime;
            root.Events.Clear();

            SendPause(root, true);
            wallClock.UtcNow = wallClock.UtcNow.AddMinutes(8);
            SendPause(root, true);
            Assert.IsTrue(clock.HasPause(PauseReason.Background));
            yield return WaitFrames(FramesToWait);
            Assert.AreEqual(gameTime, clock.GameTime);

            wallClock.UtcNow = wallClock.UtcNow.AddMinutes(7);
            SendPause(root, false);
            wallClock.UtcNow = wallClock.UtcNow.AddMinutes(15);
            SendPause(root, false);

            CollectionAssert.AreEqual(new[] { "now Morning (paused)", "day" }, root.Events);
            Assert.AreEqual(2, clock.DayCount);
            Assert.AreEqual(0, clock.TimeOfDay);
            Assert.AreEqual(gameTime, clock.GameTime);
            Assert.IsFalse(clock.IsPaused);

            yield return WaitFrames(FramesToWait);
            Assert.Greater(clock.GameTime, gameTime);
        }

        [UnityTest]
        public IEnumerator Background_FiveSeconds_KeepsTheTimeOfDay()
        {
            ProbeRoot root = StartRoot();
            var wallClock = UseFakeWallClock(root);
            GameClock clock = ClockOf(root);
            yield return WaitFrames(FramesToWait);
            double timeOfDay = clock.TimeOfDay;

            SendPause(root, true);
            wallClock.UtcNow = wallClock.UtcNow.AddSeconds(5);
            SendPause(root, false);

            Assert.AreEqual(timeOfDay, clock.TimeOfDay);
            Assert.AreEqual(1, clock.DayCount);
        }

        // Unity does this by itself right after Awake.
        [UnityTest]
        public IEnumerator Background_ReturnWithoutLeaving_DoesNothing()
        {
            ProbeRoot root = StartRoot();
            UseFakeWallClock(root);
            GameClock clock = ClockOf(root);

            SendPause(root, false);

            Assert.AreEqual(1, clock.DayCount);
            Assert.IsFalse(clock.IsPaused);
            CollectionAssert.AreEqual(new[] { "now Morning" }, root.Events);
            yield break;
        }

        [UnityTest]
        public IEnumerator Background_WhileDecorating_StaysPausedAfterTheReturn()
        {
            ProbeRoot root = StartRoot();
            var wallClock = UseFakeWallClock(root);
            GameClock clock = ClockOf(root);
            clock.AddPause(PauseReason.Decor);

            SendPause(root, true);
            wallClock.UtcNow = wallClock.UtcNow.AddMinutes(15);
            SendPause(root, false);
            yield return WaitFrames(FramesToWait);

            Assert.IsTrue(clock.HasPause(PauseReason.Decor));
            Assert.IsFalse(clock.HasPause(PauseReason.Background));
            Assert.AreEqual(0, clock.TimeOfDay);
            Assert.AreEqual(0, clock.GameTime);
            Assert.AreEqual(2, clock.DayCount);
        }

        // Story 005, AC-4

        [UnityTest]
        public IEnumerator Assemble_NoClockAsset_LogsItsTypeAndIgnoresTheBackground()
        {
            LogAssert.Expect(LogType.Error, new Regex("No tuning asset for ClockTuning"));
            var money = ScriptableObject.CreateInstance<MoneyTuningAsset>();
            _created.Add(money);

            ProbeRoot root = StartRoot(money);
            SendPause(root, true);
            SendPause(root, false);
            yield return WaitFrames(FramesToWait);

            Assert.IsEmpty(root.Frames);
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private ProbeRoot StartRoot() => StartRoot(RequiredTuning.Create(_created));

        /// <summary>Creates a root with a camera, an empty catalog and these assets, and switches it on.</summary>
        private ProbeRoot StartRoot(params TuningAsset[] assets)
        {
            var rootObject = new GameObject("GameRoot");
            _created.Add(rootObject);
            rootObject.SetActive(false);
            var catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalogAsset);

            var root = rootObject.AddComponent<ProbeRoot>();
            Field("_cameraView").SetValue(root, rootObject.AddComponent<CameraView>());
            Field("_catalogAsset").SetValue(root, catalogAsset);
            Field("_mapAssets").SetValue(root, RequiredMaps.Create(_created));
            RequiredViews.AddTo(root, _created);
            Field("_faultView").SetValue(root, rootObject.AddComponent<FaultView>());
            Field("_tuningAssets").SetValue(root, assets);
            rootObject.SetActive(true);
            return root;
        }

        private static FakeWallClock UseFakeWallClock(GameRoot root)
        {
            var wallClock = new FakeWallClock();
            Field("_wallClock").SetValue(root, wallClock);
            return wallClock;
        }

        private static GameClock ClockOf(GameRoot root) => (GameClock)Field("_clock").GetValue(root);

        // Unity's own message. Nothing else in a test can put the app in the background.
        private static void SendPause(GameRoot root, bool isPaused) => typeof(GameRoot)
            .GetMethod("OnApplicationPause", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(root, new object[] { isPaused });

        private static FieldInfo Field(string name) =>
            typeof(GameRoot).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

        private sealed class FakeWallClock : IWallClock
        {
            public DateTime UtcNow { get; set; } = new DateTime(2026, 12, 23, 20, 0, 0, DateTimeKind.Utc);
        }

        private sealed class ProbeRoot : GameRoot
        {
            public List<string> Events { get; } = new List<string>();

            public List<(float UnscaledDelta, float GameDelta, double GameTime)> Frames { get; } =
                new List<(float UnscaledDelta, float GameDelta, double GameTime)>();

            protected override void Assemble()
            {
                base.Assemble();
                Clock.PhaseChanged += change => Events.Add(
                    (change.Instant ? "now " : "") + change.To + (Clock.IsPaused ? " (paused)" : ""));
                Clock.DayStarted += () => Events.Add("day");
            }

            protected override void Tick()
            {
                base.Tick();
                Frames.Add((Time.unscaledDeltaTime, Clock.GameDelta, Clock.GameTime));
            }
        }
    }
}
