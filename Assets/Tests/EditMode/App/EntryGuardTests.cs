using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.App
{
    /// <summary>AC-1 to AC-3 of app-shell story 005: the ready flag, the fault flag and dropped commands.</summary>
    public class EntryGuardTests
    {
        private const string Assembly = "AssembleAndLoad";
        private const string Command = "Command";
        private const string ErrorText = "broken on purpose";

        // Every entry point except assembly and load.
        private static readonly string[] GuardedEntryPoints =
        {
            "Update", "LateUpdate", "Background", "Return", Command,
        };

        private FakeLog _log;
        private EntryGuard _guard;

        [SetUp]
        public void SetUp()
        {
            _log = new FakeLog();
            _guard = new EntryGuard(_log);
        }

        [Test]
        public void Run_NotReady_DropsCommand()
        {
            int count = 0;

            _guard.Run(Command, () => count++);

            Assert.AreEqual(0, count);
            AssertFlags(ready: false, faulted: false);
        }

        [Test]
        public void Run_Faulted_DropsCommand()
        {
            int count = 0;
            MakeReady();
            _guard.Run(Command, Throw);

            _guard.Run(Command, () => count++);

            Assert.AreEqual(0, count);
            AssertFlags(ready: true, faulted: true);
        }

        [Test]
        public void Run_Ready_RunsCommandOnce()
        {
            int count = 0;
            MakeReady();

            _guard.Run(Command, () => count++);

            Assert.AreEqual(1, count);
            AssertFlags(ready: true, faulted: false);
        }

        [Test]
        public void Run_DroppedBeforeReady_IsNeverReplayed()
        {
            int dropped = 0;
            _guard.Run(Command, () => dropped++);

            MakeReady();
            List<string> ran = RunGuardedEntryPoints();

            CollectionAssert.AreEqual(GuardedEntryPoints, ran);
            Assert.AreEqual(0, dropped);
        }

        [TestCaseSource(nameof(GuardedEntryPoints))]
        public void Run_BodyThrows_LogsOnceAndFaults(string entryPoint)
        {
            MakeReady();

            Assert.DoesNotThrow(() => _guard.Run(entryPoint, Throw));

            AssertLoggedOnce(entryPoint);
            AssertFlags(ready: true, faulted: true);
        }

        [Test]
        public void Assemble_BodyThrows_LogsOnceAndNeverBecomesReady()
        {
            Assert.DoesNotThrow(() => _guard.Assemble(Assembly, Throw));
            List<string> ran = RunGuardedEntryPoints();

            CollectionAssert.IsEmpty(ran);
            AssertLoggedOnce(Assembly);
            AssertFlags(ready: false, faulted: true);
        }

        [Test]
        public void Run_LogThrows_StillFaults()
        {
            var guard = new EntryGuard(new ThrowingLog());
            guard.Assemble(Assembly, () => { });

            Assert.Throws<NotSupportedException>(() => guard.Run(Command, Throw));

            Assert.IsTrue(guard.IsFaulted);
        }

        [Test]
        public void Run_Faulted_SkipsEveryEntryPointWithoutLogging()
        {
            MakeReady();
            _guard.Run(Command, Throw);

            List<string> ran = RunGuardedEntryPoints();

            CollectionAssert.IsEmpty(ran);
            Assert.AreEqual(1, _log.Errors.Count);
        }

        [Test]
        public void Assemble_AfterSkippedEntryPoints_Runs()
        {
            bool assembled = false;

            List<string> ran = RunGuardedEntryPoints();
            _guard.Assemble(Assembly, () => assembled = true);

            CollectionAssert.IsEmpty(ran);
            Assert.IsTrue(assembled);
            CollectionAssert.IsEmpty(_log.Errors);
        }

        [Test]
        public void Assemble_WhileRunning_StaysNotReadyUntilDone()
        {
            bool readyDuring = true;
            List<string> ranDuring = null;

            _guard.Assemble(Assembly, () =>
            {
                readyDuring = _guard.IsReady;
                ranDuring = RunGuardedEntryPoints();
            });
            List<string> ranAfter = RunGuardedEntryPoints();

            Assert.IsFalse(readyDuring);
            CollectionAssert.IsEmpty(ranDuring);
            AssertFlags(ready: true, faulted: false);
            CollectionAssert.AreEqual(GuardedEntryPoints, ranAfter);
        }

        private static void Throw() => throw new InvalidOperationException(ErrorText);

        private void MakeReady() => _guard.Assemble(Assembly, () => { });

        /// <summary>Calls each guarded entry point once and returns the names of those that ran.</summary>
        private List<string> RunGuardedEntryPoints()
        {
            var ran = new List<string>();
            foreach (string entryPoint in GuardedEntryPoints)
            {
                _guard.Run(entryPoint, () => ran.Add(entryPoint));
            }

            return ran;
        }

        private void AssertLoggedOnce(string entryPoint)
        {
            Assert.AreEqual(1, _log.Errors.Count);
            StringAssert.Contains(entryPoint, _log.Errors[0]);
            StringAssert.Contains(ErrorText, _log.Errors[0]);
        }

        private void AssertFlags(bool ready, bool faulted)
        {
            Assert.AreEqual(ready, _guard.IsReady, "IsReady");
            Assert.AreEqual(faulted, _guard.IsFaulted, "IsFaulted");
        }

        private sealed class ThrowingLog : ILog
        {
            public void Info(string text) => throw new NotSupportedException();

            public void Warning(string text) => throw new NotSupportedException();

            public void Error(string text) => throw new NotSupportedException();
        }
    }
}
