using System;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using UnityEngine;
using UnityEngine.TestTools;

namespace TapHoa.Tests.EditMode.App
{
    /// <summary>AC-3 of app-shell story 003: the real clock and the real log.</summary>
    public class AppServicesTests
    {
        private const string Message = "AppServicesTests message";

        // Local time labelled as Utc passes the Kind check but falls outside the two reads,
        // except on a machine whose own time zone is UTC.
        [Test]
        public void UtcNow_BetweenTwoSystemReads_IsUtcAndInOrder()
        {
            IWallClock clock = new SystemWallClock();

            DateTime before = DateTime.UtcNow;
            DateTime now = clock.UtcNow;
            DateTime after = DateTime.UtcNow;

            Assert.AreEqual(DateTimeKind.Utc, now.Kind);
            Assert.GreaterOrEqual(now, before);
            Assert.LessOrEqual(now, after);
        }

        // LogAssert fails the test when the expected message does not arrive at that level.
        [Test]
        public void Info_Text_WritesUnityLog()
        {
            ILog log = new UnityLog();
            LogAssert.Expect(LogType.Log, Message);

            log.Info(Message);
        }

        [Test]
        public void Warning_Text_WritesUnityWarning()
        {
            ILog log = new UnityLog();
            LogAssert.Expect(LogType.Warning, Message);

            log.Warning(Message);
        }

        [Test]
        public void Error_Text_WritesUnityError()
        {
            ILog log = new UnityLog();
            LogAssert.Expect(LogType.Error, Message);

            log.Error(Message);
        }
    }
}
