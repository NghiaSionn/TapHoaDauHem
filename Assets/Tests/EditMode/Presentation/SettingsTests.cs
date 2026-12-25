using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>Settings story 001: what the player can set, and the screen for it.</summary>
    public class SettingsTests
    {
        private readonly MemoryStore _store = new MemoryStore();

        [SetUp]
        public void SetUp() => _store.Numbers.Clear();

        // AC-SET-02
        [TestCase(0, 0f)]
        [TestCase(1, 0.01f)]
        [TestCase(5, 0.25f)]
        [TestCase(8, 0.64f)]
        [TestCase(10, 1f)]
        public void Gain_IsTheSquareOfTheShare(int step, float gain)
        {
            var settings = new Settings(_store);
            settings.SetMusic(step);
            settings.SetSound(step);

            Assert.AreEqual(gain, settings.MusicGain, 1e-5f);
            Assert.AreEqual(gain, settings.SoundGain, 1e-5f);
        }

        [Test]
        public void NewDevice_IsLoudAndMovesAndIsNotBig()
        {
            var settings = new Settings(_store);

            Assert.AreEqual(10, settings.MusicStep);
            Assert.AreEqual(10, settings.SoundStep);
            Assert.IsFalse(settings.IsCalm);
            Assert.IsFalse(settings.IsBig);
        }

        // AC-SET-03
        [Test]
        public void EveryChange_IsThereInTheNextGame()
        {
            var settings = new Settings(_store);
            settings.SetMusic(3);
            settings.SetSound(7);
            settings.ToggleCalm();
            settings.ToggleBig();

            var next = new Settings(_store);

            Assert.AreEqual(3, next.MusicStep);
            Assert.AreEqual(7, next.SoundStep);
            Assert.IsTrue(next.IsCalm);
            Assert.IsTrue(next.IsBig);
        }

        // AC-SET-04
        [Test]
        public void OldSwitchOff_StartsAtNothing_AndComesBackLoud()
        {
            _store.Numbers[Settings.OldMusicKey] = 0;
            _store.Numbers[Settings.OldSoundKey] = 1;
            var settings = new Settings(_store);
            Assert.AreEqual(0, settings.MusicStep);
            Assert.AreEqual(10, settings.SoundStep);

            settings.ToggleMusic();

            Assert.AreEqual(10, settings.MusicStep);
            Assert.AreEqual(10, new Settings(_store).MusicStep, "The new key counts from now on");
        }

        [Test]
        public void Toggle_GoesBackToWhereItWas()
        {
            var settings = new Settings(_store);
            settings.SetSound(4);
            settings.ToggleSound();
            Assert.AreEqual(0, settings.SoundStep);

            settings.ToggleSound();

            Assert.AreEqual(4, settings.SoundStep);
        }

        [Test]
        public void SetMusic_OutOfRangeOrTheSame_StaysInRangeAndSaysNothing()
        {
            var settings = new Settings(_store);
            int changes = 0;
            settings.Changed += () => changes++;

            settings.SetMusic(99);
            Assert.AreEqual(0, changes);
            settings.SetMusic(-5);

            Assert.AreEqual(0, settings.MusicStep);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void BrokenNumberOnTheDevice_CountsAsTheNearestStep()
        {
            _store.Numbers[Settings.MusicKey] = 500;
            _store.Numbers[Settings.SoundKey] = -3;

            var settings = new Settings(_store);

            Assert.AreEqual(10, settings.MusicStep);
            Assert.AreEqual(0, settings.SoundStep);
        }

        // AC-SET-06. 1080 pixels are never fewer than 360 dp, so 3 pixels are the most.
        [TestCase(320f, 1080f, 2.6f, true)]
        [TestCase(440f, 1080f, 3f, true)]
        [TestCase(470f, 1080f, 3f, false)]
        [TestCase(480f, 1080f, 3f, false)]
        [TestCase(0f, 1080f, 3f, false)]
        [TestCase(320f, 1536f, 2.6f, true)]
        public void BigInterface_IsAsBigAsTheScreenAllows(float dpi, float height, float pixels, bool isOffered)
        {
            Assert.AreEqual(pixels, ScreenScale.BigPixelsPerDp(dpi, height, 1.3f), 0.001f);
            Assert.AreEqual(isOffered, ScreenScale.HasRoomForBig(dpi, height, 1.3f));
        }

        // AC-SET-01
        [Test]
        public void Screen_Open_StopsTheClockUntilItCloses()
        {
            PanelRig rig = OpenPanel(out GameClock clock, out SettingsScreen screen);

            screen.Open();
            Assert.IsTrue(clock.HasPause(PauseReason.Settings));
            rig.Ring.Tick(10);
            Assert.IsTrue(rig.Panel.IsOpen, "The rings are locked, and the panel stays");
            screen.Close();
            rig.Ring.Tick(10);
            Assert.IsFalse(clock.HasPause(PauseReason.Settings));
            screen.Open();
            screen.GoBack();

            Assert.IsFalse(screen.IsOpen);
            Assert.IsFalse(clock.HasPause(PauseReason.Settings));
            Assert.IsTrue(rig.Panel.IsOpen);
        }

        [Test]
        public void Screen_WithoutThePanel_StaysClosed()
        {
            var rig = new PanelRig();
            var screen = new SettingsScreen(rig.Panel, NewClock(), rig.Time, rig.TierNumbers);

            screen.Open();

            Assert.IsFalse(screen.IsOpen);
        }

        // AC-SET-07: the way back from the question.
        [Test]
        public void Question_GoBack_KeepsTheShop()
        {
            OpenPanel(out _, out SettingsScreen screen);
            int covered = 0;
            screen.Covered += () => covered++;
            screen.Open();
            screen.AskStartOver();
            Assert.AreEqual(SettingsPage.AskStartOver, screen.Page);

            screen.GoBack();
            screen.Tick();

            Assert.AreEqual(SettingsPage.Settings, screen.Page);
            Assert.AreEqual(0, covered);
        }

        // Edge Cases: two taps count once.
        [Test]
        public void StartOver_CoversTheScreenAndThenSaysSoOnce()
        {
            PanelRig rig = OpenPanel(out _, out SettingsScreen screen);
            int covered = 0;
            screen.Covered += () => covered++;
            screen.Open();
            screen.StartOver();
            Assert.AreEqual(SettingsPage.Settings, screen.Page, "Nobody asked yet");
            screen.AskStartOver();
            screen.StartOver();
            rig.Time.RealTime += 0.3;
            screen.StartOver();
            screen.Close();
            screen.Tick();
            Assert.AreEqual(0.5f, screen.CoverAmount, 0.01f);
            Assert.AreEqual(0, covered);

            rig.Time.RealTime += 0.31;
            screen.Tick();
            screen.Tick();

            Assert.AreEqual(1, covered);
            Assert.AreEqual(1f, screen.CoverAmount);
        }

        // AC-SET-08
        [Test]
        public void StayHere_OpensTheCoverAgain()
        {
            PanelRig rig = OpenPanel(out _, out SettingsScreen screen);
            screen.Open();
            screen.AskStartOver();
            screen.StartOver();
            rig.Time.RealTime += 1;
            screen.Tick();

            screen.StayHere();

            Assert.AreEqual(0f, screen.CoverAmount);
            Assert.AreEqual(SettingsPage.Settings, screen.Page);
        }

        // AC-SET-05
        [Test]
        public void Calm_ThePanelIsThereAndGoneAtOnce()
        {
            var rig = new PanelRig();
            rig.Comfort.IsCalm = true;

            rig.Walk(toComputer: true);
            Assert.AreEqual(1f, rig.Panel.OpenAmount);
            rig.Tick(0);
            Assert.AreEqual(PanelState.Open, rig.Panel.State);
            rig.Panel.Close();

            Assert.AreEqual(0f, rig.Panel.OpenAmount);
        }

        private static PanelRig OpenPanel(out GameClock clock, out SettingsScreen screen)
        {
            var rig = new PanelRig();
            rig.Open();
            clock = rig.Ring.Clock;
            screen = new SettingsScreen(rig.Panel, clock, rig.Time, rig.TierNumbers);
            return rig;
        }

        private static GameClock NewClock() =>
            new GameClock(new FakeTuned<ClockTuning>(ClockSamples.Tuning()), new JsonUtilityJson(), new FakeLog());

        private sealed class MemoryStore : ISettingsStore
        {
            public Dictionary<string, int> Numbers { get; } = new Dictionary<string, int>();

            public int Read(string key, int fallback) => Numbers.TryGetValue(key, out int value) ? value : fallback;

            public void Write(string key, int value) => Numbers[key] = value;
        }
    }
}
