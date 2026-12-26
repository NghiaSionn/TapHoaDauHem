using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.EditMode.Catalog
{
    /// <summary>
    /// AC-1 to AC-4 of item-catalog story 005, on assets saved in a temporary folder. The four real builds of
    /// AC-3 are done by hand.
    /// </summary>
    public class DataCheckTests
    {
        private const string TempFolderName = "DataCheckTestsTemp";
        private const string TempFolder = "Assets/" + TempFolderName;
        private const string IconPath = "Assets/TapHoa/Data/Icons/icon_good_noodle.png";
        private const string GoodId = "good_a";
        private const string DecorId = "decor_a";
        private const string CatalogName = "ItemCatalog";
        private const string CleanSummary = "Data check done. Errors: 0, warnings: 0";

        private readonly List<(LogType Type, string Text)> _logs = new List<(LogType Type, string Text)>();

        private string _folder;

        [SetUp]
        public void SetUp()
        {
            // A run that was cut off leaves the folder behind.
            AssetDatabase.DeleteAsset(TempFolder);
            AssetDatabase.CreateFolder("Assets", TempFolderName);

            // One folder for each test: Unity remembers an earlier asset of the same path.
            string name = TestContext.CurrentContext.Test.ID;
            AssetDatabase.CreateFolder(TempFolder, name);
            _folder = TempFolder + "/" + name;
            _logs.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= Record;
            AssetDatabase.DeleteAsset(TempFolder);
        }

        // AC-1

        [Test]
        public void CheckAndLog_BrokenItemWarnedItemAndBrokenTuning_LogsEachThenTheSummary()
        {
            GoodAsset good = NewGood(GoodId);
            DecorAsset decor = NewDecor(DecorId);
            NewCatalog(CatalogName, new[] { good }, new[] { decor });
            Set(good, "_sellPrice", p => p.intValue = 3);
            Set(good, "_buyPrice", p => p.intValue = 3);
            Set(decor, "_model", p => p.objectReferenceValue = null);
            SampleTuningAsset tuning = Create<SampleTuningAsset>("BrokenTuning");
            Set(tuning, "_price", p => p.intValue = SampleTuning.MinPrice - 1);

            CheckAndRecord(_folder, string.Empty);

            CollectionAssert.AreEquivalent(
                new[]
                {
                    (LogType.Error, "Data check: good_a: sell price must be higher than buy price"),
                    (LogType.Warning, "Data check: decor_a: model is missing"),
                    (LogType.Error, "Data check: BrokenTuning: price is too low"),
                },
                _logs.Take(_logs.Count - 1));
            Assert.AreEqual((LogType.Log, "Data check done. Errors: 2, warnings: 1"), _logs.Last());
        }

        [Test]
        public void CheckAndLog_CleanData_LogsOnlyTheSummary()
        {
            NewCleanData();

            CheckAndRecord(_folder, string.Empty);

            CollectionAssert.AreEqual(new[] { (LogType.Log, CleanSummary) }, _logs);
        }

        [Test]
        public void CheckAndLog_ProjectData_HasNoErrorAndNoWarning()
        {
            CheckAndRecord(DataCheck.ProjectFolder, DataCheck.ReadShippedIds());

            CollectionAssert.AreEqual(new[] { (LogType.Log, CleanSummary) }, _logs);
        }

        [Test]
        public void CheckAndLog_EmptyId_EveryErrorNamesTheFile()
        {
            GoodAsset good = NewGood("good_b");
            NewCatalog(CatalogName, new[] { good }, new DecorAsset[0]);
            Set(good, "_id", p => p.stringValue = string.Empty);

            CheckAndRecord(_folder, string.Empty);

            string[] errors = _logs.Where(l => l.Type == LogType.Error).Select(l => l.Text).ToArray();
            Assert.AreEqual(2, errors.Length);
            foreach (string error in errors)
            {
                StringAssert.StartsWith("Data check: good_b: ", error);
            }
        }

        // AC-2

        [TestCase(GoodId, "good_other")]
        [TestCase(DecorId, "decor_other")]
        public void Run_FileRenamed_OneError(string id, string newName)
        {
            NewCleanData();
            Assert.IsEmpty(AssetDatabase.RenameAsset(PathOf(id), newName));

            AssertOneError(Run(string.Empty), newName);
        }

        [Test]
        public void Run_FileNameDiffersOnlyInCase_OneError()
        {
            GoodAsset good = NewGood(GoodId, "Good_a");
            NewCatalog(CatalogName, new[] { good }, new DecorAsset[0]);

            AssertOneError(Run(string.Empty), "Good_a");
        }

        [Test]
        public void Run_GoodNotInTheCatalog_OneError()
        {
            NewCleanData();
            NewGood("good_extra");

            AssertOneError(Run(string.Empty), "good_extra");
        }

        [Test]
        public void Run_DecorNotInTheCatalog_OneError()
        {
            NewCleanData();
            NewDecor("decor_extra");

            AssertOneError(Run(string.Empty), "decor_extra");
        }

        [TestCase("_goods", ItemCatalogAsset.GoodsListName)]
        [TestCase("_decors", ItemCatalogAsset.DecorListName)]
        public void Run_EmptyCatalogSlot_OneError(string field, string listName)
        {
            ItemCatalogAsset catalog = NewCleanData();
            Set(catalog, field, p => p.arraySize++);
            Set(catalog, field, p => p.GetArrayElementAtIndex(1).objectReferenceValue = null);

            AssertOneError(Run(string.Empty), "empty slot in " + listName + " at index 1");
        }

        [Test]
        public void Run_NoFallbackModel_OneError()
        {
            ItemCatalogAsset catalog = NewCleanData();
            Set(catalog, "_fallbackModel", p => p.objectReferenceValue = null);

            AssertOneError(Run(string.Empty), CatalogName);
        }

        [Test]
        public void Run_NoCatalog_OneError()
        {
            NewCleanData();
            AssetDatabase.DeleteAsset(PathOf(CatalogName));

            AssertOneError(Run(string.Empty), _folder);
        }

        [Test]
        public void Run_TwoCatalogs_OneError()
        {
            NewCleanData();
            NewCatalog("SecondCatalog", new GoodAsset[0], new DecorAsset[0]);

            AssertOneError(Run(string.Empty), "ItemCatalog, SecondCatalog");
        }

        [Test]
        public void Run_NoCatalog_StillChecksFileNamesTuningAndShippedIdsFile()
        {
            NewGood(GoodId, "good_other");
            SampleTuningAsset tuning = Create<SampleTuningAsset>("BrokenTuning");
            Set(tuning, "_price", p => p.intValue = SampleTuning.MinPrice - 1);

            List<DataProblem> problems = Run(null);

            CollectionAssert.AreEquivalent(
                new[] { "good_other", "shipped_ids.txt", _folder, "BrokenTuning" },
                problems.Select(p => p.Source));
        }

        [Test]
        public void Run_BrokenItemBetweenEmptySlotAndCleanItem_ErrorNamesTheBrokenOne()
        {
            GoodAsset broken = NewGood(GoodId);
            NewCatalog(CatalogName, new[] { null, broken, NewGood("good_b") }, new DecorAsset[0]);
            SetPrices(broken, 3, 3);

            CollectionAssert.AreEqual(new[] { CatalogName, GoodId }, Run(string.Empty).Select(p => p.Source));
        }

        [Test]
        public void Run_TwoFilesWithOneId_ErrorsNameTheSecondFile()
        {
            GoodAsset[] goods = { NewGood(GoodId), NewGood(GoodId, "good_copy") };
            NewCatalog(CatalogName, goods, new DecorAsset[0]);

            // Its name differs from the ID, and the ID is a duplicate.
            CollectionAssert.AreEqual(new[] { "good_copy", "good_copy" }, Run(string.Empty).Select(p => p.Source));
        }

        [Test]
        public void Run_AssetWithoutItsScript_OneError()
        {
            NewCleanData();
            string text = File.ReadAllText(PathOf(GoodId));
            string noScript = Regex.Replace(text, "(m_Script: .*guid: )[0-9a-f]{32}", "${1}" + new string('1', 32));
            Assert.AreNotEqual(text, noScript);
            File.WriteAllText(PathOf("lost_script"), noScript);
            AssetDatabase.ImportAsset(PathOf("lost_script"));

            AssertOneError(Run(string.Empty), "lost_script");
        }

        [Test]
        public void Run_NoShippedIdsFile_OneError()
        {
            NewCleanData();

            AssertOneError(Run(null), "shipped_ids.txt");
        }

        [Test]
        public void Run_UnknownShippedId_OneError()
        {
            NewCleanData();

            AssertOneError(Run("good_lost"), "good_lost");
        }

        [TestCase(0, 1)]
        [TestCase(-1, 1)]
        [TestCase((int)PlaceableCells.Floor | 4, 1)]
        [TestCase((int)PlaceableCells.Floor, 0)]
        [TestCase((int)PlaceableCells.Alley, 0)]
        [TestCase((int)(PlaceableCells.Floor | PlaceableCells.Alley), 0)]
        public void Run_AllowedCells_ErrorOnlyForEmptyOrUnknown(int cells, int errorCount)
        {
            DecorAsset decor = NewDecor(DecorId);
            NewCatalog(CatalogName, new GoodAsset[0], new[] { decor });
            Set(decor, "_allowedCells", p => p.intValue = cells);

            List<DataProblem> problems = Run(string.Empty);

            Assert.AreEqual(errorCount, problems.Count);
            Assert.IsTrue(problems.All(p => p.Severity == Severity.Error && p.Source == DecorId));
        }

        [TestCase("")]
        [TestCase("\n\ngood_a\n\n")]
        [TestCase("good_a\r\n\r\ndecor_a\r\n")]
        public void Run_ShippedIdsAllListed_NoProblem(string shippedIds)
        {
            NewCleanData();

            Assert.IsEmpty(Run(shippedIds));
        }

        [Test]
        public void Run_ShippedIdOfDiscontinuedItem_NoProblem()
        {
            GoodAsset good = NewGood(GoodId);
            NewCatalog(CatalogName, new[] { good }, new DecorAsset[0]);
            Set(good, "_discontinued", p => p.boolValue = true);

            Assert.IsEmpty(Run(GoodId));
        }

        [Test]
        public void Run_ShippedIdOfBrokenItem_OneError()
        {
            GoodAsset good = NewGood(GoodId);
            NewCatalog(CatalogName, new[] { good }, new DecorAsset[0]);
            SetPrices(good, 3, 3);

            AssertOneError(Run(GoodId), "sell price");
        }

        [Test]
        public void Run_ShippedIdsWithSpacesAndOneLost_OneErrorForTheLostOne()
        {
            NewCleanData();

            AssertOneError(Run(" good_a \r\n\r\ngood_lost\r\n"), "good_lost");
        }

        [TestCase(50, 51, 6, 0)]
        [TestCase(3, 9, 6, 0)]
        [TestCase(3, 5, 4, 0)]
        [TestCase(3, 5, 12, 0)]
        [TestCase(51, 52, 6, 1)]
        [TestCase(3, 10, 6, 1)]
        [TestCase(3, 5, 3, 1)]
        [TestCase(3, 5, 13, 1)]
        public void Run_GoodNumbers_WarnsOutsideTheSafeRange(int buy, int sell, int units, int warningCount)
        {
            GoodAsset good = NewGood(GoodId);
            NewCatalog(CatalogName, new[] { good }, new DecorAsset[0]);
            SetPrices(good, buy, sell);
            Set(good, "_unitsPerBox", p => p.intValue = units);

            AssertWarnings(Run(string.Empty), GoodId, warningCount);
        }

        [TestCase(20, 0)]
        [TestCase(2000, 0)]
        [TestCase(19, 1)]
        [TestCase(2001, 1)]
        public void Run_DecorPrice_WarnsOutsideTheSafeRange(int price, int warningCount)
        {
            DecorAsset decor = NewDecor(DecorId);
            NewCatalog(CatalogName, new GoodAsset[0], new[] { decor });
            Set(decor, "_buyPrice", p => p.intValue = price);

            AssertWarnings(Run(string.Empty), DecorId, warningCount);
        }

        [Test]
        public void Run_ItemWithAnError_NoRangeWarning()
        {
            GoodAsset good = NewGood(GoodId);
            NewCatalog(CatalogName, new[] { good }, new DecorAsset[0]);
            Set(good, "_unitsPerBox", p => p.intValue = 25);

            List<DataProblem> problems = Run(string.Empty);

            Assert.AreEqual(1, problems.Count);
            AssertOneError(problems, "units per box");
        }

        [Test]
        public void Run_DecorWithBadCellsAndLowPrice_NoRangeWarning()
        {
            DecorAsset decor = NewDecor(DecorId);
            NewCatalog(CatalogName, new GoodAsset[0], new[] { decor });
            Set(decor, "_allowedCells", p => p.intValue = 0);
            Set(decor, "_buyPrice", p => p.intValue = 19);

            List<DataProblem> problems = Run(string.Empty);

            Assert.AreEqual(1, problems.Count);
            AssertOneError(problems, "allowed cells");
        }

        // AC-3

        [Test]
        public void ThrowIfAnyError_TwoErrors_ThrowsOnceWithBothIds()
        {
            GoodAsset good = NewGood(GoodId);
            DecorAsset decor = NewDecor(DecorId);
            NewCatalog(CatalogName, new[] { good }, new[] { decor });
            SetPrices(good, 3, 3);
            Set(decor, "_buyPrice", p => p.intValue = 0);

            var thrown = Assert.Throws<BuildFailedException>(
                () => DataCheckBeforeBuild.ThrowIfAnyError(() => Run(string.Empty)));

            StringAssert.Contains(GoodId, thrown.Message);
            StringAssert.Contains(DecorId, thrown.Message);
        }

        [Test]
        public void ThrowIfAnyError_OnlyAWarning_LogsItAndDoesNotThrow()
        {
            GoodAsset good = NewGood(GoodId);
            NewCatalog(CatalogName, new[] { good }, new DecorAsset[0]);
            SetPrices(good, 3, 10);
            LogAssert.Expect(LogType.Warning, new Regex("^Data check: good_a: sell price"));

            Assert.DoesNotThrow(() => DataCheckBeforeBuild.ThrowIfAnyError(() => Run(string.Empty)));
        }

        // AC-4

        [Test]
        public void ThrowIfAnyError_CheckThrows_ThrowsBuildFailedWithTypeAndMessage()
        {
            var thrown = Assert.Throws<BuildFailedException>(
                () => DataCheckBeforeBuild.ThrowIfAnyError(
                    () => throw new InvalidOperationException("boom")));

            StringAssert.Contains(nameof(InvalidOperationException), thrown.Message);
            StringAssert.Contains("boom", thrown.Message);
        }

        [Test]
        public void ThrowIfAnyError_TuningCheckThrows_ThrowsBuildFailedWithTypeAndMessage()
        {
            NewCleanData();
            Create<ThrowingTuningAsset>("Throwing");

            var thrown = Assert.Throws<BuildFailedException>(
                () => DataCheckBeforeBuild.ThrowIfAnyError(() => Run(string.Empty)));

            StringAssert.Contains(nameof(InvalidOperationException), thrown.Message);
            StringAssert.Contains(ThrowingTuningAsset.FailureMessage, thrown.Message);
        }

        // Rules 13 and 17 of design/gdd/asmr-audio.md: a missing sound stops the build.
        [Test]
        public void ThrowIfAnyError_EmptySoundBank_StopsTheBuild()
        {
            NewCleanData();
            Create<SoundBankAsset>("SoundBank");

            var thrown = Assert.Throws<BuildFailedException>(
                () => DataCheckBeforeBuild.ThrowIfAnyError(() => Run(string.Empty)));

            StringAssert.Contains("the mixer is not set", thrown.Message);
        }

        // Unlocks story 001

        [Test]
        public void Run_PackNotInTheCatalog_OneError()
        {
            NewCleanData();
            NewPack("pack_extra");

            AssertOneError(Run(string.Empty), "pack_extra");
        }

        [Test]
        public void Run_PackFileRenamed_OneError()
        {
            NewPackedData();
            Assert.IsEmpty(AssetDatabase.RenameAsset(PathOf("pack_a"), "pack_other"));

            AssertOneError(Run(string.Empty), "pack_other");
        }

        // An item keeps the pack it was shipped with, or becomes open for everybody.
        [TestCase("good_e = pack_a", 0)]
        [TestCase("good_e=pack_a\r\ngood_a", 0)]
        [TestCase("good_a = pack_a", 0)]
        [TestCase("good_e", 1)]
        [TestCase("good_e = pack_lost", 2)]
        public void Run_ShippedItemAndItsPack_ErrorWhenItMovedIntoAPack(string shippedIds, int errorCount)
        {
            NewPackedData();

            List<DataProblem> problems = Run(shippedIds);

            Assert.AreEqual(errorCount, problems.Count, string.Join("\n", problems.Select(p => p.Message)));
        }

        // Four open goods and good_e in pack_a.
        private void NewPackedData()
        {
            GoodAsset[] goods = new[] { "good_a", "good_b", "good_c", "good_d", "good_e" }.Select(id => NewGood(id)).ToArray();
            PackAsset pack = NewPack("pack_a");
            Set(goods[4], "_pack", p => p.objectReferenceValue = pack);
            SetList(NewCatalog(CatalogName, goods, new DecorAsset[0]), "_packs", new[] { pack });
        }

        private PackAsset NewPack(string id)
        {
            PackAsset pack = ScriptableObject.CreateInstance<PackAsset>();
            Set(pack, "_id", p => p.stringValue = id);
            Set(pack, "_shortName", p => p.stringValue = "Bộ");
            Set(pack, "_price", p => p.intValue = 100);
            return Save(pack, id);
        }

        private static void AssertOneError(List<DataProblem> problems, string mention)
        {
            string[] errors = problems.Where(p => p.Severity == Severity.Error)
                .Select(p => p.Source + ": " + p.Message)
                .ToArray();

            Assert.AreEqual(1, errors.Length, string.Join("\n", errors));
            StringAssert.Contains(mention, errors[0]);
        }

        private static void AssertWarnings(List<DataProblem> problems, string source, int count)
        {
            Assert.AreEqual(count, problems.Count, string.Join("\n", problems.Select(p => p.Message)));
            Assert.IsTrue(problems.All(p => p.Severity == Severity.Warning && p.Source == source));
        }

        private List<DataProblem> Run(string shippedIds) => DataCheck.Run(_folder, shippedIds);

        private void CheckAndRecord(string folder, string shippedIds)
        {
            // The test reads every log itself, so an error log must not fail it on its own.
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += Record;
            DataCheckMenu.CheckAndLog(folder, shippedIds);
            Application.logMessageReceived -= Record;
        }

        private void Record(string text, string stackTrace, LogType type) => _logs.Add((type, text));

        // One good and one decor item that pass every check.
        private ItemCatalogAsset NewCleanData() =>
            NewCatalog(CatalogName, new[] { NewGood(GoodId) }, new[] { NewDecor(DecorId) });

        private GoodAsset NewGood(string id, string fileName = null)
        {
            GoodAsset asset = ScriptableObject.CreateInstance<GoodAsset>();
            GoodSource sample = CatalogSamples.Good(id);
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
            Set(asset, "_id", p => p.stringValue = sample.Id);
            Set(asset, "_shortName", p => p.stringValue = sample.ShortName);
            SetPrices(asset, sample.BuyPrice, sample.SellPrice);
            Set(asset, "_unitsPerBox", p => p.intValue = sample.UnitsPerBox);
            Set(asset, "_icon", p => p.objectReferenceValue = icon);
            Set(asset, "_soundMaterial", p => p.intValue = (int)SoundMaterial.Can);
            return Save(asset, fileName ?? id);
        }

        private DecorAsset NewDecor(string id)
        {
            DecorAsset asset = ScriptableObject.CreateInstance<DecorAsset>();
            DecorSource sample = CatalogSamples.Decor(id);
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
            Set(asset, "_id", p => p.stringValue = sample.Id);
            Set(asset, "_shortName", p => p.stringValue = sample.ShortName);
            Set(asset, "_buyPrice", p => p.intValue = sample.BuyPrice);
            Set(asset, "_icon", p => p.objectReferenceValue = icon);
            Set(asset, "_model", p => p.objectReferenceValue = CubeMesh());
            return Save(asset, id);
        }

        private ItemCatalogAsset NewCatalog(string name, GoodAsset[] goods, DecorAsset[] decors)
        {
            ItemCatalogAsset catalog = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            SetList(catalog, "_goods", goods);
            SetList(catalog, "_decors", decors);
            Set(catalog, "_fallbackModel", p => p.objectReferenceValue = CubeMesh());
            return Save(catalog, name);
        }

        private T Create<T>(string name) where T : ScriptableObject => Save(ScriptableObject.CreateInstance<T>(), name);

        // Once, with every field filled: each write to the disk is slow.
        private T Save<T>(T asset, string name) where T : ScriptableObject
        {
            AssetDatabase.CreateAsset(asset, PathOf(name));
            return asset;
        }

        private string PathOf(string name) => _folder + "/" + name + ".asset";

        private static Mesh CubeMesh() => Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        private static void SetPrices(GoodAsset good, int buy, int sell)
        {
            Set(good, "_buyPrice", p => p.intValue = buy);
            Set(good, "_sellPrice", p => p.intValue = sell);
        }

        private static void SetList(Object target, string field, IReadOnlyList<Object> items) =>
            Set(target, field, p =>
            {
                p.arraySize = items.Count;
                for (int i = 0; i < items.Count; i++)
                {
                    p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }
            });

        // Saved at once, so a later import cannot bring the old numbers back.
        private static void Set(Object target, string field, Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            write(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (EditorUtility.IsPersistent(target)) AssetDatabase.SaveAssetIfDirty(target);
        }
    }
}
