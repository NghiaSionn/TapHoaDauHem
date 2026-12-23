using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Save
{
    /// <summary>AC-5 of save-load story 003: the numbers of saving and their checks.</summary>
    public class SaveTuningTests
    {
        private static readonly string[] Fields =
        {
            "_autosaveInterval", "_minSaveGap", "_maxFileKilobytes", "_maxSaveMilliseconds",
            "_maxCaptureMilliseconds",
        };

        [Test]
        public void Read_AssetOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SaveTuningAsset>("Assets/TapHoa/Data/SaveTuning.asset");
            Assert.IsNotNull(asset);
            var problems = new List<DataProblem>();
            asset.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(new[] { 30f, 1f, 20f, 50f, 5f }, Numbers(asset.Read()));
        }

        [Test]
        public void Read_FiveDifferentNumbers_PutsEachInItsPlace()
        {
            var asset = ScriptableObject.CreateInstance<SaveTuningAsset>();
            var serialized = new SerializedObject(asset);
            float[] values = { 16f, 2f, 11f, 21f, 3f };
            for (int i = 0; i < Fields.Length; i++) serialized.FindProperty(Fields[i]).floatValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            float[] read = Numbers(asset.Read());
            Object.DestroyImmediate(asset);

            CollectionAssert.AreEqual(values, read);
        }

        [TestCase(0, 15f, 120f, "autosave interval")]
        [TestCase(1, 0.5f, 5f, "min save gap")]
        [TestCase(2, 10f, 100f, "max file kilobytes")]
        [TestCase(3, 20f, 100f, "max save milliseconds")]
        [TestCase(4, 2f, 10f, "max capture milliseconds")]
        public void Check_EachNumber_IsAnErrorOnlyOutsideItsRange(int index, float min, float max, string label)
        {
            Assert.IsEmpty(Check(index, min));
            Assert.IsEmpty(Check(index, max));
            foreach (float bad in new[] { min - 0.01f, max + 0.01f, float.NaN })
            {
                DataProblem problem = Check(index, bad).Single();
                Assert.AreEqual(Severity.Error, problem.Severity);
                StringAssert.StartsWith(label, problem.Message);
                Assert.AreEqual("Sample", problem.Source);
            }
        }

        private static List<DataProblem> Check(int index, float value)
        {
            float[] n = { 30f, 1f, 20f, 50f, 5f };
            n[index] = value;
            var problems = new List<DataProblem>();
            SaveTuning.Check(new SaveTuning(n[0], n[1], n[2], n[3], n[4]), "Sample", problems);
            return problems;
        }

        private static float[] Numbers(SaveTuning t) => new[]
        {
            t.AutosaveInterval, t.MinSaveGap, t.MaxFileKilobytes, t.MaxSaveMilliseconds, t.MaxCaptureMilliseconds,
        };
    }
}
