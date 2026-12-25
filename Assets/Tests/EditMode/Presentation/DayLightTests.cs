using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Presentation
{
    // design/gdd/day-night-clock.md, rules 9 to 13.
    public sealed class DayLightTests
    {
        private const float Close = 1e-4f;
        private const float TransitionTime = 0.5f;

        private Clock _clock;
        private Decor _decor;
        private FakeRealTime _time;
        private DayLight _light;

        [SetUp]
        public void SetUp()
        {
            _clock = new Clock { Phase = DayPhase.Morning, PhaseBlend = 1f };
            _decor = new Decor();
            _time = new FakeRealTime();
            var shared = new SharedTuning(8, 2, 2, 0.05f, 60, TransitionTime, 96f, 0.45f, 8f);
            _light = new DayLight(
                _clock, _decor, _time, new FakeTuned<LightingTuning>(Moods()), new FakeTuned<SharedTuning>(shared));
        }

        // AC-15
        [TestCase(DayPhase.Morning, 1f)]
        [TestCase(DayPhase.Afternoon, 2f)]
        [TestCase(DayPhase.Night, 3f)]
        public void LateTick_PhaseHolds_LightIsExactlyThatOfThePhase(DayPhase phase, float sun)
        {
            Go(phase, 1f);

            Assert.AreEqual(sun, _light.Current.SunIntensity);
        }

        // Formulas: a quarter of the time gives 0.156 of the way.
        [Test]
        public void LateTick_AQuarterIntoTheNight_SmoothPartOfTheWay()
        {
            Go(DayPhase.Night, 0.25f);

            Assert.AreEqual(2.15625f, _light.Current.SunIntensity, Close);
        }

        // AC-17
        [Test]
        public void LateTick_WholeDay_LampBurnsOnlyAtNight()
        {
            Go(DayPhase.Morning, 1f);
            Assert.AreEqual(0f, _light.Current.Lamp);
            Go(DayPhase.Afternoon, 1f);
            Assert.AreEqual(0f, _light.Current.Lamp);
            Go(DayPhase.Night, 0.5f);
            Assert.AreEqual(0.5f, _light.Current.Lamp, Close);
            Go(DayPhase.Night, 1f);
            Assert.AreEqual(1f, _light.Current.Lamp);
            Go(DayPhase.Morning, 0.5f);
            Assert.AreEqual(0.5f, _light.Current.Lamp, Close);
        }

        // AC-18
        [Test]
        public void LateTick_DecoratingAndBack_DisplayLightThenTheHourAgain()
        {
            Go(DayPhase.Night, 0.5f);
            float before = _light.Current.SunIntensity;

            _decor.IsActive = true;
            _light.LateTick();
            Assert.AreEqual(before, _light.Current.SunIntensity, Close);
            Wait(TransitionTime);
            Assert.AreEqual(9f, _light.Current.SunIntensity);

            _decor.IsActive = false;
            _light.LateTick();
            Wait(TransitionTime);
            Assert.AreEqual(before, _light.Current.SunIntensity, Close);
        }

        // AC-25
        [Test]
        public void LateTick_LeavesDecoratingHalfway_StartsFromTheLightThatShows()
        {
            Go(DayPhase.Afternoon, 1f);
            _decor.IsActive = true;
            _light.LateTick();
            Wait(0.2f);
            float shown = _light.Current.SunIntensity;
            Assert.Greater(shown, 2f);
            Assert.Less(shown, 9f);

            _decor.IsActive = false;
            _light.LateTick();
            Assert.AreEqual(shown, _light.Current.SunIntensity, Close);

            Wait(0.2f);
            Assert.AreEqual(2f, _light.Current.SunIntensity);
        }

        // AC-21, and rule 8: a jump of the clock shows at once.
        [Test]
        public void LateTick_ClockJumps_NoWayBetween()
        {
            Go(DayPhase.Night, 1f);
            Go(DayPhase.Morning, 1f);

            Assert.AreEqual(1f, _light.Current.SunIntensity);
        }

        [Test]
        public void IsChanged_NothingMoves_OnlyTheFirstTime()
        {
            _light.LateTick();
            Assert.IsTrue(_light.IsChanged);

            Wait(1f);
            Assert.IsFalse(_light.IsChanged);

            _clock.Phase = DayPhase.Afternoon;
            _clock.PhaseBlend = 0f;
            _light.LateTick();
            Assert.IsTrue(_light.IsChanged);
        }

        [Test]
        public void IsChanged_ClockRunsWhileDecorating_False()
        {
            _decor.IsActive = true;
            _light.LateTick();
            Wait(1f);

            _clock.Phase = DayPhase.Night;
            Wait(1f);

            Assert.IsFalse(_light.IsChanged);
        }

        [Test]
        public void Check_GoodMoods_NoProblem()
        {
            var problems = new List<DataProblem>();

            LightingTuning.Check(Good(-50f), "Lighting", problems);

            CollectionAssert.IsEmpty(problems);
        }

        [Test]
        public void Check_SunTurnsTooFar_OneWarning()
        {
            var problems = new List<DataProblem>();

            LightingTuning.Check(Good(0f), "Lighting", problems);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("turn of the sun", problems[0].Message);
        }

        // AC-15: 30% in the morning, 100% in the afternoon, so 65% half way.
        [Test]
        public void Lerp_HalfWayToTheAfternoon_PaintedLightIsHalfWayToo()
        {
            LightingState light = LightingBlend.Lerp(
                Mood(1f, 0f, painted: 0.3f), Mood(1f, 0f, painted: 1f), 0.5f);

            Assert.AreEqual(0.65f, light.Painted, 0.01f);
        }

        [Test]
        public void Check_MoonPaintsSunOnTheFloor_OneProblem()
        {
            var problems = new List<DataProblem>();
            LightingTuning.Check(new LightingTuning(
                Mood(1f, 0f), Mood(1f, 0f), Mood(1f, 1f, painted: 0.5f), Mood(1f, 0f), Vector3.One, 1f, 7f),
                "Lighting", problems);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("night painted light", problems[0].Message);
        }

        private void Go(DayPhase phase, float blend)
        {
            _clock.Phase = phase;
            _clock.PhaseBlend = blend;
            _light.LateTick();
        }

        // A little more than asked: sums of small numbers fall short.
        private void Wait(float seconds)
        {
            _time.RealTime += seconds + Close;
            _light.LateTick();
            _light.LateTick();
        }

        private static LightingTuning Moods() =>
            new LightingTuning(Mood(1f, 0f), Mood(2f, 0f), Mood(3f, 1f), Mood(9f, 0f), Vector3.One, 1f, 7f);

        private static LightingTuning Good(float morningYaw) => new LightingTuning(
            Mood(1f, 0f, morningYaw), Mood(1f, 0f), Mood(1f, 1f), Mood(1f, 0f), Vector3.One, 1f, 7f);

        private static LightingState Mood(float sun, float lamp, float yaw = -50f, float painted = 0f) =>
            new LightingState(Vector3.One, sun, 50f, yaw, 0.5f, Vector3.One, Vector3.One, Vector3.One, lamp, painted);

        private sealed class Clock : IGameClock
        {
            public double GameTime => 0;

            public float GameDelta => 0f;

            public float TimeScale => 1f;

            public DayPhase Phase { get; set; }

            public float PhaseBlend { get; set; }

            public bool IsPaused => false;

            public event Action<PhaseChange> PhaseChanged { add { } remove { } }

            public event Action DayStarted { add { } remove { } }

            public event Action PauseChanged { add { } remove { } }

            public bool HasPause(PauseReason reason) => false;
        }

        private sealed class Decor : IDecorSession
        {
            public bool IsActive { get; set; }

            public event Action Entered { add { } remove { } }

            public event Action Exited { add { } remove { } }
        }
    }
}
