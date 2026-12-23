using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Save
{
    /// <summary>Save-load story 005, AC-1 and AC-3: how often the game may reload itself, and what else it does.</summary>
    public class ReloadLimiterTests
    {
        private FakeWallClock _wallClock;
        private FakeReloadTimes _times;
        private ReloadLimiter _limiter;

        [SetUp]
        public void SetUp()
        {
            _wallClock = new FakeWallClock();
            _times = new FakeReloadTimes();
            _limiter = new ReloadLimiter(_times, _wallClock);
        }

        [Test]
        public void TryBegin_ThirdTimeInFiveMinutes_IsRefused()
        {
            DateTime start = _wallClock.UtcNow;
            Assert.IsTrue(_limiter.TryBegin());
            _wallClock.UtcNow = start.AddMinutes(1);
            Assert.IsTrue(_limiter.TryBegin());
            _wallClock.UtcNow = start.AddMinutes(2);
            Assert.IsFalse(_limiter.TryBegin());
            _wallClock.UtcNow = start.AddMinutes(5).AddTicks(-1);
            Assert.IsFalse(_limiter.TryBegin());

            // The first one is five minutes old and does not count. The one at minute 1 still does.
            _wallClock.UtcNow = start.AddMinutes(5);
            Assert.IsTrue(_limiter.TryBegin());
            Assert.IsFalse(_limiter.TryBegin());
        }

        [Test]
        public void TryBegin_TimesInTheFuture_DoNotCount()
        {
            _limiter.TryBegin();
            _limiter.TryBegin();
            _wallClock.UtcNow = _wallClock.UtcNow.AddMinutes(-1);

            Assert.IsTrue(_limiter.TryBegin());
        }

        [Test]
        public void TryBegin_UnreadableTimes_CountAsNone()
        {
            _times.Text = "abc;;-5;1.5";

            Assert.IsTrue(_limiter.TryBegin());
            Assert.IsTrue(_limiter.TryBegin());
            Assert.IsFalse(_limiter.TryBegin());
        }

        // Without a stored time the next fault could not be counted, and the reloads would never end.
        [Test]
        public void TryBegin_CannotStoreTheTime_IsRefused()
        {
            _times.IsBroken = true;

            Assert.IsFalse(_limiter.TryBegin());
        }

        [Test]
        public void Begin_IdleStorage_ReloadsOnceUntilTheLimit()
        {
            var storage = new FakeSaveStorage();
            var events = new List<string>();

            for (int i = 0; i < 3; i++) Recover(storage, events).Begin(mayReload: true);

            CollectionAssert.AreEqual(new[] { "reload", "reload", "show" }, events);
            Assert.AreEqual(1000, storage.WaitedMilliseconds);
        }

        [Test]
        public void Begin_MayNotReload_ShowsAndTappingReloads()
        {
            var events = new List<string>();
            Action tap = null;

            // The game failed before it had a storage.
            new FaultRecovery(null, _limiter, () => events.Add("reload"), onTapped => tap = onTapped)
                .Begin(mayReload: false);
            Assert.IsEmpty(events);
            Assert.AreEqual("", _times.Text);
            tap();

            CollectionAssert.AreEqual(new[] { "reload" }, events);
        }

        [Test]
        public void Begin_WriteHangs_ShowsAndTappingWaitsForTheWrite()
        {
            var storage = new FakeSaveStorage { IsStuck = true };
            storage.BeginReplaceMain("x");
            var events = new List<string>();
            Action tap = null;

            new FaultRecovery(storage, _limiter, () => events.Add("reload"), onTapped => tap = onTapped)
                .Begin(mayReload: true);
            tap();
            Assert.IsEmpty(events);

            storage.Finish(true);
            tap();
            CollectionAssert.AreEqual(new[] { "reload" }, events);
        }

        private FaultRecovery Recover(ISaveStorage storage, List<string> events) =>
            new FaultRecovery(storage, _limiter, () => events.Add("reload"), _ => events.Add("show"));

        private sealed class FakeReloadTimes : IReloadTimes
        {
            public string Text { get; set; } = "";

            public bool IsBroken { get; set; }

            public string Read() => Text;

            public bool TryWrite(string text)
            {
                if (!IsBroken) Text = text;
                return !IsBroken;
            }
        }
    }
}
