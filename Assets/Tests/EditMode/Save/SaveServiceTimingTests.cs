using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Save
{
    /// <summary>Save-load story 003: when the game saves.</summary>
    public class SaveServiceTimingTests
    {
        private FakePart _part;
        private SaveRig _rig;

        [SetUp]
        public void SetUp()
        {
            _part = new FakePart("a");
            _rig = new SaveRig(_part);
            _rig.Storage.IsInstant = true;
            _rig.Start();
        }

        private List<string> Writes => _rig.Storage.Writes;

        // Story 003, AC-1

        [Test]
        public void Tick_SixtyFiveSecondsOfNothing_SavesTwice()
        {
            _rig.Run(65);

            Assert.AreEqual(2, Writes.Count);
            Assert.AreEqual(2, _rig.Log.Infos.Count(i => i.StartsWith("Save: Autosave, done")));
        }

        [Test]
        public void Tick_WhileDecorating_StandsStillAndGoesOnAfter()
        {
            _rig.Run(20);
            _rig.Clock.AddPause(PauseReason.Decor);
            _rig.Run(65);
            Assert.IsEmpty(Writes);

            _rig.Clock.RemovePause(PauseReason.Decor);
            _rig.Run(9);
            Assert.IsEmpty(Writes);
            _rig.Run(2);
            Assert.AreEqual(1, Writes.Count);
        }

        // AC-SET-07
        [Test]
        public void TryGiveUp_PutsEveryFileAwayAndNeverSavesAgain()
        {
            _rig.Run(31);
            _rig.Storage.Files[SaveFile.Backup] = "older";
            _rig.Wallet.TrySpend(5, MoneyReason.Restock);

            Assert.IsTrue(_rig.Service.TryGiveUp());
            int writes = Writes.Count;
            _rig.Service.SaveNowBlocking();
            _rig.Run(40);

            Assert.IsEmpty(_rig.Storage.Files);
            Assert.AreEqual(writes, Writes.Count);
        }

        // A write that is still on its way must not bring the old shop back.
        [Test]
        public void TryGiveUp_WhileWriting_WaitsForIt()
        {
            _rig.Storage.IsInstant = false;
            _rig.Run(31);
            Assert.IsTrue(_rig.Storage.IsWriting);

            Assert.IsTrue(_rig.Service.TryGiveUp());

            Assert.IsEmpty(_rig.Storage.Files);
        }

        // AC-SET-08
        [TestCase(true)]
        [TestCase(false)]
        public void TryGiveUp_FilesStay_TheShopGoesOnAndIsSaved(bool isStuck)
        {
            _rig.Run(31);
            _rig.Storage.IsInstant = !isStuck;
            _rig.Storage.IsStuck = isStuck;
            if (isStuck) _rig.Run(31);
            else _rig.Storage.CannotKeep = true;

            Assert.IsFalse(_rig.Service.TryGiveUp());
            _rig.Storage.IsStuck = false;
            if (_rig.Storage.IsWriting) _rig.Storage.Finish(true);
            int writes = Writes.Count;
            _rig.Run(33);

            Assert.Greater(Writes.Count, writes);
            Assert.IsTrue(_rig.Storage.Files.ContainsKey(SaveFile.Main));
        }

        [Test]
        public void Tick_AfterAnyOtherSave_CountsFromZero()
        {
            _rig.Run(25);
            _rig.Wallet.TrySpend(5, MoneyReason.Restock);
            _rig.Run(29);
            Assert.AreEqual(1, Writes.Count);
            _rig.Run(2);
            Assert.AreEqual(2, Writes.Count);
        }

        // Story 003, AC-2

        [Test]
        public void BalanceChanged_OnlySpendingSaves()
        {
            _rig.Wallet.Add(5, MoneyReason.Sale);
            _rig.Run(5);
            Assert.IsEmpty(Writes);

            _rig.Wallet.TrySpend(15, MoneyReason.Restock);
            _rig.RunFrame();
            StringAssert.Contains("\"balance\":50", _rig.MoneyIn(Writes.Single()));
        }

        [Test]
        public void RequestSave_WithinASecondOfAWrite_BecomesOneSaveWithTheNewestState()
        {
            _rig.Service.RequestSave(SaveReason.DecorEdit);
            _rig.RunFrame();
            _rig.RunFrame();
            Assert.AreEqual(1, Writes.Count);

            foreach (string state in new[] { "one", "two", "three" })
            {
                _part.State = state;
                _rig.Service.RequestSave(SaveReason.DecorEdit);
                _rig.Run(0.2f);
            }

            Assert.AreEqual(1, Writes.Count);
            _rig.Run(0.3f);
            Assert.AreEqual(1, Writes.Count);
            _rig.Run(0.3f);
            Assert.AreEqual(2, Writes.Count);
            Assert.AreEqual("good:three", _rig.Read(Writes[1])["a"]);
            _rig.Run(5);
            Assert.AreEqual(2, Writes.Count);
        }

        // GDD, AC-28.
        [Test]
        public void RequestSave_FiveEditsInOneSecond_WritesAtMostTwice()
        {
            for (int i = 1; i <= 5; i++)
            {
                _part.State = "edit " + i;
                _rig.Service.RequestSave(SaveReason.DecorEdit);
                _rig.Run(0.2f);
            }

            _rig.Run(5);

            Assert.AreEqual(2, Writes.Count);
            Assert.AreEqual("good:edit 5", _rig.Read(Writes[1])["a"]);
        }

        [Test]
        public void RequestSave_WhileWriting_WaitsForTheEndAndASecondMore()
        {
            _rig.Storage.IsInstant = false;
            _rig.Service.RequestSave(SaveReason.DecorEdit);
            _rig.RunFrame();
            _part.State = "newest";
            _rig.Service.RequestSave(SaveReason.DecorExit);
            _rig.Run(3);
            Assert.AreEqual(1, Writes.Count);

            _rig.Storage.Finish(true);
            _rig.Run(0.9f);
            Assert.AreEqual(1, Writes.Count);
            _rig.Run(0.2f);
            Assert.AreEqual(2, Writes.Count);
            Assert.AreEqual("good:newest", _rig.Read(Writes[1])["a"]);
        }

        // Story 003, AC-3

        [Test]
        public void BeforeFinishLoading_NothingIsSaved()
        {
            var rig = new SaveRig();
            rig.Service.Load();

            rig.Service.RequestSave(SaveReason.DecorEdit);
            rig.Wallet.TrySpend(5, MoneyReason.Restock);
            rig.Run(20);
            rig.Service.SaveNowBlocking();
            Assert.IsEmpty(rig.Storage.Writes);

            // The request is gone, not kept for later.
            rig.Service.FinishLoading();
            rig.RunFrame();
            Assert.IsEmpty(rig.Storage.Writes);
        }

        [Test]
        public void Tick_AfterAFailedWrite_TriesAgainInThirtySecondsAlsoWhileDecorating()
        {
            DateTime before = _rig.Service.LastSaveUtc;
            _rig.Storage.IsInstant = false;
            _rig.Clock.AddPause(PauseReason.Decor);
            _rig.Service.RequestSave(SaveReason.DecorEdit);
            _rig.RunFrame();
            _rig.Run(10);
            _rig.Storage.Finish(false);

            _rig.Run(29);
            Assert.AreEqual(1, Writes.Count);
            Assert.AreEqual(before, _rig.Service.LastSaveUtc);
            _rig.Run(2);
            Assert.AreEqual(2, Writes.Count);

            // It worked, so decorating stops the counter again.
            _rig.Storage.Finish(true);
            _rig.Run(40);
            Assert.AreEqual(2, Writes.Count);
            Assert.AreEqual(_rig.WallClock.UtcNow, _rig.Service.LastSaveUtc);
        }

        [Test]
        public void RequestSave_AfterAFailedWrite_TriesAgainAfterASecond()
        {
            _rig.Storage.IsInstant = false;
            _rig.Service.RequestSave(SaveReason.DecorEdit);
            _rig.RunFrame();
            _rig.Storage.Finish(false);
            _rig.RunFrame();

            _rig.Service.RequestSave(SaveReason.DecorEdit);
            _rig.Run(1.1f);

            Assert.AreEqual(2, Writes.Count);
        }

        [Test]
        public void Flush_CaptureThrows_WritesNothingAndLetsItOut()
        {
            _part.IsBroken = true;
            _rig.Service.RequestSave(SaveReason.DecorEdit);

            Assert.Throws<InvalidOperationException>(() => _rig.Service.Flush());
            Assert.IsEmpty(Writes);
            Assert.Throws<InvalidOperationException>(() => _rig.Service.SaveNowBlocking());
            Assert.IsEmpty(Writes);
        }

        // Story 003, AC-4

        [Test]
        public void SaveNowBlocking_RightAfterAWrite_DoesNotWaitASecond()
        {
            _rig.Service.RequestSave(SaveReason.DecorEdit);
            _rig.RunFrame();
            _part.State = "later";

            _rig.Service.SaveNowBlocking();

            Assert.AreEqual(2, Writes.Count);
            Assert.AreEqual("good:later", _rig.Read(Writes[1])["a"]);
            _rig.Run(5);
            Assert.AreEqual(2, Writes.Count);
        }

        [Test]
        public void SaveNowBlocking_WhileWriting_WaitsAndSavesTheStateOfNow()
        {
            _rig.Storage.IsInstant = false;
            _rig.Service.RequestSave(SaveReason.DecorEdit);
            _rig.RunFrame();
            _rig.Wallet.TrySpend(15, MoneyReason.Restock);

            _rig.Service.SaveNowBlocking();

            Assert.AreEqual(1000, _rig.Storage.WaitedMilliseconds);
            Assert.AreEqual(2, Writes.Count);
            StringAssert.Contains("\"balance\":45", _rig.MoneyIn(_rig.Storage.Files[SaveFile.Main]));

            // Each line names its own save.
            StringAssert.StartsWith("Save: DecorEdit", _rig.Log.Infos[_rig.Log.Infos.Count - 2]);
            StringAssert.StartsWith("Save: Background", _rig.Log.Infos[_rig.Log.Infos.Count - 1]);
        }

        [Test]
        public void SaveNowBlocking_TheRunningWriteHangs_SavesLater()
        {
            _rig.Storage.IsInstant = false;
            _rig.Storage.IsStuck = true;
            _rig.Service.RequestSave(SaveReason.DecorEdit);
            _rig.RunFrame();

            _rig.Service.SaveNowBlocking();
            Assert.AreEqual(1, Writes.Count);
            Assert.AreEqual(1, _rig.Log.Warnings.Count);
            Assert.IsTrue(_rig.Service.HasPendingSave);

            _rig.Storage.Finish(true);
            _rig.Run(1.1f);
            Assert.AreEqual(2, Writes.Count);
        }

        [Test]
        public void SaveNowBlocking_Fails_KeepsTheOldTimeAndTriesAgain()
        {
            DateTime before = _rig.Service.LastSaveUtc;
            _rig.Storage.NowSucceeds = false;

            _rig.Service.SaveNowBlocking();

            Assert.AreEqual(before, _rig.Service.LastSaveUtc);
            _rig.Run(29);
            Assert.AreEqual(1, Writes.Count);
            _rig.Run(2);
            Assert.AreEqual(2, Writes.Count);
        }

        // Story 003, AC-5

        // Capturing takes a real moment, so its limit is far away or below zero.
        [TestCase(1f, 0, 10000f, 0)]
        [TestCase(20f, 10001, 10000f, 0)]
        [TestCase(20f, 0, -1f, 0)]
        [TestCase(20f, 0, 10000f, 1)]
        public void Report_OverALimit_IsAWarning(
            float maxKilobytes, int writeMilliseconds, float maxCapture, int infos)
        {
            _rig.Tuning.Value = new SaveTuning(30f, 1f, maxKilobytes, 10000f, maxCapture);
            _rig.Storage.LastWriteTime = TimeSpan.FromMilliseconds(writeMilliseconds);
            _part.State = new string('x', 2000);
            _rig.Log.Infos.Clear();

            _rig.Service.SaveNowBlocking();

            Assert.AreEqual(infos, _rig.Log.Infos.Count);
            Assert.AreEqual(1 - infos, _rig.Log.Warnings.Count);
            if (infos == 0) StringAssert.EndsWith("over the limit", _rig.Log.Warnings[0]);
        }

        [Test]
        public void Report_ReleaseBuild_IsSilent()
        {
            var rig = new SaveRig(new FakeSaveStorage(), new ISaveUpgrade[0], isDevelopmentBuild: false);
            rig.Tuning.Value = new SaveTuning(30f, 1f, 0f, 0f, 0f);

            rig.Start();
            rig.Service.SaveNowBlocking();

            Assert.AreEqual(1, rig.Storage.Writes.Count);
            Assert.IsEmpty(rig.Log.Infos);
            Assert.IsEmpty(rig.Log.Warnings);
        }
    }
}
