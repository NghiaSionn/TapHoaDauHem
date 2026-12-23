using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Clock
{
    /// <summary>AC-1 to AC-4 of day-night-clock story 001, AC-1 to AC-3 of story 002.</summary>
    public class GameClockTests
    {
        private const float Frame = 1f / 30f;

        private FakeLog _log;
        private FakeTuned<ClockTuning> _tuning;
        private GameClock _clock;

        // Every event, in order: the new phase, "now " before it when instant, or "day".
        private List<string> _events;

        [SetUp]
        public void SetUp()
        {
            _log = new FakeLog();
            _tuning = new FakeTuned<ClockTuning>(ClockSamples.Tuning());
            _events = new List<string>();
            _clock = new GameClock(_tuning, new JsonUtilityJson(), _log);
            _clock.PhaseChanged += change => _events.Add((change.Instant ? "now " : "") + change.To);
            _clock.DayStarted += () => _events.Add("day");
        }

        // Story 001, AC-1

        [Test]
        public void Tick_TenSecondsOfFrames_MovesBothTimesByTen()
        {
            Load(30);

            TickFrames(300);

            Assert.AreEqual(10, _clock.GameTime, 0.05);
            Assert.AreEqual(40, _clock.TimeOfDay, 0.05);
        }

        [TestCase(2f, 0.25f)]
        [TestCase(0.25f, 0.25f)]
        [TestCase(0.1f, 0.1f)]
        [TestCase(0f, 0f)]
        [TestCase(-1f, 0f)]
        public void Tick_AnyFrame_StepsAtMostMaxDelta(float rawDelta, float expected)
        {
            _clock.Tick(rawDelta);

            Assert.AreEqual(expected, _clock.GameDelta);
            Assert.AreEqual(expected, _clock.GameTime, 1e-6);
            Assert.AreEqual(expected, _clock.TimeOfDay, 1e-6);
        }

        [Test]
        public void Tick_TimeScaleTwo_DoublesTheLimitedStep()
        {
            _tuning.Value = ClockSamples.Tuning(timeScale: 2f);

            _clock.Tick(2f);

            Assert.AreEqual(2f, _clock.TimeScale);
            Assert.AreEqual(0.5f, _clock.GameDelta);
            Assert.AreEqual(0.5, _clock.GameTime);
        }

        [Test]
        public void Tick_AfterManyHours_KeepsItsPrecision()
        {
            Load(0, gameTime: 100_000);

            TickFrames(1000);

            Assert.AreEqual(100_033.33, _clock.GameTime, 0.01);
        }

        // Story 001, AC-2

        [Test]
        public void Tick_PastTheEndOfTheDay_StartsOneNewDay()
        {
            Load(239.9);

            _clock.Tick(0.2f);

            Assert.AreEqual(0.1, _clock.TimeOfDay, 1e-6);
            Assert.AreEqual(2, _clock.DayCount);
            AssertEvents("day");
        }

        [Test]
        public void Tick_ExactlyToTheEndOfTheDay_StartsTheNewDayAtZero()
        {
            Load(239.75);

            _clock.Tick(0.25f);

            Assert.AreEqual(0, _clock.TimeOfDay);
            Assert.AreEqual(2, _clock.DayCount);
            Assert.AreEqual(1f, _clock.PhaseBlend);
            AssertEvents("day");
        }

        [TestCase(79.9, DayPhase.Morning)]
        [TestCase(80, DayPhase.Afternoon)]
        [TestCase(149.9, DayPhase.Afternoon)]
        [TestCase(150, DayPhase.Night)]
        [TestCase(219.9, DayPhase.Night)]
        [TestCase(220, DayPhase.Morning)]
        [TestCase(0, DayPhase.Morning)]
        public void Phase_AtTimeOfDay_FollowsTheTable(double timeOfDay, DayPhase expected)
        {
            Load(timeOfDay);

            Assert.AreEqual(240f, _tuning.Value.DayLength);
            Assert.AreEqual(expected, _clock.Phase);
        }

        [TestCase(79.75, DayPhase.Morning, DayPhase.Afternoon)]
        [TestCase(149.75, DayPhase.Afternoon, DayPhase.Night)]
        [TestCase(219.75, DayPhase.Night, DayPhase.Morning)]
        public void Tick_ExactlyToAMark_RaisesThePhaseOnce(double timeOfDay, DayPhase from, DayPhase to)
        {
            Load(timeOfDay);
            var changes = new List<PhaseChange>();
            _clock.PhaseChanged += changes.Add;

            _clock.Tick(0.25f);
            _clock.Tick(0.25f);

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(from, changes[0].From);
            Assert.AreEqual(to, changes[0].To);
            Assert.IsFalse(changes[0].Instant);
        }

        [Test]
        public void Tick_WholeDay_RaisesEachPhaseOnceInOrder()
        {
            TickFrames(7201);

            AssertEvents("Afternoon", "Night", "Morning", "day");
        }

        // Story 001, AC-3

        [TestCase(80, 0f)]
        [TestCase(150, 0f)]
        [TestCase(155, 0.25f)]
        [TestCase(170, 1f)]
        [TestCase(120, 1f)]
        [TestCase(230, 0.5f)]
        [TestCase(0, 1f)]
        [TestCase(40, 1f)]
        public void PhaseBlend_AtTimeOfDay_FollowsTheFormula(double timeOfDay, float expected)
        {
            Load(timeOfDay);

            Assert.AreEqual(expected, _clock.PhaseBlend, 1e-5f);
        }

        [Test]
        public void PhaseBlend_ShortestBlend_GoesFromZeroToOne()
        {
            _tuning.Value = ClockSamples.Tuning(blendLength: 1f);
            Load(80);
            Assert.AreEqual(0f, _clock.PhaseBlend);

            _clock.Tick(0.25f);
            Assert.AreEqual(0.25f, _clock.PhaseBlend);

            for (int i = 0; i < 4; i++) _clock.Tick(0.25f);
            Assert.AreEqual(1f, _clock.PhaseBlend);
        }

        [Test]
        public void Tick_OneStepPastTwoMarks_RaisesBothInOrder()
        {
            _tuning.Value = ClockSamples.Tuning(blendLength: 1f, maxDelta: 0.5f, timeScale: 10f);
            Load(180); // Dawn starts at 182, the day ends at 183.

            _clock.Tick(0.5f);

            Assert.AreEqual(2, _clock.TimeOfDay, 1e-6);
            AssertEvents("Morning", "day");
        }

        // AC-6 of the GDD: with a blend of 20 the step from 218 reaches 223, so only dawn.
        [Test]
        public void Tick_LargestStepFrom218_RaisesOnlyDawn()
        {
            _tuning.Value = ClockSamples.Tuning(maxDelta: 0.5f, timeScale: 10f);
            Load(218);

            _clock.Tick(0.5f);

            Assert.AreEqual(223, _clock.TimeOfDay, 1e-6);
            AssertEvents("Morning");
        }

        [Test]
        public void PhaseChanged_WhileListening_ClockHasItsFinalState()
        {
            _tuning.Value = ClockSamples.Tuning(blendLength: 1f, maxDelta: 0.5f, timeScale: 10f);
            Load(180);
            var states = new List<(double GameTime, double TimeOfDay, DayPhase Phase, float Blend, int Day)>();
            void Keep() => states.Add(
                (_clock.GameTime, _clock.TimeOfDay, _clock.Phase, _clock.PhaseBlend, _clock.DayCount));
            _clock.PhaseChanged += _ => Keep();
            _clock.DayStarted += Keep;

            _clock.Tick(0.5f);

            Assert.AreEqual(2, states.Count);
            Assert.AreEqual((5d, 2d, DayPhase.Morning, 1f, 2), states[0]);
            Assert.AreEqual(states[0], states[1]);
        }

        // The numbers can change while playing in the editor.
        [Test]
        public void Tick_MorningShortenedWhilePlaying_RaisesTheNewPhaseOnce()
        {
            Load(70);
            _tuning.Value = ClockSamples.Tuning(morningHold: 40f);

            _clock.Tick(0.1f);
            _clock.Tick(0.1f);

            Assert.AreEqual(DayPhase.Afternoon, _clock.Phase);
            AssertEvents("Afternoon");
        }

        // Story 001, AC-4

        [Test]
        public void Tick_AThousandFrames_AllocatesNothing()
        {
            int heard = 0;
            var clock = new GameClock(_tuning, new JsonUtilityJson(), _log);
            clock.PhaseChanged += _ => heard++;
            clock.DayStarted += () => heard++;
            clock.TryRestore(ClockSamples.Save(230), new LoadReport());
            clock.Tick(Frame);

            Assert.That(
                () =>
                {
                    // 250 seconds: three phases and the end of two days.
                    for (int i = 0; i < 1000; i++) clock.Tick(0.25f);
                },
                Is.Not.AllocatingGCMemory());
            Assert.AreEqual(5, heard);
        }

        [TestCase("tuning")]
        [TestCase("json")]
        [TestCase("log")]
        public void Constructor_NullParameter_ThrowsWithItsName(string missing)
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new GameClock(
                missing == "tuning" ? null : _tuning,
                missing == "json" ? null : new JsonUtilityJson(),
                missing == "log" ? null : _log));

            Assert.AreEqual(missing, exception.ParamName);
        }

        // Story 002, AC-1

        [Test]
        public void Pause_TwoReasons_ClockRunsOnlyWhenBothAreGone()
        {
            var paused = new List<bool>();

            _clock.AddPause(PauseReason.Decor);
            paused.Add(_clock.IsPaused);
            _clock.AddPause(PauseReason.Background);
            paused.Add(_clock.IsPaused);
            _clock.RemovePause(PauseReason.Background);
            paused.Add(_clock.IsPaused);
            _clock.RemovePause(PauseReason.Decor);
            paused.Add(_clock.IsPaused);

            CollectionAssert.AreEqual(new[] { true, true, true, false }, paused);
        }

        [Test]
        public void HasPause_OneReason_IsTrueOnlyForIt()
        {
            _clock.AddPause(PauseReason.Decor);

            Assert.IsTrue(_clock.HasPause(PauseReason.Decor));
            Assert.IsFalse(_clock.HasPause(PauseReason.Background));
        }

        [Test]
        public void Tick_WhilePaused_MovesNothingAndRaisesNothing()
        {
            Load(79.9);
            _clock.Tick(0.05f);
            double gameTime = _clock.GameTime;
            double timeOfDay = _clock.TimeOfDay;

            _clock.AddPause(PauseReason.Decor);
            Assert.AreEqual(0f, _clock.GameDelta);
            TickFrames(150);

            Assert.AreEqual(gameTime, _clock.GameTime);
            Assert.AreEqual(timeOfDay, _clock.TimeOfDay);
            Assert.AreEqual(0f, _clock.GameDelta);
            Assert.IsEmpty(_events);

            _clock.RemovePause(PauseReason.Decor);
            _clock.Tick(0.1f);

            Assert.AreEqual(gameTime + 0.1, _clock.GameTime, 1e-6);
            Assert.AreEqual(timeOfDay + 0.1, _clock.TimeOfDay, 1e-6);
            AssertEvents("Afternoon");
        }

        // Story 002, AC-2

        [Test]
        public void AddPause_SameReasonTwice_OneRemovalStartsTheClock()
        {
            _clock.AddPause(PauseReason.Decor);
            _clock.AddPause(PauseReason.Decor);

            _clock.RemovePause(PauseReason.Decor);

            Assert.IsFalse(_clock.IsPaused);
            Assert.IsEmpty(_log.Warnings);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RemovePause_ReasonNotThere_ChangesNothingAndLogsOneWarning(bool isDecorating)
        {
            if (isDecorating) _clock.AddPause(PauseReason.Decor);
            int changes = 0;
            _clock.PauseChanged += () => changes++;

            _clock.RemovePause(PauseReason.Background);

            Assert.AreEqual(isDecorating, _clock.IsPaused);
            Assert.AreEqual(0, changes);
            Assert.AreEqual(1, _log.Warnings.Count);
            StringAssert.Contains("Background", _log.Warnings[0]);
        }

        // Story 002, AC-3

        [Test]
        public void PauseChanged_EachChangeOfTheSet_IsRaisedOnceAfterTheChange()
        {
            var paused = new List<bool>();
            _clock.PauseChanged += () => paused.Add(_clock.IsPaused);

            _clock.AddPause(PauseReason.Decor);
            _clock.AddPause(PauseReason.Decor);
            _clock.AddPause(PauseReason.Background);
            _clock.RemovePause(PauseReason.Decor);
            _clock.RemovePause(PauseReason.Background);

            CollectionAssert.AreEqual(new[] { true, true, true, false }, paused);
        }

        private void Load(double timeOfDay, double gameTime = 0)
        {
            Assert.IsTrue(_clock.TryRestore(ClockSamples.Save(timeOfDay, 1, gameTime), new LoadReport()));
            Assert.IsEmpty(_log.Warnings);
        }

        private void TickFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _clock.Tick(Frame);
            }
        }

        private void AssertEvents(params string[] expected) => CollectionAssert.AreEqual(expected, _events);
    }
}
