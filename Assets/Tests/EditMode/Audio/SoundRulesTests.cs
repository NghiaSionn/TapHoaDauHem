using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Audio
{
    /// <summary>Which sound each event makes, how it is played and who gives way. design/gdd/asmr-audio.md.</summary>
    public class SoundRulesTests
    {
        private const float Spread = 1.5f;

        private readonly List<SoundCall> _calls = new List<SoundCall>();
        private SoundRouter _router;
        private SoundMaterial _material;

        [SetUp]
        public void SetUp()
        {
            _calls.Clear();
            _material = SoundMaterial.Can;
            _router = new SoundRouter(
                AudioRig.Tuning(), AudioRig.Tuned<CheckoutTuningAsset, CheckoutTuning>(), id => _material);
        }

        // AC-AUD-01.
        [Test]
        public void ItemFlew_TwelveInARow_GoesUpTheScaleAndStaysOnTop()
        {
            for (int i = 0; i < 12; i++) _router.ItemFlew("good_candy", 0.15 * i, _calls);

            SoundCall[] notes = _calls.Where(call => call.Id == SoundId.ItemFlew).ToArray();
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 7, 7, 7, 7 }, notes.Select(call => call.ScaleStep));
            float[] semitones = notes.Take(8).Select(call => 12f * MathF.Log(PentatonicPitch.Ratio(call.ScaleStep), 2f)).ToArray();
            Assert.That(semitones, Is.EqualTo(new[] { 0f, 2f, 4f, 7f, 9f, 12f, 14f, 16f }).Within(0.001f));
        }

        // AC-AUD-02 and the edge of run_gap.
        [TestCase(0.5, 1)]
        [TestCase(0.6, 0)]
        public void ItemFlew_AfterABreak_StartsAgainOnlyWhenItWasLong(double gap, int expected)
        {
            _router.ItemFlew("good_candy", 1.0, _calls);
            _calls.Clear();
            _router.ItemFlew("good_candy", 1.0 + gap, _calls);

            Assert.AreEqual(expected, _calls[0].ScaleStep);
        }

        // design/gdd/asmr-audio.md: a pack opens with three soft notes that go up.
        [Test]
        public void PackOpened_PlaysThreeNotesUpward()
        {
            _router.PackOpened(_calls);

            Assert.IsTrue(_calls.All(call => call.Id == SoundId.PackOpened));
            CollectionAssert.AreEqual(new[] { 0, 4, 7 }, _calls.Select(call => call.ScaleStep));
            Assert.That(_calls.Select(call => call.Delay), Is.EqualTo(new[] { 0f, 0.12f, 0.24f }).Within(0.001f));
        }

        // AC-AUD-21 and rule 10.
        [TestCase(SoundMaterial.None, SoundId.MaterialWrapper)]
        [TestCase(SoundMaterial.Wrapper, SoundId.MaterialWrapper)]
        [TestCase(SoundMaterial.Can, SoundId.MaterialCan)]
        [TestCase(SoundMaterial.SnackBag, SoundId.MaterialSnackBag)]
        [TestCase(SoundMaterial.Candy, SoundId.MaterialCandy)]
        public void Goods_OfEachMaterial_HaveItsSoundAndACustomerTakesThemSofter(SoundMaterial material, SoundId sound)
        {
            _material = material;
            _router.ItemFlew("good", 0.0, _calls);
            Assert.AreEqual($"ItemFlew:0:0:0, {sound}:0:0:0", AudioRig.Text(_calls));

            _calls.Clear();
            _router.ItemTaken("good", _calls);
            Assert.AreEqual($"{sound}:0:-6:0", AudioRig.Text(_calls));
        }

        // AC-AUD-03.
        [Test]
        public void Paid_EachStreak_ClimbsFiveStepsAndTheCoinsFollow()
        {
            for (int streak = 1; streak <= 6; streak++) _router.Paid(streak, _calls);

            SoundCall[] bells = _calls.Where(call => call.Id == SoundId.Paid).ToArray();
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 4 }, bells.Select(call => call.ScaleStep));
            Assert.AreEqual("Paid:0:0:0, TillCoins:0:0:0.12", AudioRig.Text(_calls.Take(2)));
        }

        // AC-AUD-22 and AC-AUD-08.
        [Test]
        public void BalanceChanged_EachReason_OnlyARefundSounds()
        {
            foreach (MoneyReason reason in Enum.GetValues(typeof(MoneyReason)))
            {
                _calls.Clear();
                _router.BalanceChanged(new MoneyChange(10, 20, reason), _calls);
                Assert.AreEqual(
                    reason == MoneyReason.Refund ? "Coin:0:0:0" : "", AudioRig.Text(_calls), reason.ToString());
            }
        }

        // AC-AUD-24.
        [TestCase(DayPhase.Night, DayPhase.Morning, false, "Rooster:0:0:0")]
        [TestCase(DayPhase.Afternoon, DayPhase.Night, false, "LightsOn:0:0:0")]
        [TestCase(DayPhase.Morning, DayPhase.Afternoon, false, "")]
        [TestCase(DayPhase.Night, DayPhase.Morning, true, "")]
        [TestCase(DayPhase.Afternoon, DayPhase.Night, true, "")]
        public void PhaseChanged_EachTurn_OnlyDawnAndNightfallSound(
            DayPhase from, DayPhase to, bool instant, string expected)
        {
            _router.PhaseChanged(new PhaseChange(from, to, instant), _calls);

            Assert.AreEqual(expected, AudioRig.Text(_calls));
        }

        [TestCase(SpotKind.Counter, false, 1)]
        [TestCase(SpotKind.Computer, false, 1)]
        [TestCase(SpotKind.Delivery, false, 1)]
        [TestCase(SpotKind.Shelf, false, 0)]
        [TestCase(SpotKind.Counter, true, 0)]
        public void SpotEntered_OnlyAWalkIntoARing_Sounds(SpotKind kind, bool wasLocked, int expected)
        {
            _router.SpotEntered(kind, wasLocked, _calls);

            Assert.AreEqual(expected, _calls.Count(call => call.Id == SoundId.RingEntered));
        }

        [Test]
        public void Courier_ComesAndLeaves_SoundsAtBothMoments()
        {
            _router.CourierArriving(new DeliveryTrip(10.0, 12.0, 1), _calls);
            Assert.AreEqual("BikeArrives:0:0:0", AudioRig.Text(_calls));

            _calls.Clear();
            _router.Tick(11.99, _calls);
            Assert.IsEmpty(_calls);
            _router.Tick(12.0, _calls);
            _router.Tick(12.1, _calls);
            Assert.AreEqual("BikeLeaves:0:0:0", AudioRig.Text(_calls));
        }

        [Test]
        public void Courier_LeftWhileTheGameWasAway_IsNotHeard()
        {
            _router.CourierArriving(new DeliveryTrip(10.0, 12.0, 1), _calls);
            _calls.Clear();
            _router.Tick(500.0, _calls);
            _router.Tick(500.1, _calls);

            Assert.IsEmpty(_calls);
        }

        [Test]
        public void OtherEvents_HaveTheirNoteAndLevel()
        {
            _router.BoxDropped(_calls);
            _router.ItemScanned(false, _calls);
            _router.Rotated(false, _calls);
            _router.Rotated(true, _calls);
            _router.GuideStepDone(_calls);

            Assert.AreEqual(
                "BoxLanded:0:-6:0, Scan:3:0:0, DecorRotated:0:0:0, Rejected:0:0:0, GuideStepDone:2:0:0",
                AudioRig.Text(_calls));
        }

        [TestCase(0.4f, 0.9f, true, false)]
        [TestCase(0.9f, 1.05f, true, true)]
        [TestCase(0.9f, 1.05f, false, false)]
        [TestCase(2.9f, 0f, true, false)]
        public void CustomerStep_IsWhereTheBodyIsOnTheGround(float before, float now, bool isMoving, bool expected) =>
            Assert.AreEqual(expected, CustomerSteps.IsStep(before, now, isMoving));

        // AC-AUD-04.
        [TestCase(2)]
        [TestCase(4)]
        public void Pick_ManyTimes_NeverRepeatsAVariantAndUsesAll(int variants)
        {
            var picker = Picker(new SeededRandom(3), AudioRig.Def(false, variants));
            var picks = Enumerable.Range(0, 200).Select(_ => picker.Pick(new SoundCall((SoundId)1)).Variant).ToArray();

            Assert.IsFalse(picks.Skip(1).Where((pick, i) => pick == picks[i]).Any());
            Assert.AreEqual(variants, picks.Distinct().Count());
        }

        // Rule 9.
        [TestCase(0f, 0.97f, -2f * Spread)]
        [TestCase(0.5f, 1f, -Spread)]
        [TestCase(1f, 1.03f, 0f)]
        public void Pick_NoNote_SpreadsPitchAndLevel(float random, float pitch, float level)
        {
            SoundPick pick = Picker(new ScriptedRandom { Value = random }, AudioRig.Def(false, 1))
                .Pick(new SoundCall((SoundId)1));

            Assert.AreEqual(pitch, pick.Pitch, 0.0001f);
            Assert.AreEqual(Decibels.ToGain(level), pick.Volume, 0.0001f);
        }

        [Test]
        public void Pick_ANote_KeepsItsPitchAndOnlyTheLevelSpreads()
        {
            SoundPick pick = Picker(new ScriptedRandom { Value = 0f }, AudioRig.Def(true, 1, -3f))
                .Pick(new SoundCall((SoundId)1, 3, -6f));

            Assert.AreEqual(1.4983f, pick.Pitch, 0.0001f);
            Assert.AreEqual(Decibels.ToGain(-3f - 6f - 2f * Spread), pick.Volume, 0.0001f);
        }

        // AC-AUD-20.
        [Test]
        public void Claim_TheFifthCopy_TakesThePlaceOfTheOldest()
        {
            var table = new VoiceTable(24);
            int[] voices = Enumerable.Range(0, 5).Select(_ => Claim(table, SoundId.BoxLanded, SoundPriority.Sfx, 0.0)).ToArray();

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 0 }, voices);
            Assert.AreEqual(4, Playing(table).Count());
        }

        // AC-AUD-07.
        [Test]
        public void Claim_ThirtyInOneFrame_KeepsTheUiAndCutsTheAlleyFirst()
        {
            var table = new VoiceTable(24);
            Claim(table, SoundId.AlleyDog, SoundPriority.AlleyOneShot, 0.0);
            Claim(table, SoundId.CustomerStep, SoundPriority.CustomerStep, 0.0);
            for (int i = 0; i < 22; i++) Claim(table, (SoundId)(100 + i / 4), SoundPriority.Sfx, 0.0);
            Assert.AreEqual(24, Playing(table).Count());

            Assert.AreEqual(0, Claim(table, SoundId.Press, SoundPriority.Ui, 0.0));
            CollectionAssert.DoesNotContain(Playing(table), SoundId.AlleyDog);
            Assert.AreEqual(1, Claim(table, SoundId.Bought, SoundPriority.Ui, 0.0));
            for (int i = 0; i < 4; i++) Claim(table, SoundId.Coin, SoundPriority.Ui, 0.0);
            Assert.AreEqual(24, Playing(table).Count());
            Assert.AreEqual(6, Playing(table).Count(id => (int)id < 100));
        }

        [Test]
        public void Claim_AllVoicesMoreImportant_IsRefused()
        {
            var table = new VoiceTable(2);
            Claim(table, SoundId.Press, SoundPriority.Ui, 0.0);
            Claim(table, SoundId.Coin, SoundPriority.Ui, 0.0);

            Assert.AreEqual(-1, Claim(table, SoundId.CustomerStep, SoundPriority.CustomerStep, 0.0));
            Assert.AreEqual(0, Claim(table, SoundId.Notice, SoundPriority.Ui, 0.0));
        }

        // Coins that wait for their time must not be taken for a sound that is over.
        [Test]
        public void Claim_SoundThatWaits_KeepsItsVoiceUntilItHasPlayed()
        {
            var table = new VoiceTable(1);
            Assert.IsTrue(table.TryClaim(SoundId.TillCoins, SoundPriority.Ui, 4, 0.0, 0.12, 0.5f, out _));

            Assert.AreEqual(-1, Claim(table, SoundId.Scan, SoundPriority.Sfx, 0.66));
            Assert.AreEqual(0, Claim(table, SoundId.Scan, SoundPriority.Sfx, 0.68));
            table.Clear();
            Assert.IsEmpty(Playing(table));
        }

        private static SoundPicker Picker(IRandom random, SoundDef def) =>
            new SoundPicker(new[] { null, def }, random, AudioRig.Tuning());

        private static int Claim(VoiceTable table, SoundId id, SoundPriority priority, double now) =>
            table.TryClaim(id, priority, 4, now, now, 1f, out int voice) ? voice : -1;

        private static IEnumerable<SoundId> Playing(VoiceTable table) =>
            Enumerable.Range(0, table.Count).Select(table.Get).Where(id => id != SoundId.None);
    }
}
