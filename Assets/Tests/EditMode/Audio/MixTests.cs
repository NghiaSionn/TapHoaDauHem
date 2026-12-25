using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Audio
{
    /// <summary>Levels, crossfades, bars and the sounds of the alley. design/gdd/asmr-audio.md, rules 1, 2, 11 to 14.</summary>
    public class MixTests
    {
        private const float Near = 0.01f;
        private const double Bar = 3.0;

        private static readonly SoundGroup[] Groups = (SoundGroup[])Enum.GetValues(typeof(SoundGroup));

        private MixLevels _levels;

        [SetUp]
        public void SetUp() => _levels = Levels(1f, 1f);

        [Test]
        public void Levels_WhilePlaying_AreThoseOfTheGdd()
        {
            Tick(new MixFlags(false, false, 1f, 1f), 0.1f);

            AssertLevels(0f, -4f, -14f, -18f);
        }

        // AC-AUD-19.
        [Test]
        public void Panel_OpensAndCloses_MovesOnlyTheAlleyInAFifthOfASecond()
        {
            var open = new MixFlags(true, false, 1f, 1f);
            Tick(new MixFlags(false, false, 1f, 1f), 0.1f);
            Tick(open, 0.1f);
            AssertLevels(0f, -4f, -15.5f, -18f);
            Tick(open, 0.1f);
            AssertLevels(0f, -4f, -17f, -18f);
            Tick(new MixFlags(false, false, 1f, 1f), 0.2f);
            AssertLevels(0f, -4f, -14f, -18f);
        }

        // AC-AUD-09.
        [Test]
        public void Decorating_LowersTheAlleyAndTheMusicInHalfASecond()
        {
            var decorating = new MixFlags(false, true, 1f, 1f);
            Tick(decorating, 0.25f);
            AssertLevels(0f, -4f, -17f, -19.5f);
            Tick(decorating, 0.25f);
            AssertLevels(0f, -4f, -20f, -21f);
        }

        // AC-AUD-18.
        [Test]
        public void Switches_FadeTheirOwnGroupsInAThirdOfASecond()
        {
            Tick(new MixFlags(false, false, 1f, 1f), 0.1f);
            var noMusic = new MixFlags(false, false, 0f, 1f);
            Tick(noMusic, 0.15f);
            AssertLevels(0f, -4f, -14f, -18f - 6.02f);
            Assert.IsFalse(_levels.IsMuted(SoundGroup.Music));
            Tick(noMusic, 0.151f);
            AssertLevels(0f, -4f, -14f, -80f);
            Assert.IsTrue(_levels.IsMuted(SoundGroup.Music));

            var onlyMusic = new MixFlags(false, false, 1f, 0f);
            Tick(onlyMusic, 0.15f);
            AssertLevels(-6.02f, -10.02f, -20.02f, -24.02f);
            Tick(onlyMusic, 0.151f);
            AssertLevels(-80f, -80f, -80f, -18f);
            CollectionAssert.AreEqual(new[] { true, true, true, false }, Groups.Select(_levels.IsMuted));
            Tick(new MixFlags(false, false, 1f, 1f), 0.15f);
            AssertLevels(-6.02f, -10.02f, -20.02f, -18f);
        }

        [Test]
        public void Switches_OffAtTheStart_StayOffWithoutAFade()
        {
            _levels = Levels(0f, 1f);

            Assert.IsTrue(_levels.IsMuted(SoundGroup.Music));
            Assert.IsFalse(_levels.IsMuted(SoundGroup.Sfx));
        }

        // AC-SET-02: half way on the slider is a quarter of the gain.
        [Test]
        public void Gains_BetweenOffAndFull_LowerTheirOwnGroups()
        {
            Tick(new MixFlags(false, false, 0.25f, 1f), 1f);
            AssertLevels(0f, -4f, -14f, -18f - 12.04f);
            Tick(new MixFlags(false, false, 1f, 0.25f), 1f);
            AssertLevels(-12.04f, -4f - 12.04f, -14f - 12.04f, -18f);
        }

        // AC-AUD-10.
        [Test]
        public void FadeIn_LetsOnlyTheAlleyAndTheMusicComeIn()
        {
            var playing = new MixFlags(false, false, 1f, 1f);
            _levels.StartFadeIn(0.5f);
            AssertLevels(0f, -4f, -80f, -80f);
            Tick(playing, 0.25f);
            AssertLevels(0f, -4f, -20.02f, -24.02f);
            Tick(playing, 0.25f);
            AssertLevels(0f, -4f, -14f, -18f);
        }

        // AC-AUD-05.
        [TestCase(0f, 1f, 0f)]
        [TestCase(0.25f, 0.9239f, 0.3827f)]
        [TestCase(0.5f, 0.7071f, 0.7071f)]
        [TestCase(1f, 0f, 1f)]
        public void CrossFade_KeepsThePower(float w, float oldGain, float newGain)
        {
            CrossFade.Gains(w, out float old, out float next);

            Assert.AreEqual(oldGain, old, 0.0001f);
            Assert.AreEqual(newGain, next, 0.0001f);
            Assert.AreEqual(1f, old * old + next * next, 0.0001f);
        }

        // AC-AUD-23.
        [TestCase(4.0, 6.0)]
        [TestCase(5.79, 6.0)]
        [TestCase(5.8, 6.0)]
        [TestCase(5.81, 9.0)]
        [TestCase(6.0, 9.0)]
        public void NextBar_IsTheFirstThatLeavesTimeToOpenTheFile(double now, double expected) =>
            Assert.AreEqual(expected, MusicBars.NextBar(0.0, Bar, now, 0.2), 1e-6);

        [Test]
        public void NextBar_AfterTenThousandBars_IsStillExact()
        {
            const double Started = 1234.5678;
            for (int i = 1; i <= 10000; i++)
            {
                double at = MusicBars.NextBar(Started, 3.2, Started + 3.2 * i - 0.2, 0.2);
                Assert.AreEqual(Started + 3.2 * i, at, 1e-6);
            }
        }

        [Test]
        public void Music_TurnOfTheDay_WaitsForTheBarAndThenFades()
        {
            var plan = new LayerPlan();
            plan.Rebuild(DayPhase.Morning, 1f, 0.0);
            int old = plan[0].IsOn ? 0 : 1;
            int next = 1 - old;
            Assert.AreEqual(0.2, plan[old].StartsAt, 1e-9);
            Assert.AreEqual(1f, plan[old].Gain);
            Assert.IsFalse(plan[next].IsOn);

            plan.TurnTo(DayPhase.Afternoon, 4.0, Bar);
            Assert.AreEqual(6.2, plan[next].StartsAt, 1e-9);
            plan.Tick(0.2f, 5.0);
            Assert.AreEqual(1f, plan[old].Gain, "It keeps its volume until the bar");
            plan.Tick(0.5f, 6.2);
            Assert.AreEqual(0.7071f, plan[old].Gain, 0.0001f);
            Assert.AreEqual(0.7071f, plan[next].Gain, 0.0001f);
            Assert.AreEqual(DayPhase.Afternoon, plan[next].Phase);
            plan.Tick(1f, 20.0);
            Assert.IsFalse(plan[old].IsOn);
            Assert.AreEqual(1f, plan[next].Gain);
        }

        [Test]
        public void Alley_TurnOfTheDay_StartsAtOnce()
        {
            var plan = new LayerPlan();
            plan.Rebuild(DayPhase.Afternoon, 1f, 0.0);
            plan.TurnTo(DayPhase.Night, 4.0);

            CollectionAssert.AreEquivalent(new[] { 0.2, 4.2 }, new[] { plan[0].StartsAt, plan[1].StartsAt });
        }

        // GDD, Edge Cases: the game is loaded in the middle of a turn.
        [Test]
        public void Rebuild_InTheMiddleOfATurn_StartsBothTogether()
        {
            var plan = new LayerPlan();
            plan.Rebuild(DayPhase.Morning, 0.25f, 10.0);

            LayerChannel[] channels = { plan[0], plan[1] };
            Assert.IsTrue(channels.All(channel => channel.IsOn && channel.StartsAt == 10.2));
            Assert.AreEqual(0.9239f, channels.Single(channel => channel.Phase == DayPhase.Night).Gain, 0.0001f);
            Assert.AreEqual(0.3827f, channels.Single(channel => channel.Phase == DayPhase.Morning).Gain, 0.0001f);
        }

        [Test]
        public void TurnTo_BeforeTheLastTurnIsOver_DropsTheOldestClip()
        {
            var plan = new LayerPlan();
            plan.Rebuild(DayPhase.Morning, 1f, 0.0);
            plan.TurnTo(DayPhase.Afternoon, 4.0, Bar);
            plan.Tick(0.5f, 7.0);
            plan.TurnTo(DayPhase.Night, 7.0, Bar);

            CollectionAssert.AreEquivalent(
                new[] { DayPhase.Afternoon, DayPhase.Night }, new[] { plan[0].Phase, plan[1].Phase });
        }

        // AC-AUD-11.
        [TestCase(DayPhase.Night, 20.4, 51.0)]
        [TestCase(DayPhase.Morning, 12.0, 30.0)]
        public void Alley_Gaps_AreLongerAtNight(DayPhase phase, double shortest, double longest)
        {
            AlleyPicker picker = Alley(new SeededRandom(11));
            double last = 0.0;
            var gaps = new List<double>();
            var ids = new List<SoundId>();
            for (double time = 0.0; gaps.Count < 40; time += 0.01)
            {
                if (!picker.TryNext(time, phase, out SoundId id, out float pan)) continue;

                gaps.Add(time - last);
                ids.Add(id);
                last = time;
                Assert.LessOrEqual(Math.Abs(pan), 0.6f);
            }

            Assert.GreaterOrEqual(gaps.Min(), shortest - Near);
            Assert.LessOrEqual(gaps.Max(), longest + 2 * Near);
            Assert.IsFalse(ids.Skip(1).Where((id, i) => id == ids[i]).Any(), "No sound twice in a row");
            Assert.AreEqual(phase == DayPhase.Night ? 3 : 2, ids.Distinct().Count());
        }

        [Test]
        public void Alley_WhileTheClockStands_IsSilent()
        {
            AlleyPicker picker = Alley(new ScriptedRandom { Value = 0f });

            Assert.IsFalse(Enumerable.Range(0, 1000).Any(_ => picker.TryNext(5.0, DayPhase.Morning, out SoundId _, out float _)));
            Assert.IsTrue(picker.TryNext(17.0, DayPhase.Morning, out _, out float pan));
            Assert.AreEqual(-0.6f, pan, 0.0001f);
        }

        private static AlleyPicker Alley(IRandom random) => new AlleyPicker(
            new[] { SoundId.AlleyBread, SoundId.AlleyBike },
            new[] { SoundId.AlleySweetSoup, SoundId.AlleyBell, SoundId.AlleyBike },
            new[] { SoundId.AlleyDog, SoundId.AlleyBuns, SoundId.AlleyBike }, random, AudioRig.Tuning(),
            AudioRig.Tuned<CustomerTuningAsset, CustomerTuning>());

        private static MixLevels Levels(float musicGain, float soundGain) => new MixLevels(
            AudioRig.Tuning(), AudioRig.Tuned<SharedTuningAsset, SharedTuning>(), musicGain, soundGain);

        private void Tick(in MixFlags flags, float seconds) => _levels.Tick(flags, seconds);

        private void AssertLevels(params float[] expected) =>
            Assert.That(Groups.Select(_levels.Db).ToArray(), Is.EqualTo(expected).Within(Near));
    }
}
