using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Save
{
    /// <summary>Save-load story 001: replacing the save file without ever losing the last good one.</summary>
    public class SaveFileStorageTests
    {
        private const string Folder = "save";

        // Longer than any write here takes.
        private const int PlentyOfMilliseconds = 10000;

        private static readonly string Main = Path.Combine(Folder, "shop.json");
        private static readonly string Backup = Path.Combine(Folder, "shop.bak.json");
        private static readonly string Temp = Path.Combine(Folder, "shop.tmp");

        // More than the commands of the longest save.
        private const int MaxCommands = 12;

        private FakeFileOps _files;
        private FakeWallClock _wallClock;
        private FakeLog _log;
        private SaveFileStorage _storage;

        [SetUp]
        public void SetUp()
        {
            _files = new FakeFileOps();
            _wallClock = new FakeWallClock();
            _log = new FakeLog();
            _storage = new SaveFileStorage(Folder, _files, _wallClock, _log);
        }

        // Story 001, AC-1

        [Test]
        public void ReplaceMainNow_OnRealFiles_KeepsTheLastTwoSaves()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TapHoa-" + Guid.NewGuid().ToString("N"), "save");
            try
            {
                var storage = new SaveFileStorage(folder, new FileOps(), _wallClock, _log);
                Assert.AreEqual(ReadOutcome.Missing, storage.TryRead(SaveFile.Main, out _));

                Assert.IsTrue(storage.ReplaceMainNow("A tiệm"));
                CollectionAssert.AreEqual(new[] { "shop.json" }, new FileOps().ListFiles(folder));

                Assert.IsTrue(storage.ReplaceMainNow("B tiệm"));
                Assert.IsTrue(storage.ReplaceMainNow("C tiệm"));

                Assert.AreEqual(ReadOutcome.Ok, storage.TryRead(SaveFile.Main, out string main));
                Assert.AreEqual("C tiệm", main);
                storage.TryRead(SaveFile.Backup, out string backup);
                Assert.AreEqual("B tiệm", backup);
                Assert.AreEqual(2, new FileOps().ListFiles(folder).Length);

                Assert.IsTrue(storage.CopyAside(SaveFile.Main, "damaged"));
                Assert.IsTrue(storage.SetAside(SaveFile.Main, "broken"));
                Assert.AreEqual(3, new FileOps().ListFiles(folder).Length);
                Assert.IsEmpty(_log.Warnings);
            }
            finally
            {
                Directory.Delete(Path.GetDirectoryName(folder), true);
            }
        }

        // Story 001, AC-2

        [Test]
        public void ReplaceMainNow_CutAtEachCommand_LeavesAWholeFile(
            [Values(0, 1, 2)] int savesBefore, [Values] bool staysBroken)
        {
            for (int failAt = 1; failAt <= MaxCommands; failAt++)
            {
                SetUp();
                string old = null;
                for (int i = 0; i < savesBefore; i++) Assert.IsTrue(_storage.ReplaceMainNow(old = "old save " + i));

                _files.CommandCount = 0;
                _files.FailAt = failAt;
                _files.StaysBroken = staysBroken;
                bool succeeded = _storage.ReplaceMainNow("new save");
                bool wasCut = _files.CommandCount >= failAt;

                string what = $"command {failAt}";
                Assert.AreEqual(!wasCut, succeeded, what);
                Assert.AreEqual(wasCut ? 1 : 0, _log.Warnings.Count, what);
                if (savesBefore > 0) Assert.IsTrue(WholeFiles().Any(t => t == old || t == "new save"), what);
                Assert.IsFalse(_files.Texts.TryGetValue(Main, out string main) && main != old && main != "new save", what);

                _files.FailAt = 0;
                Assert.IsTrue(_storage.ReplaceMainNow("next save"), what);
                Assert.AreEqual("next save", _files.Texts[Main], what);
                Assert.IsFalse(_files.Texts.ContainsKey(Temp), what);
            }
        }

        [Test]
        public void ReplaceMainNow_LastRenameFailsTwice_KeepsTheTemporaryFile()
        {
            _storage.ReplaceMainNow("A");
            _storage.ReplaceMainNow("B");

            // The last command of a save is the rename to the main file.
            _files.CommandCount = 0;
            _files.FailAt = CommandsOfOneSave();
            Assert.IsFalse(_storage.ReplaceMainNow("C"));
            Assert.AreEqual("C", _files.Texts[Temp]);
            Assert.AreEqual("B", _files.Texts[Backup]);

            _files.FailAt = 0;
            _files.Broken.Add("Move");
            Assert.IsFalse(_storage.ReplaceMainNow("D"));
            Assert.AreEqual("C", _files.Texts[Temp]);
            Assert.AreEqual("B", _files.Texts[Backup]);

            _files.Broken.Clear();
            Assert.IsTrue(_storage.ReplaceMainNow("D"));
            Assert.AreEqual("D", _files.Texts[Main]);
            Assert.AreEqual("C", _files.Texts[Backup]);
        }

        [Test]
        public void ReplaceMainNow_ReadBackDiffers_FailsAndKeepsTheOldFile()
        {
            _storage.ReplaceMainNow("A");
            _files.Garbage = "?";

            Assert.IsFalse(_storage.ReplaceMainNow("B"));

            CollectionAssert.AreEqual(new[] { Main }, _files.Texts.Keys);
            Assert.AreEqual("A", _files.Texts[Main]);
        }

        // Story 001, AC-3

        [Test]
        public void SetAside_And_CopyAside_NameTheFileAfterTheTimeAndReason()
        {
            _files.Texts[Main] = "M";
            _files.Texts[Backup] = "B";

            Assert.IsTrue(_storage.SetAside(SaveFile.Main, "broken"));
            Assert.IsTrue(_storage.CopyAside(SaveFile.Backup, "broken"));

            Assert.IsFalse(_files.Texts.ContainsKey(Main));
            Assert.AreEqual("B", _files.Texts[Backup]);
            Assert.AreEqual("M", _files.Texts[Path.Combine(Folder, "shop.20261223T200000000Z.broken.json")]);
            Assert.AreEqual("B", _files.Texts[Path.Combine(Folder, "shop.20261223T200000001Z.broken.json")]);
        }

        [Test]
        public void SetAside_And_CopyAside_NoFile_AreFineAndDoNothing()
        {
            Assert.IsTrue(_storage.SetAside(SaveFile.Main, "broken"));
            Assert.IsTrue(_storage.CopyAside(SaveFile.Temp, "damaged"));

            Assert.IsEmpty(_files.Texts);
        }

        [Test]
        public void SetAside_And_CopyAside_CommandFails_ReturnFalse()
        {
            _files.Texts[Main] = "M";
            _files.Broken.Add("Move");
            _files.Broken.Add("Copy");

            Assert.IsFalse(_storage.SetAside(SaveFile.Main, "broken"));
            Assert.IsFalse(_storage.CopyAside(SaveFile.Main, "damaged"));

            Assert.AreEqual("M", _files.Texts[Main]);
            Assert.AreEqual(2, _log.Warnings.Count);
        }

        [Test]
        public void SetAside_EightTimes_KeepsTheSixNewest()
        {
            _files.Texts[Backup] = "B";
            for (int i = 0; i < 8; i++)
            {
                _files.Texts[Main] = "save " + i;
                _wallClock.UtcNow = _wallClock.UtcNow.AddHours(1);

                // A new storage: each time the game starts again.
                var storage = new SaveFileStorage(Folder, _files, _wallClock, _log);
                Assert.IsTrue(storage.SetAside(SaveFile.Main, "broken"));
            }

            _files.Texts.Remove(Backup, out string backup);
            Assert.AreEqual("B", backup);
            CollectionAssert.AreEquivalent(Enumerable.Range(2, 6).Select(i => "save " + i), _files.Texts.Values);
        }

        // The player had set the clock ahead, and set it back.
        [Test]
        public void SetAside_And_CopyAside_ClockSetBack_KeepWhatTheyJustKept()
        {
            for (int i = 0; i < 6; i++)
            {
                _files.Texts[Main] = "from the future " + i;
                new SaveFileStorage(Folder, _files, _wallClock, _log).SetAside(SaveFile.Main, "broken");
            }

            _wallClock.UtcNow = _wallClock.UtcNow.AddYears(-1);
            _files.Texts[Main] = "M";
            _files.Texts[Temp] = "T";
            _files.Texts[Backup] = "B";
            var storage = new SaveFileStorage(Folder, _files, _wallClock, _log);
            Assert.IsTrue(storage.SetAside(SaveFile.Main, "newer"));
            Assert.IsTrue(storage.SetAside(SaveFile.Temp, "newer"));
            Assert.IsTrue(storage.CopyAside(SaveFile.Backup, "newer"));

            _files.Texts.Remove(Backup);
            Assert.AreEqual(6, _files.Texts.Count);
            CollectionAssert.IsSubsetOf(new[] { "M", "T", "B", "from the future 5" }, _files.Texts.Values);
        }

        [Test]
        public void CopyAside_CutShort_LeavesNoHalfCopy()
        {
            _files.Texts[Main] = "M";
            _files.LeavesHalfCopy = true;

            Assert.IsFalse(_storage.CopyAside(SaveFile.Main, "damaged"));

            CollectionAssert.AreEqual(new[] { Main }, _files.Texts.Keys);
        }

        // What is left after a cut really loads.
        [Test]
        public void ReplaceMainNow_CutAtEachCommand_TheNextStartHasOneOfTheTwoSaves()
        {
            for (int failAt = 1; failAt <= MaxCommands; failAt++)
            {
                SetUp();
                var rig = new SaveRig();
                _storage.ReplaceMainNow(rig.FileText(SaveRig.Money(10)));
                _storage.ReplaceMainNow(rig.FileText(SaveRig.Money(20)));
                _files.CommandCount = 0;
                _files.FailAt = failAt;
                _files.StaysBroken = true;
                _storage.ReplaceMainNow(rig.FileText(SaveRig.Money(30)));
                _files.FailAt = 0;

                var next = new SaveRig(new SaveFileStorage(Folder, _files, _wallClock, _log));
                next.Start();

                CollectionAssert.Contains(new[] { 20, 30 }, next.Wallet.Balance, $"command {failAt}");
                Assert.IsTrue(next.Service.HasLoadedFile, $"command {failAt}");
                Assert.IsFalse(_files.Texts.ContainsKey(Temp), $"command {failAt}");
            }
        }

        [Test]
        public void SetAside_CannotDeleteOldOnes_StillCounts()
        {
            _files.Texts[Main] = "M";
            _files.Broken.Add("ListFiles");

            Assert.IsTrue(_storage.SetAside(SaveFile.Main, "broken"));
        }

        [Test]
        public void PromoteTemp_OnlyWithoutAMainFile()
        {
            _files.Texts[Temp] = "T";
            _files.Texts[Main] = "M";
            Assert.IsFalse(_storage.PromoteTemp());
            Assert.AreEqual("M", _files.Texts[Main]);
            Assert.AreEqual("T", _files.Texts[Temp]);

            _files.Texts.Remove(Main);
            Assert.IsTrue(_storage.PromoteTemp());
            CollectionAssert.AreEqual(new[] { Main }, _files.Texts.Keys);
            Assert.AreEqual("T", _files.Texts[Main]);

            Assert.IsFalse(_storage.PromoteTemp());
        }

        [Test]
        public void TryRead_CommandFails_IsUnreadable()
        {
            _files.Texts[Main] = "M";
            _files.Broken.Add("Read");

            Assert.AreEqual(ReadOutcome.Unreadable, _storage.TryRead(SaveFile.Main, out string text));
            Assert.IsNull(text);
        }

        [Test]
        public void Constructor_NoFolder_LogsAndGoesOn()
        {
            _files.Broken.Add("CreateFolder");

            var storage = new SaveFileStorage(Folder, _files, _wallClock, _log);

            Assert.AreEqual(1, _log.Warnings.Count);
            Assert.AreEqual(ReadOutcome.Missing, storage.TryRead(SaveFile.Main, out _));
        }

        // Story 001, AC-4

        [Test]
        public void BeginReplaceMain_RunsOnAnotherThread_AndGivesItsResultOnce()
        {
            using var gate = new ManualResetEventSlim();
            _files.Gate = gate;

            _storage.BeginReplaceMain("A");

            Assert.IsTrue(_storage.IsWriting);
            Assert.IsFalse(_storage.WaitUntilIdle(50));
            Assert.IsFalse(_storage.TryTakeResult(out _));
            Assert.Throws<InvalidOperationException>(() => _storage.BeginReplaceMain("B"));
            Assert.Throws<InvalidOperationException>(() => _storage.ReplaceMainNow("B"));

            gate.Set();
            Assert.IsTrue(_storage.WaitUntilIdle(PlentyOfMilliseconds));
            Assert.IsFalse(_storage.IsWriting);
            Assert.IsTrue(_storage.TryTakeResult(out bool succeeded));
            Assert.IsTrue(succeeded);
            Assert.IsFalse(_storage.TryTakeResult(out _));
            Assert.AreEqual("A", _files.Texts[Main]);
            Assert.AreNotEqual(Thread.CurrentThread.ManagedThreadId, _files.WriteThread);
        }

        [Test]
        public void BeginReplaceMain_Fails_LogsOnlyWhenTheResultIsTaken()
        {
            _files.Broken.Add("WriteFlushed");

            _storage.BeginReplaceMain("A");
            Assert.IsTrue(_storage.WaitUntilIdle(PlentyOfMilliseconds));
            Assert.IsEmpty(_log.Warnings);

            Assert.IsTrue(_storage.TryTakeResult(out bool succeeded));
            Assert.IsFalse(succeeded);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        [Test]
        public void WaitUntilIdle_NothingRuns_ReturnsAtOnce() => Assert.IsTrue(_storage.WaitUntilIdle(0));

        private IEnumerable<string> WholeFiles() =>
            new[] { Main, Temp, Backup }.Where(_files.Texts.ContainsKey).Select(p => _files.Texts[p]);

        // Counts on a copy, so the test does not repeat the list of commands.
        private static int CommandsOfOneSave()
        {
            var files = new FakeFileOps();
            var storage = new SaveFileStorage(Folder, files, new FakeWallClock(), new FakeLog());
            storage.ReplaceMainNow("A");
            storage.ReplaceMainNow("B");
            files.CommandCount = 0;
            storage.ReplaceMainNow("C");
            return files.CommandCount;
        }
    }
}
