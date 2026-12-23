using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Clock
{
    /// <summary>AC-1 to AC-4 of day-night-clock story 003, with the JSON code of the game.</summary>
    public class GameClockSaveTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 23, 20, 0, 0, DateTimeKind.Utc);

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

        // Story 003, AC-1

        [Test]
        public void SaveSection_Clock_HasTheKeyAndOrderOfTheSaveFile()
        {
            Assert.AreEqual("clock", _clock.Key);
            Assert.AreEqual(20, _clock.LoadOrder);
            Assert.IsFalse(_clock.CanRestoreFromBackup);
        }

        [Test]
        public void CaptureThenTryRestore_AnotherClock_HasExactlyTheSameNumbers()
        {
            Load(130.125, dayCount: 3, gameTime: 100_000);
            for (int i = 0; i < 1000; i++) _clock.Tick(1f / 30f);
            var other = new GameClock(_tuning, new JsonUtilityJson(), _log);

            Assert.IsTrue(other.TryRestore(_clock.Capture(), new LoadReport()));

            // No tolerance: a rounded game time would move every order.
            Assert.IsTrue(_clock.GameTime.Equals(other.GameTime));
            Assert.IsTrue(_clock.TimeOfDay.Equals(other.TimeOfDay));
            Assert.AreEqual(3, other.DayCount);
            Assert.AreEqual(_clock.Phase, other.Phase);
            Assert.AreEqual(_clock.PhaseBlend, other.PhaseBlend);
            Assert.IsEmpty(_log.Warnings);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SetNewGameOrDamaged_LoadedClock_IsTheMorningOfDayOne(bool isNewGame)
        {
            Load(155, dayCount: 3, gameTime: 1000);

            if (isNewGame) _clock.SetNewGame();
            else _clock.SetDamaged();

            AssertState(gameTime: 0, timeOfDay: 0, dayCount: 1);
            Assert.AreEqual(DayPhase.Morning, _clock.Phase);
            Assert.AreEqual(1f, _clock.PhaseBlend);
            Assert.IsEmpty(_events);
        }

        // Story 003, AC-2

        [TestCase("-5", 235)]
        [TestCase("240", 0)]
        [TestCase("250.5", 10.5)]
        [TestCase("-1e-20", 0)]
        public void TryRestore_TimeOfDayOutOfRange_IsWrappedWithOneWarning(string timeOfDay, double expected)
        {
            Assert.IsTrue(Restore($"{{\"v\":1,\"game_time\":7,\"time_of_day\":{timeOfDay},\"day_count\":2}}"));

            AssertState(7, expected, 2);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        [TestCase("\"time_of_day\":50,\"day_count\":2", 0, 50, 2)]
        [TestCase("\"game_time\":7,\"day_count\":2", 7, 0, 2)]
        [TestCase("\"game_time\":7,\"time_of_day\":50", 7, 50, 1)]
        [TestCase("\"game_time\":-1,\"time_of_day\":50,\"day_count\":2", 0, 50, 2)]
        [TestCase("\"game_time\":7,\"time_of_day\":50,\"day_count\":0", 7, 50, 1)]
        [TestCase("\"game_time\":7,\"time_of_day\":50,\"day_count\":-3", 7, 50, 1)]
        public void TryRestore_OneNumberMissingOrBad_RepairsOnlyItWithOneWarning(
            string fields, double gameTime, double timeOfDay, int dayCount)
        {
            Load(155, dayCount: 9, gameTime: 1000);

            Assert.IsTrue(Restore($"{{\"v\":1,{fields}}}"));

            AssertState(gameTime, timeOfDay, dayCount);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        // JSON has no NaN, so a stand-in gives it.
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void TryRestore_NotANumber_BecomesZero(double bad)
        {
            var clock = new GameClock(_tuning, new BadNumberJson(bad), _log);

            Assert.IsTrue(clock.TryRestore("", new LoadReport()));

            Assert.AreEqual(0, clock.GameTime);
            Assert.AreEqual(0, clock.TimeOfDay);
            Assert.AreEqual(1f, clock.PhaseBlend);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("abc")]
        [TestCase("{\"v\":1,\"game_time\":5,\"time_")]
        [TestCase("{}")]
        [TestCase("{\"game_time\":5,\"time_of_day\":5,\"day_count\":5}")]
        [TestCase("{\"v\":2,\"game_time\":5,\"time_of_day\":5,\"day_count\":5}")]
        public void TryRestore_UnreadableOrUnknownVersion_ReturnsFalseAndChangesNothing(string json)
        {
            Load(155, dayCount: 3, gameTime: 1000);

            Assert.IsFalse(Restore(json));

            AssertState(1000, 155, 3);
        }

        // Story 003, AC-3

        [TestCase(7, 130, 3)]
        [TestCase(9.99, 130, 3)]
        [TestCase(10, 0, 4)]
        [TestCase(60, 0, 4)]
        [TestCase(60 * 24 * 30, 0, 4)]
        [TestCase(-60, 130, 3)]
        public void ApplyAbsence_Minutes_ResetsTheDayFromTenOn(double minutes, double timeOfDay, int dayCount)
        {
            Load(130, dayCount: 3, gameTime: 1000);

            _clock.ApplyAbsence(Now.AddMinutes(-minutes), Now);

            AssertState(1000, timeOfDay, dayCount);
        }

        [TestCase(4.99, 130, 3)]
        [TestCase(5, 0, 4)]
        public void ApplyAbsence_OtherLimit_UsesTheTuning(double minutes, double timeOfDay, int dayCount)
        {
            _tuning.Value = ClockSamples.Tuning(awayResetMinutes: 5f);
            Load(130, dayCount: 3);

            _clock.ApplyAbsence(Now.AddMinutes(-minutes), Now);

            AssertState(0, timeOfDay, dayCount);
        }

        [Test]
        public void ApplyAbsence_LongWhilePlaying_RaisesOneInstantMorningThenOneDay()
        {
            Load(130);
            _clock.AnnounceLoaded();
            _events.Clear();

            _clock.ApplyAbsence(Now.AddMinutes(-15), Now);

            AssertEvents("now Morning", "day");
            Assert.AreEqual(1f, _clock.PhaseBlend);
        }

        [Test]
        public void ApplyAbsence_LongDuringDawn_StillRaisesTheInstantMorning()
        {
            Load(230);
            _clock.AnnounceLoaded();
            _events.Clear();

            _clock.ApplyAbsence(Now.AddMinutes(-15), Now);

            AssertEvents("now Morning", "day");
        }

        [Test]
        public void ApplyAbsence_ShortWhilePlaying_RaisesNothing()
        {
            Load(130);
            _clock.AnnounceLoaded();
            _events.Clear();

            _clock.ApplyAbsence(Now.AddMinutes(-7), Now);

            Assert.IsEmpty(_events);
        }

        [Test]
        public void ApplyAbsence_LongWhileDecorating_ResetsTheDayAndStaysPaused()
        {
            Load(130, gameTime: 1000);
            _clock.AddPause(PauseReason.Decor);
            _clock.AddPause(PauseReason.Background);

            _clock.ApplyAbsence(Now.AddMinutes(-15), Now);
            _clock.RemovePause(PauseReason.Background);
            _clock.Tick(0.1f);

            Assert.IsTrue(_clock.IsPaused);
            AssertState(1000, 0, 2);
        }

        // Story 003, AC-4

        [Test]
        public void AnnounceLoaded_InTheMiddleOfDusk_KeepsTheBlendAndGoesOn()
        {
            var changes = new List<PhaseChange>();
            _clock.PhaseChanged += changes.Add;
            Load(155);

            _clock.ApplyAbsence(Now.AddMinutes(-7), Now);
            Assert.IsEmpty(_events);
            _clock.AnnounceLoaded();

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(DayPhase.Afternoon, changes[0].From);
            Assert.AreEqual(DayPhase.Night, changes[0].To);
            Assert.IsTrue(changes[0].Instant);
            Assert.AreEqual(0.25f, _clock.PhaseBlend);
            Assert.AreEqual(0.156f, Ease.Smooth(_clock.PhaseBlend), 0.001f);

            _clock.Tick(0.1f);
            Assert.AreEqual(0.255f, _clock.PhaseBlend, 1e-5f);
            AssertEvents("now Night");
        }

        [Test]
        public void AnnounceLoaded_NightHold_RaisesOneInstantNight()
        {
            Load(180);

            _clock.AnnounceLoaded();

            AssertEvents("now Night");
        }

        [Test]
        public void AnnounceLoaded_AfterALongAbsence_RaisesTheMorningThenTheDayOnce()
        {
            Load(130);
            _clock.ApplyAbsence(Now.AddMinutes(-60), Now);
            Assert.IsEmpty(_events);

            _clock.AnnounceLoaded();
            _clock.Tick(0.1f);

            AssertEvents("now Morning", "day");
        }

        [Test]
        public void AnnounceLoaded_NewGameAfterALongAbsence_RaisesNoNewDay()
        {
            Load(130);
            _clock.ApplyAbsence(Now.AddMinutes(-60), Now);

            _clock.SetNewGame();
            _clock.AnnounceLoaded();

            AssertEvents("now Morning");
        }

        // A day made shorter in the Inspector, with three different holds.
        [Test]
        public void TryRestore_TimePastAShorterDay_IsWrappedWithOneWarning()
        {
            _tuning.Value = ClockSamples.Tuning(morningHold: 40f, afternoonHold: 30f, nightHold: 60f, blendLength: 10f);

            Assert.IsTrue(Restore(ClockSamples.Save(200)));

            AssertState(0, 40, 1);
            Assert.AreEqual(DayPhase.Afternoon, _clock.Phase);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        private void Load(double timeOfDay, int dayCount = 1, double gameTime = 0)
        {
            Assert.IsTrue(Restore(ClockSamples.Save(timeOfDay, dayCount, gameTime)));
            Assert.IsEmpty(_log.Warnings);
        }

        private bool Restore(string json) => _clock.TryRestore(json, new LoadReport());

        private void AssertState(double gameTime, double timeOfDay, int dayCount)
        {
            Assert.AreEqual(gameTime, _clock.GameTime);
            Assert.AreEqual(timeOfDay, _clock.TimeOfDay, 1e-9);
            Assert.AreEqual(dayCount, _clock.DayCount);
        }

        private void AssertEvents(params string[] expected) => CollectionAssert.AreEqual(expected, _events);

        // Fills every double field with one number, and the version with 1.
        private sealed class BadNumberJson : IJson
        {
            private readonly double _number;

            public BadNumberJson(double number)
            {
                _number = number;
            }

            public string Write<T>(T value) => "";

            public bool TryRead<T>(string text, out T value)
            {
                value = Activator.CreateInstance<T>();
                foreach (System.Reflection.FieldInfo field in typeof(T).GetFields())
                {
                    if (field.FieldType == typeof(double)) field.SetValue(value, _number);
                    else field.SetValue(value, 1);
                }

                return true;
            }
        }
    }
}
