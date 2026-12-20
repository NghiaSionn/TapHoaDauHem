using System.IO;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.Data;
using TapHoa.Tests.EditMode.Fakes;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Data
{
    /// <summary>
    /// AC-2 to AC-4 of app-shell story 008, on assets saved in a temporary folder. SampleTuning throws for a
    /// price that breaks the rule, so a test with such a price also proves that the asset was not read.
    /// </summary>
    public class TunedReloadTests
    {
        private const string TempFolderName = "TunedReloadTestsTemp";
        private const string TempFolder = "Assets/" + TempFolderName;
        private const int ChecksPerEdit = 3;

        private const int StartPrice = 10;
        private const int NewPrice = 20;
        private const int LaterPrice = 30;
        private const int BrokenPrice = SampleTuning.MinPrice - 1;
        private const int OtherBrokenPrice = SampleTuning.MinPrice - 2;
        private const int UnusualPrice = SampleTuning.MaxUsualPrice + 1;

        private string _firstName;
        private string _secondName;
        private FakeLog _log;
        private SampleTuningAsset _asset;
        private TunedValue<SampleTuning> _tuned;

        [SetUp]
        public void SetUp()
        {
            // A run that was cut off leaves the folder behind, and CreateFolder would then pick another name.
            AssetDatabase.DeleteAsset(TempFolder);
            AssetDatabase.CreateFolder("Assets", TempFolderName);

            // Unity remembers an earlier asset of the same name, so no two tests share one.
            string test = TestContext.CurrentContext.Test.MethodName;
            _firstName = test + "_First";
            _secondName = test + "_Second";
            _log = new FakeLog();
            _asset = CreateSavedAsset(_firstName);
            _tuned = new TunedValue<SampleTuning>(_asset);
        }

        [TearDown]
        public void TearDown()
        {
            Undo.ClearUndo(_asset);
            AssetDatabase.DeleteAsset(TempFolder);
        }

        [Test]
        public void RereadIfChanged_EditSaveEditUndo_FollowsTheAsset()
        {
            Edit(NewPrice);
            _tuned.RereadIfChanged(_log);
            Assert.AreEqual(NewPrice, _tuned.Value.Price, "After the first edit");

            AssetDatabase.SaveAssetIfDirty(_asset);
            _tuned.RereadIfChanged(_log);
            Assert.AreEqual(NewPrice, _tuned.Value.Price, "After saving");

            Edit(LaterPrice);
            _tuned.RereadIfChanged(_log);
            Assert.AreEqual(LaterPrice, _tuned.Value.Price, "After the edit that follows the save");

            Undo.PerformUndo();
            _tuned.RereadIfChanged(_log);
            Assert.AreEqual(NewPrice, _asset.Read().Price, "Undo did not change the asset");
            Assert.AreEqual(NewPrice, _tuned.Value.Price, "After undo");
        }

        [Test]
        public void RereadIfChanged_NothingChanged_KeepsTheSameObject()
        {
            SampleTuning before = _tuned.Value;

            _tuned.RereadIfChanged(_log);

            Assert.AreSame(before, _tuned.Value);
        }

        [Test]
        public void RereadIfChanged_RuleBroken_KeepsOldNumbersAndLogsOncePerEdit()
        {
            SampleTuning before = _tuned.Value;

            Edit(BrokenPrice);
            RereadSeveralTimes();

            Assert.AreSame(before, _tuned.Value);
            Assert.AreEqual(1, _log.Errors.Count);
            StringAssert.Contains(_firstName, _log.Errors[0]);

            Edit(OtherBrokenPrice);
            RereadSeveralTimes();

            Assert.AreSame(before, _tuned.Value);
            Assert.AreEqual(2, _log.Errors.Count);
        }

        [Test]
        public void RereadIfChanged_RuleFixed_TakesNewNumbers()
        {
            Edit(BrokenPrice);
            _tuned.RereadIfChanged(_log);

            Edit(NewPrice);
            _tuned.RereadIfChanged(_log);

            Assert.AreEqual(NewPrice, _tuned.Value.Price);
            Assert.AreEqual(1, _log.Errors.Count);
        }

        [Test]
        public void RereadIfChanged_OnlyWarning_TakesNewNumbersAndLogsOneWarning()
        {
            Edit(UnusualPrice);
            RereadSeveralTimes();

            Assert.AreEqual(UnusualPrice, _tuned.Value.Price);
            Assert.AreEqual(1, _log.Warnings.Count);
            StringAssert.Contains(_firstName, _log.Warnings[0]);
            Assert.IsEmpty(_log.Errors);
        }

        [Test]
        public void LoadFromDisk_FilesChangedOnDisk_BothTakeNewNumbers()
        {
            SampleTuningAsset second = CreateSavedAsset(_secondName);
            var secondTuned = new TunedValue<SampleTuning>(second);
            WritePriceToDisk(_firstName, NewPrice);
            WritePriceToDisk(_secondName, LaterPrice);

            ReloadTuningMenu.LoadFromDisk(TempFolder);
            _tuned.Reread(_log);
            secondTuned.Reread(_log);

            Assert.AreEqual(NewPrice, _tuned.Value.Price);
            Assert.AreEqual(LaterPrice, secondTuned.Value.Price);
        }

        [Test]
        public void LoadFromDisk_UnsavedEditAndFileChanged_NumbersOnDiskWin()
        {
            WritePriceToDisk(_firstName, LaterPrice);

            AssertDiskWinsOverUnsavedEdit(LaterPrice);
        }

        // The file is the same as at the last import, so Unity could decide that there is nothing to load.
        [Test]
        public void LoadFromDisk_UnsavedEditAndFileNotChanged_NumbersOnDiskWin()
        {
            AssertDiskWinsOverUnsavedEdit(StartPrice);
        }

        [Test]
        public void LoadFromDisk_DirtyCountZeroBeforeAndAfter_TakesNewNumbers()
        {
            WritePriceToDisk(_firstName, NewPrice);
            Assert.AreEqual(0, EditorUtility.GetDirtyCount(_asset), "Before");

            ReloadTuningMenu.LoadFromDisk(TempFolder);
            Assert.AreEqual(0, EditorUtility.GetDirtyCount(_asset), "After");
            _tuned.Reread(_log);

            Assert.AreEqual(NewPrice, _tuned.Value.Price);
        }

        [Test]
        public void LoadFromDisk_RuleBrokenOnDisk_KeepsOldNumbersAndLogsError()
        {
            SampleTuning before = _tuned.Value;
            WritePriceToDisk(_firstName, BrokenPrice);

            ReloadTuningMenu.LoadFromDisk(TempFolder);
            _tuned.Reread(_log);

            Assert.AreSame(before, _tuned.Value);
            Assert.AreEqual(1, _log.Errors.Count);
            StringAssert.Contains(_firstName, _log.Errors[0]);
        }

        // An import alone fails this one in some editor sessions.
        [Test]
        public void LoadFromDisk_AssetMadeAgainUnderTheSameName_TakesNewNumbers()
        {
            Edit(NewPrice);
            AssetDatabase.SaveAssetIfDirty(_asset);
            Undo.ClearUndo(_asset);
            AssetDatabase.DeleteAsset(PathOf(_firstName));
            _asset = CreateSavedAsset(_firstName);
            _tuned = new TunedValue<SampleTuning>(_asset);
            WritePriceToDisk(_firstName, NewPrice);

            ReloadTuningMenu.LoadFromDisk(TempFolder);
            _tuned.Reread(_log);

            Assert.AreEqual(NewPrice, _tuned.Value.Price);
        }

        [Test]
        public void LoadFromDisk_AssetOutsideTheFolder_KeepsItsUnsavedEdit()
        {
            Edit(NewPrice);

            ReloadTuningMenu.LoadFromDisk(TempFolder + "/Other");

            Assert.AreEqual(NewPrice, _asset.Read().Price);
        }

        [Test]
        public void Reread_AssetDeleted_KeepsOldNumbersAndLogsItsName()
        {
            SampleTuning before = _tuned.Value;
            AssetDatabase.DeleteAsset(PathOf(_firstName));
            Assert.IsTrue(_asset == null, "The asset is still there");

            _tuned.Reread(_log);
            RereadSeveralTimes();

            Assert.AreSame(before, _tuned.Value);
            Assert.AreEqual(1, _log.Errors.Count);
            StringAssert.Contains(_firstName, _log.Errors[0]);
        }

        [Test]
        public void Reload_NotPlaying_OnlyLoadsTheAssets()
        {
            WritePriceToDisk(_firstName, NewPrice);

            Assert.DoesNotThrow(() => ReloadTuningMenu.Reload(TempFolder));

            Assert.AreEqual(NewPrice, _asset.Read().Price);
        }

        private void AssertDiskWinsOverUnsavedEdit(int priceOnDisk)
        {
            Edit(NewPrice);
            _tuned.RereadIfChanged(_log);
            Assert.AreEqual(NewPrice, _tuned.Value.Price, "The unsaved edit was not read");

            ReloadTuningMenu.LoadFromDisk(TempFolder);
            _tuned.Reread(_log);
            Assert.AreEqual(priceOnDisk, _tuned.Value.Price);

            // Reread remembers the new count, so the next frame has nothing to do.
            SampleTuning afterReread = _tuned.Value;
            _tuned.RereadIfChanged(_log);
            Assert.AreSame(afterReread, _tuned.Value);
        }

        private static SampleTuningAsset CreateSavedAsset(string name)
        {
            var asset = ScriptableObject.CreateInstance<SampleTuningAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("_price").intValue = StartPrice;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, PathOf(name));
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        private static string PathOf(string name) => $"{TempFolder}/{name}.asset";

        /// <summary>Changes the file without Unity noticing, as git does.</summary>
        private static void WritePriceToDisk(string name, int price)
        {
            string path = PathOf(name);
            string text = File.ReadAllText(path);
            string line = $"_price: {StartPrice}";
            StringAssert.Contains(line, text);
            File.WriteAllText(path, text.Replace(line, $"_price: {price}"));
        }

        /// <summary>Edits the first asset as the Inspector does, as an undo step of its own.</summary>
        private void Edit(int price)
        {
            Undo.IncrementCurrentGroup();
            var serialized = new SerializedObject(_asset);
            serialized.FindProperty("_price").intValue = price;
            serialized.ApplyModifiedProperties();
        }

        private void RereadSeveralTimes()
        {
            for (int i = 0; i < ChecksPerEdit; i++)
            {
                _tuned.RereadIfChanged(_log);
            }
        }
    }
}
