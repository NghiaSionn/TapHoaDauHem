using System;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>Shop photo story 001: when a photo is taken and what is written on it.</summary>
    public class PhotoMomentTests
    {
        private GameClock _clock;
        private Speech _speech;
        private PhotoMoment _moment;

        [SetUp]
        public void SetUp()
        {
            _clock = new GameClock(new FakeTuned<ClockTuning>(ClockSamples.Tuning()), new JsonUtilityJson(), new FakeLog());
            _speech = new Speech();
            _moment = new PhotoMoment(
                _clock, _speech, new PanelRig().Catalog, id => id == "reg_co_ba" ? "Cô Ba" : id == "reg_ong_sau" ? "Ông Sáu" : null);
        }

        // AC-PHO-01
        [Test]
        public void TryTake_NightStarts_IsTimeOnce()
        {
            Load(149.9, dayCount: 12);
            Assert.IsFalse(_moment.TryTake(out _));

            Run(0.2f);

            Assert.IsTrue(_moment.TryTake(out PhotoNote note));
            Assert.AreEqual(12, note.Day);
            Assert.IsNull(note.Line);
            Assert.IsFalse(_moment.TryTake(out _));
        }

        // AC-PHO-02
        [Test]
        public void TryTake_LoadedAtNight_WaitsForTheNextNight()
        {
            Load(160, dayCount: 3);
            Run(80f);
            Assert.IsFalse(_moment.TryTake(out _));

            Run(160f);

            Assert.IsTrue(_moment.TryTake(out PhotoNote note));
            Assert.AreEqual(4, note.Day);
        }

        // AC-PHO-05
        [Test]
        public void TryTake_SomebodySpokeAboutDecor_KeepsThatLineForOnePhoto()
        {
            Load(149.9);
            _speech.Say("reg_co_ba", PanelRig.Lantern, "Đèn lồng đẹp như đêm rằm.");
            _speech.Say("reg_ong_sau", PanelRig.Noodle, "Cho tui hai gói mì.");
            Run(0.2f);

            Assert.IsTrue(_moment.TryTake(out PhotoNote note));
            Assert.AreEqual("Đèn lồng đẹp như đêm rằm.", note.Line);
            Assert.AreEqual("Cô Ba", note.Speaker);

            Run(241f);
            Assert.IsTrue(_moment.TryTake(out note));
            Assert.IsNull(note.Line);
            Assert.IsNull(note.Speaker);
        }

        [Test]
        public void TryTake_SpeakerHasNoName_LeavesTheMiddleEmpty()
        {
            Load(149.9);
            _speech.Say("fun_lion", PanelRig.Lantern, "Tùng cheng!");
            Run(0.2f);

            Assert.IsTrue(_moment.TryTake(out PhotoNote note));
            Assert.IsNull(note.Line);
        }

        private void Load(double timeOfDay, int dayCount = 1)
        {
            Assert.IsTrue(_clock.TryRestore(ClockSamples.Save(timeOfDay, dayCount), new LoadReport()));
            _clock.AnnounceLoaded();
        }

        private void Run(float seconds)
        {
            for (float passed = 0f; passed < seconds; passed += 0.1f) _clock.Tick(0.1f);
        }

        private sealed class Speech : ISpeechBubble
        {
            public event Action<SaidInfo> Said;

            public bool IsShown => true;

            public int CustomerId => 1;

            public string Text { get; private set; }

            public double StartedAt => 0;

            public double EndsAt => 0;

            public void Say(string guest, string topic, string text)
            {
                Text = text;
                Said?.Invoke(new SaidInfo(1, guest, topic, 0));
            }
        }
    }
}
