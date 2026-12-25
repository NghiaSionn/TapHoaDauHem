using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>Alley life: who rides past and when. design/quick-specs/alley-life.md.</summary>
    public class AlleyTrafficTests
    {
        private const float Road = 30f;

        private readonly ScriptedRandom _random = new ScriptedRandom();
        private GameClock _clock;

        [SetUp]
        public void SetUp()
        {
            _random.Value = 0.5f;
            _random.Picks.Clear();
            _clock = new GameClock(new FakeTuned<ClockTuning>(ClockSamples.Tuning()), new JsonUtilityJson(), new FakeLog());
        }

        // AC-ALY-01
        [Test]
        public void Tick_AfterTheGap_OneRiderCrossesAtItsOwnSpeed()
        {
            _random.Picks.Enqueue(1);
            _random.Picks.Enqueue(1);
            AlleyTraffic traffic = NewTraffic();
            Run(traffic, 14.4);
            Assert.AreEqual(PasserKind.None, traffic.Kind);

            Run(traffic, 0.2);
            Assert.AreEqual(PasserKind.Crates, traffic.Kind);
            Assert.IsTrue(traffic.IsRightward);
            float before = traffic.Distance;
            Run(traffic, 2);
            Assert.AreEqual(2f * 3f, traffic.Distance - before, 0.01f);

            Run(traffic, 8.2);
            Assert.AreEqual(PasserKind.None, traffic.Kind);
        }

        [Test]
        public void Tick_ALongTime_NeverTheSameTwiceAndNoFlowersAtNight()
        {
            var random = new SeededRandom(7);
            var traffic = new AlleyTraffic(
                _clock, random, new FakeTuned<AlleyTuning>(Tuning()), new FakeTuned<CustomerTuning>(Customers()), Road);
            var seen = new HashSet<PasserKind>();
            PasserKind last = PasserKind.None;
            PasserKind now = PasserKind.None;
            for (int i = 0; i < 24000; i++)
            {
                _clock.Tick(0.1f);
                traffic.Tick();
                if (traffic.Kind == now) continue;

                now = traffic.Kind;
                if (now == PasserKind.None) continue;

                Assert.AreNotEqual(last, now);
                Assert.IsFalse(now == PasserKind.Flowers && _clock.Phase == DayPhase.Night);
                last = now;
                seen.Add(now);
            }

            Assert.AreEqual(3, seen.Count);
        }

        // AC-ALY-02
        [Test]
        public void Tick_WhileTheClockStands_TheRiderStands()
        {
            AlleyTraffic traffic = NewTraffic();
            Run(traffic, 16);
            Assert.AreNotEqual(PasserKind.None, traffic.Kind);
            float before = traffic.Distance;

            _clock.AddPause(PauseReason.Decor);
            Run(traffic, 60);

            Assert.AreEqual(before, traffic.Distance);
        }

        [Test]
        public void Check_NumbersOutsideTheSafeRange_Warn()
        {
            var problems = new List<DataProblem>();
            AlleyTuning.Check(new AlleyTuning(4f, 61f, 1f, 6f, 3f), "test", problems);

            Assert.AreEqual(5, problems.Count);
        }

        [Test]
        public void Read_NewAsset_HasTheNumbersOfTheSpecWithoutProblems()
        {
            var asset = ScriptableObject.CreateInstance<AlleyTuningAsset>();
            var problems = new List<DataProblem>();
            asset.Check(problems);
            AlleyTuning tuning = asset.Read();
            Object.DestroyImmediate(asset);

            Assert.IsEmpty(problems);
            Assert.AreEqual(9f, tuning.GapMin);
            Assert.AreEqual(20f, tuning.GapMax);
            Assert.AreEqual(1.9f, tuning.SpeedOf(PasserKind.Flowers));
            Assert.AreEqual(3.4f, tuning.SpeedOf(PasserKind.Crates));
            Assert.AreEqual(1.6f, tuning.SpeedOf(PasserKind.Cyclo));
            Assert.AreEqual(0f, tuning.SpeedOf(PasserKind.None));
        }

        private static AlleyTuning Tuning() => new AlleyTuning(9f, 20f, 2f, 3f, 1.5f);

        private static CustomerTuning Customers()
        {
            var asset = ScriptableObject.CreateInstance<CustomerTuningAsset>();
            CustomerTuning tuning = asset.Read();
            Object.DestroyImmediate(asset);
            return tuning;
        }

        private AlleyTraffic NewTraffic() => new AlleyTraffic(
            _clock, _random, new FakeTuned<AlleyTuning>(Tuning()), new FakeTuned<CustomerTuning>(Customers()), Road);

        private void Run(AlleyTraffic traffic, double seconds)
        {
            for (int i = 0; i < seconds * 20 - 0.5; i++)
            {
                _clock.Tick(0.05f);
                traffic.Tick();
            }
        }
    }
}
