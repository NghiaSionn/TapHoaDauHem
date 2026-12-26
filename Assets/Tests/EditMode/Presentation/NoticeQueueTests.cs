using NUnit.Framework;
using TapHoa.Logic.Presentation;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>The short lines at the top of the screen. design/gdd/camera-hud.md, H5.</summary>
    public class NoticeQueueTests
    {
        private NoticeQueue _notices;
        private double _now;
        private int _shown;

        [SetUp]
        public void SetUp()
        {
            _notices = new NoticeQueue(HudRig.Tuning());
            _notices.Shown += () => _shown++;
            _now = 50d;
            _shown = 0;
        }

        // AC-HUD-06.
        [Test]
        public void Tick_TwoLinesAndOneAgain_ShowsEachForSixSeconds()
        {
            _notices.Show(NoticeId.SaveBroken);
            _notices.Show(NoticeId.SaveFromNewerVersion);
            _notices.Show(NoticeId.SaveBroken);
            Tick(0d);
            AssertShown(NoticeId.SaveBroken);
            _notices.Show(NoticeId.SaveBroken);
            Tick(5.9d);
            AssertShown(NoticeId.SaveBroken);

            Tick(0.2d);
            AssertShown(NoticeId.SaveFromNewerVersion);
            Tick(5.9d);
            AssertShown(NoticeId.SaveFromNewerVersion);

            Tick(0.2d);
            AssertNothing();
            Assert.AreEqual(2, _shown);
        }

        [Test]
        public void Show_AfterTheLineIsGone_ShowsItAgain()
        {
            _notices.Show(NoticeId.SaveBroken);
            Tick(0d);
            Tick(6.1d);
            AssertNothing();

            _notices.Show(NoticeId.SaveBroken);
            Tick(0d);
            AssertShown(NoticeId.SaveBroken);
        }

        // AC-HUD-19.
        [Test]
        public void Tick_CoveredAfterTwoSeconds_ComesBackForTheFullTime()
        {
            _notices.Show(NoticeId.SaveBroken);
            _notices.Show(NoticeId.SaveFromNewerVersion);
            Tick(0d);
            Tick(2d);
            Tick(0.1d, false);
            AssertNothing();
            Tick(30d, false);
            AssertNothing();
            Assert.AreEqual(1, _shown);

            Tick(0.1d);
            AssertShown(NoticeId.SaveBroken);
            Assert.AreEqual(2, _shown);
            Tick(5.9d);
            AssertShown(NoticeId.SaveBroken);
            Tick(0.2d);
            AssertShown(NoticeId.SaveFromNewerVersion);
        }

        // AC-HUD-15: the time runs from the moment it appears.
        [Test]
        public void Tick_SentWhileLoading_WaitsAndKeepsItsTime()
        {
            _notices.Show(NoticeId.SaveBroken);
            Tick(20d, false);
            AssertNothing();
            Assert.AreEqual(0, _shown);

            Tick(0d);
            Assert.IsTrue(_notices.TryGetCurrent(out _, out double shownAt));
            Assert.AreEqual(_now, shownAt);
            Tick(5.9d);
            AssertShown(NoticeId.SaveBroken);
        }

        // AC-HUD-14.
        [Test]
        public void Dismiss_ShowsTheNextOne()
        {
            _notices.Show(NoticeId.SaveBroken);
            _notices.Show(NoticeId.SaveFromNewerVersion);
            _notices.Dismiss();
            Tick(0d);
            AssertShown(NoticeId.SaveBroken);

            _notices.Dismiss();
            AssertNothing();
            Tick(0d);
            AssertShown(NoticeId.SaveFromNewerVersion);
            _notices.Dismiss();
            Tick(0d);
            AssertNothing();
        }

        [Test]
        public void Tick_CoveredInTheFrameItsTimeEnds_DoesNotComeBack()
        {
            _notices.Show(NoticeId.SaveBroken);
            Tick(0d);
            Tick(6d, false);
            Tick(1d);
            AssertNothing();
        }

        // design/gdd/thief.md, rule 8.
        [Test]
        public void ShowNow_AnotherLineIsShown_CoversItAndLetsItComeBack()
        {
            _notices.Show(NoticeId.NewGoods);
            Tick(0d);
            _notices.ShowNow(NoticeId.ThiefCame);
            Tick(1d);
            AssertShown(NoticeId.ThiefCame);
            _notices.ShowNow(NoticeId.ThiefCaught, NoticeId.ThiefCame);
            Tick(1d);
            AssertShown(NoticeId.ThiefCaught);

            Tick(6d);
            AssertShown(NoticeId.NewGoods);
            Tick(6d);
            AssertNothing();
        }

        [Test]
        public void ShowNow_TheLineIsShownAlready_KeepsItsTime()
        {
            _notices.ShowNow(NoticeId.ThiefCame);
            Tick(0d);
            Tick(4d);
            _notices.ShowNow(NoticeId.ThiefCame);
            Tick(2d);
            AssertNothing();
        }

        private void Tick(double seconds, bool canShow = true)
        {
            _now += seconds;
            _notices.Tick(canShow, _now);
        }

        private void AssertShown(NoticeId expected)
        {
            Assert.IsTrue(_notices.TryGetCurrent(out NoticeId id, out _));
            Assert.AreEqual(expected, id);
        }

        private void AssertNothing() => Assert.IsFalse(_notices.TryGetCurrent(out _, out _));
    }
}
