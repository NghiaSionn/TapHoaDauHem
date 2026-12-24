using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Save
{
    /// <summary>Save-load story 002: which file is loaded, what each section gets, and the refund.</summary>
    public class SaveServiceLoadTests
    {
        private const string NoFile = "none";
        private const string BrokenFile = "broken";
        private const string NewerFile = "newer";
        private const string GoodFile = "good";

        // Story 002, AC-1

        [Test]
        public void Load_Sections_GoByOrderThenKey()
        {
            var order = new List<string>();
            var parts = new[] { ("c", 30), ("x", 10), ("b", 20), ("a", 20) }
                .Select(p => new FakePart(p.Item1, p.Item2) { Order = order }).ToArray();
            var rig = new SaveRig(parts);
            rig.Storage.Files[SaveFile.Main] = rig.FileText(
                SaveRig.Money(1), ("a", "good:1"), ("b", "good:2"), ("c", "good:3"), ("x", "good:4"));

            rig.Start();

            CollectionAssert.AreEqual(new[] { "x", "a", "b", "c" }, order);
            CollectionAssert.AreEqual(new[] { "3", "4", "2", "1" }, parts.Select(p => p.State));
        }

        [Test]
        public void Register_TakenKey_IsRefusedAndTheFirstGoesOn()
        {
            var second = new FakePart("money") { State = "second" };
            var rig = new SaveRig(second);
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(150));

            rig.Start();

            Assert.AreEqual(1, rig.Log.Errors.Count);
            StringAssert.Contains("money", rig.Log.Errors[0]);
            Assert.AreEqual(150, rig.Wallet.Balance);
            Assert.AreEqual("second", second.State);
        }

        [Test]
        public void Register_AfterLoad_Throws()
        {
            var rig = new SaveRig();
            rig.Service.Load();

            Assert.Throws<InvalidOperationException>(() => rig.Service.Register(new FakePart("late")));
        }

        [Test]
        public void FinishLoading_BeforeLoad_Throws() =>
            Assert.Throws<InvalidOperationException>(() => new SaveRig().Service.FinishLoading());

        [Test]
        public void Save_WritesVersionTimeAndEverySection()
        {
            var rig = new SaveRig(new FakePart("a") { State = "1" });
            rig.Start();
            rig.WallClock.UtcNow = new DateTime(2026, 12, 24, 1, 2, 3, 456, DateTimeKind.Utc);

            rig.Service.SaveNowBlocking();

            rig.Json.TryRead(rig.Storage.Writes.Single(), out SaveFileData file);
            Assert.AreEqual(1, file.format_version);
            Assert.AreEqual("0.1.0", file.game_version);
            Assert.AreEqual("2026-12-24T01:02:03.4560000Z", file.last_save_time);
            CollectionAssert.AreEquivalent(new[] { "a", "money" }, file.sections.Select(s => s.key));
            Assert.AreEqual(rig.WallClock.UtcNow, rig.Service.LastSaveUtc);
        }

        [Test]
        public void Load_UnknownKey_IsIgnoredAndGoneFromTheNextSave()
        {
            var rig = new SaveRig();
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(150), ("old_system", "x"));

            rig.Start();
            rig.Service.SaveNowBlocking();

            StringAssert.Contains("old_system", rig.Log.Warnings.Single());
            Assert.AreEqual(150, rig.Wallet.Balance);
            CollectionAssert.AreEqual(new[] { "money" }, rig.Read(rig.Storage.Writes.Single()).Keys);
        }

        [Test]
        public void Load_GivesTheTimeOfTheFileInUtc()
        {
            var rig = new SaveRig();
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(1));

            rig.Service.Load();

            Assert.AreEqual(new DateTime(2026, 12, 23, 20, 0, 0), rig.Service.LastSaveUtc);
            Assert.AreEqual(DateTimeKind.Utc, rig.Service.LastSaveUtc.Kind);
            Assert.IsTrue(rig.Service.HasLoadedFile);
        }

        [Test]
        public void FinishLoading_RaisesLoadedOnce_WithEverythingInPlace()
        {
            var rig = new SaveRig();
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(150));
            var heard = new List<string>();
            rig.Service.Loaded += () =>
                heard.Add($"{rig.Service.IsLoaded} {rig.Service.Outcome} {rig.Wallet.Balance}");

            rig.Service.Load();
            Assert.IsEmpty(heard);
            Assert.IsFalse(rig.Service.IsLoaded);
            rig.Service.FinishLoading();

            CollectionAssert.AreEqual(new[] { "True LoadedMain 150" }, heard);
        }

        // Story 002, AC-2. The balance is 10 in the main file, 20 in the temporary one, 30 in the backup.

        [TestCase(NoFile, NoFile, NoFile, LoadOutcome.NewGame, 60, "")]
        [TestCase(GoodFile, NoFile, NoFile, LoadOutcome.LoadedMain, 10, "")]
        [TestCase(GoodFile, GoodFile, GoodFile, LoadOutcome.LoadedMain, 10, "delete temp")]
        [TestCase(GoodFile, BrokenFile, BrokenFile, LoadOutcome.LoadedMain, 10, "delete temp")]
        [TestCase(GoodFile, NoFile, NewerFile, LoadOutcome.LoadedMain, 10, "")]
        [TestCase(NoFile, GoodFile, GoodFile, LoadOutcome.LoadedMain, 20, "promote")]
        [TestCase(BrokenFile, GoodFile, NoFile, LoadOutcome.LoadedMain, 20, "aside Main broken, promote")]
        [TestCase(BrokenFile, GoodFile, GoodFile, LoadOutcome.LoadedMain, 20, "aside Main broken, promote")]
        [TestCase(BrokenFile, NoFile, GoodFile, LoadOutcome.LoadedBackup, 30, "aside Main broken")]
        [TestCase(NoFile, BrokenFile, GoodFile, LoadOutcome.LoadedBackup, 30, "aside Temp broken")]
        [TestCase(BrokenFile, BrokenFile, GoodFile, LoadOutcome.LoadedBackup, 30,
            "aside Main broken, aside Temp broken")]
        [TestCase(BrokenFile, BrokenFile, BrokenFile, LoadOutcome.BothFilesBroken, 60,
            "aside Main broken, aside Temp broken, aside Backup broken")]
        [TestCase(BrokenFile, NoFile, NoFile, LoadOutcome.BothFilesBroken, 60, "aside Main broken")]
        [TestCase(NewerFile, GoodFile, GoodFile, LoadOutcome.NewerVersion, 60,
            "aside Main newer, aside Temp newer, aside Backup newer")]
        [TestCase(BrokenFile, NoFile, NewerFile, LoadOutcome.NewerVersion, 60,
            "aside Main newer, aside Backup newer")]
        public void Load_Files_PicksOneAndKeepsTheOthers(
            string main, string temp, string backup, LoadOutcome outcome, int balance, string steps)
        {
            var rig = new SaveRig();
            Put(rig, SaveFile.Main, main, 10);
            Put(rig, SaveFile.Temp, temp, 20);
            Put(rig, SaveFile.Backup, backup, 30);

            rig.Start();

            Assert.AreEqual(outcome, rig.Service.Outcome);
            Assert.AreEqual(balance, rig.Wallet.Balance);
            Assert.AreEqual(steps, string.Join(", ", rig.Storage.Steps));

            // One line in the log for each file it tried and could not use.
            string[] tried = outcome == LoadOutcome.LoadedMain && main == GoodFile ? new string[0] : new[] { main, temp, backup };
            int used = Array.FindIndex(tried, t => t == GoodFile || t == NewerFile);
            int bad = tried.Take(used < 0 ? 3 : used).Count(t => t == BrokenFile)
                + (outcome == LoadOutcome.NewerVersion ? 1 : 0);
            Assert.AreEqual(bad, rig.Log.Warnings.Count(w => w.Contains("file is Broken") || w.Contains("file is Newer")));
            rig.Service.SaveNowBlocking();
            Assert.AreEqual(1, rig.Storage.Writes.Count);
        }

        [TestCase("{}")]
        [TestCase("")]
        [TestCase(null)]
        [TestCase("cut short {")]
        public void Load_MainIsNotASave_UsesTheBackup(string main)
        {
            var rig = new SaveRig();
            rig.Storage.Files[SaveFile.Main] = main;
            rig.Storage.Files[SaveFile.Backup] = rig.FileText(SaveRig.Money(30));

            rig.Start();

            Assert.AreEqual(LoadOutcome.LoadedBackup, rig.Service.Outcome);
            Assert.AreEqual(30, rig.Wallet.Balance);
        }

        [TestCase("sections")]
        [TestCase("time")]
        [TestCase("local time")]
        [TestCase("version")]
        public void Load_OnePartOfTheOutsideIsBad_IsBroken(string bad)
        {
            var rig = new SaveRig();
            SaveFileData file = SaveRig.FileData(SaveRig.Money(10));
            if (bad == "sections") file.sections = new SaveSectionData[0];
            if (bad == "time") file.last_save_time = "yesterday";
            if (bad == "local time") file.last_save_time = "2026-12-23T20:00:00";
            if (bad == "version") file.format_version = -1;
            rig.Storage.Files[SaveFile.Main] = rig.Json.Write(file);

            rig.Start();

            Assert.AreEqual(LoadOutcome.BothFilesBroken, rig.Service.Outcome);
        }

        [TestCase(BrokenFile, NoFile)]
        [TestCase(NoFile, GoodFile)]
        [TestCase(NewerFile, NoFile)]
        [TestCase("damaged section", NoFile)]
        public void Load_CannotKeepAnOldFile_NeverSaves(string main, string temp)
        {
            var rig = new SaveRig(new FakePart("a"));
            rig.Storage.CannotKeep = true;
            Put(rig, SaveFile.Main, main, 10);
            Put(rig, SaveFile.Temp, temp, 20);

            rig.Start();
            rig.Wallet.TrySpend(5, MoneyReason.Restock);
            rig.Run(35);
            rig.Service.SaveNowBlocking();

            Assert.IsEmpty(rig.Storage.Writes);
            Assert.IsTrue(rig.Log.Warnings.Any(w => w.Contains("nothing is saved")));
        }

        [Test]
        public void Load_OldVersionWithAnUpgrade_LoadsAndSavesTheNewVersion()
        {
            var rig = new SaveRig(new FakeSaveStorage(), new[] { new CoinsUpgrade() });
            SaveFileData old = SaveRig.FileData(("coins", "42"));
            old.format_version = 0;
            rig.Storage.Files[SaveFile.Main] = rig.Json.Write(old);

            rig.Start();
            rig.Service.SaveNowBlocking();

            Assert.AreEqual(LoadOutcome.LoadedMain, rig.Service.Outcome);
            Assert.AreEqual(42, rig.Wallet.Balance);
            rig.Json.TryRead(rig.Storage.Writes.Single(), out SaveFileData saved);
            Assert.AreEqual(1, saved.format_version);
        }

        [Test]
        public void Load_OldVersionThatCannotBeUpgraded_IsBroken([Values] bool hasUpgrade)
        {
            ISaveUpgrade[] upgrades = hasUpgrade ? new ISaveUpgrade[] { new CoinsUpgrade() } : new ISaveUpgrade[0];
            var rig = new SaveRig(new FakeSaveStorage(), upgrades);
            SaveFileData old = SaveRig.FileData(("coins", "many"));
            old.format_version = 0;
            rig.Storage.Files[SaveFile.Main] = rig.Json.Write(old);

            rig.Start();

            Assert.AreEqual(LoadOutcome.BothFilesBroken, rig.Service.Outcome);
        }

        [Test]
        public void Load_TwoVersionsOld_RunsBothUpgradesInOrder()
        {
            var steps = new List<string>();
            ISaveUpgrade Step(int from) => new RecordingUpgrade(from, steps);
            var rig = new SaveRig(new FakeSaveStorage(), new[] { Step(0), Step(-1) });
            SaveFileData old = SaveRig.FileData(SaveRig.Money(42));
            old.format_version = -1;
            rig.Storage.Files[SaveFile.Main] = rig.Json.Write(old);

            rig.Start();

            CollectionAssert.AreEqual(new[] { "from -1, file -1", "from 0, file 0" }, steps);
            Assert.AreEqual(42, rig.Wallet.Balance);
        }

        // Story 002, AC-3

        [Test]
        public void Load_OneSectionMissingOrDamaged_ResetsOnlyThatOne([Values(null, "", "bad")] string data)
        {
            var before = new FakePart("a", 1);
            var bad = new FakePart("b", 2);
            var after = new FakePart("c", 3);
            var rig = new SaveRig(before, bad, after);
            var parts = new List<(string, string)> { SaveRig.Money(150), ("a", "good:1"), ("c", "good:3") };
            if (data != null) parts.Add(("b", data));
            rig.Storage.Files[SaveFile.Main] = rig.FileText(parts.ToArray());
            rig.Storage.Files[SaveFile.Backup] = rig.FileText(("b", "good:old"));
            rig.Storage.Files[SaveFile.Temp] = "half";

            rig.Start();

            CollectionAssert.AreEqual(
                new[] { "1", "damaged", "3" }, new[] { before.State, bad.State, after.State });
            Assert.AreEqual(150, rig.Wallet.Balance);
            Assert.AreEqual(1, rig.Log.Warnings.Count);
            CollectionAssert.AreEquivalent(
                new[] { "copy Main damaged", "copy Temp damaged", "copy Backup damaged" }, rig.Storage.Steps);
        }

        // A file from before an update is whole. Copies of it would push older ones out, and a failed copy stops saving.
        [Test]
        public void Load_FileFromBeforeASection_StartsItAndKeepsNoCopy()
        {
            var part = new FakeLaterPart("b", 2) { CanRestoreFromBackup = true };
            var rig = new SaveRig(part);
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(150));
            rig.Storage.Files[SaveFile.Backup] = rig.FileText(SaveRig.Money(140), ("b", "good:old"));

            rig.Start();

            Assert.AreEqual("new", part.State);
            Assert.AreEqual(150, rig.Wallet.Balance);
            CollectionAssert.IsEmpty(rig.Log.Warnings);
            Assert.IsFalse(rig.Storage.Steps.Any(step => step.StartsWith("copy")));
        }

        [Test]
        public void Load_DamagedLaterSection_IsStillDamage()
        {
            var part = new FakeLaterPart("b", 2);
            var rig = new SaveRig(part);
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(150), ("b", "bad"));

            rig.Start();

            Assert.AreEqual("damaged", part.State);
            Assert.IsTrue(rig.Storage.Steps.Any(step => step.StartsWith("copy")));
        }

        [TestCase("good:old", "old")]
        [TestCase("bad", "damaged")]
        [TestCase(null, "damaged")]
        public void Load_DamagedSectionThatMayUseTheBackup_TriesIt(string backup, string expected)
        {
            var layout = new FakePart("layout") { CanRestoreFromBackup = true };
            var rig = new SaveRig(layout);
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(150), ("layout", "bad"));
            if (backup != null)
            {
                rig.Storage.Files[SaveFile.Backup] = rig.FileText(SaveRig.Money(30), ("layout", backup));
            }

            rig.Start();

            Assert.AreEqual(expected, layout.State);
            Assert.AreEqual(150, rig.Wallet.Balance);
            Assert.AreEqual(LoadOutcome.LoadedMain, rig.Service.Outcome);
            CollectionAssert.Contains(rig.Storage.Steps, "copy Main damaged");
        }

        [Test]
        public void Load_NewGame_StartsEverySectionAnew()
        {
            var part = new FakePart("a");
            var rig = new SaveRig(part);

            rig.Start();

            Assert.AreEqual("new", part.State);
            Assert.AreEqual(60, rig.Wallet.Balance);
            Assert.IsFalse(rig.Service.HasLoadedFile);
            Assert.IsEmpty(rig.Log.Warnings);
        }

        // Story 002, AC-4

        // money.md, AC-18: the pieces are gone from the game, their price comes back once.
        [Test]
        public void Load_DecorIsGone_PaysItsPriceOnce()
        {
            FakePart layout = Layout("good:old", report =>
            {
                report.AddRefund(96);
                report.AddLoadedDecorValue(90);
            });
            var rig = new SaveRig(layout);
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(10, 90), ("layout", "good:old"));
            List<string> changes = Listen(rig.Wallet);

            rig.Start();

            CollectionAssert.AreEqual(new[] { "10 to 106, Refund" }, changes);
            Assert.AreEqual(0, rig.Wallet.DecorSpent);

            layout.State = "new layout";
            rig.Service.SaveNowBlocking();
            var next = new SaveRig(rig.Storage, new ISaveUpgrade[0], Layout("good:old", r => r.AddRefund(96)));
            next.Start();
            Assert.AreEqual(106, next.Wallet.Balance);
        }

        // money.md, AC-19: the backup layout is older and holds less decor than was paid for.
        [Test]
        public void Load_LayoutFromTheBackup_PaysTheDecorItDoesNotHave()
        {
            FakePart layout = Layout("good:old", report =>
            {
                report.AddLoadedDecorValue(60);
                report.AddKeptDecorValue(60);
            });
            layout.CanRestoreFromBackup = true;
            layout.Reports["bad"] = report => report.AddRefund(50);
            var rig = new SaveRig(layout);
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(10, 210), ("layout", "bad"));
            rig.Storage.Files[SaveFile.Backup] = rig.FileText(SaveRig.Money(99, 60), ("layout", "good:old"));

            rig.Start();

            Assert.AreEqual(160, rig.Wallet.Balance);
            Assert.AreEqual(60, rig.Wallet.DecorSpent);
        }

        [Test]
        public void Load_DecorSpentUnknown_GoesByTheLoadedDecor()
        {
            var rig = new SaveRig(Layout("good:old", report =>
            {
                report.AddRefund(30);
                report.AddLoadedDecorValue(90);
                report.AddKeptDecorValue(60);
            }));
            rig.Storage.Files[SaveFile.Main] = rig.FileText(("money", "bad"), ("layout", "good:old"));

            rig.Start();

            Assert.AreEqual(90, rig.Wallet.Balance);
            Assert.AreEqual(60, rig.Wallet.DecorSpent);
        }

        // More decor than was paid for: nothing to pay back, and nothing to take.
        [TestCase(90)]
        [TestCase(60)]
        public void Load_NothingIsGone_PaysNothing(int spent)
        {
            var rig = new SaveRig(Layout("good:old", report =>
            {
                report.AddLoadedDecorValue(90);
                report.AddKeptDecorValue(90);
            }));
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(10, spent), ("layout", "good:old"));
            List<string> changes = Listen(rig.Wallet);

            rig.Start();

            Assert.IsEmpty(changes);
            Assert.AreEqual(90, rig.Wallet.DecorSpent);
        }

        // The file holds more decor than was paid for: that must not eat into the refund of the goods.
        [Test]
        public void Load_LessPaidThanLoaded_StillPaysTheWholeRefund()
        {
            var rig = new SaveRig(Layout("good:old", report =>
            {
                report.AddRefund(20);
                report.AddLoadedDecorValue(90);
            }));
            rig.Storage.Files[SaveFile.Main] = rig.FileText(SaveRig.Money(10, 60), ("layout", "good:old"));

            rig.Start();

            Assert.AreEqual(30, rig.Wallet.Balance);
        }

        private static void Put(SaveRig rig, SaveFile file, string kind, int balance)
        {
            SaveFileData data = SaveRig.FileData(SaveRig.Money(balance));
            if (kind == NewerFile)
            {
                // Nothing else in it can be read by this version.
                data = new SaveFileData { format_version = 99 };
            }

            if (kind != NoFile)
            {
                string text = rig.Json.Write(data);
                rig.Storage.Files[file] = kind == BrokenFile ? text.Substring(0, text.Length / 2) : text;
            }
        }

        private static FakePart Layout(string json, Action<LoadReport> fill)
        {
            var layout = new FakePart("layout", 50);
            layout.Reports[json] = fill;
            return layout;
        }

        private static List<string> Listen(IWallet wallet)
        {
            var changes = new List<string>();
            wallet.BalanceChanged += c => changes.Add($"{c.Old} to {c.New}, {c.Reason}");
            return changes;
        }

        private sealed class RecordingUpgrade : ISaveUpgrade
        {
            private readonly List<string> _steps;

            public RecordingUpgrade(int fromVersion, List<string> steps)
            {
                FromVersion = fromVersion;
                _steps = steps;
            }

            public int FromVersion { get; }

            public bool TryUpgrade(SaveFileData file, IJson json)
            {
                _steps.Add($"from {FromVersion}, file {file.format_version}");
                return true;
            }
        }

        // Version 0 had one section with the coins as a plain number.
        private sealed class CoinsUpgrade : ISaveUpgrade
        {
            public int FromVersion => 0;

            public bool TryUpgrade(SaveFileData file, IJson json)
            {
                if (!int.TryParse(file.sections[0].data, out int coins)) return false;
                (string key, string data) = SaveRig.Money(coins);
                file.sections = new[] { new SaveSectionData { key = key, data = data } };
                return true;
            }
        }
    }
}
