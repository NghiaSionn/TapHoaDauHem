using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>AC-4 of shop-layout story 001: the numbers that several systems share.</summary>
    public class SharedTuningTests
    {
        private const string AssetPath = "Assets/TapHoa/Data/SharedTuning.asset";

        [Test]
        public void Read_AssetOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SharedTuningAsset>(AssetPath);
            Assert.IsNotNull(asset);
            var problems = new List<DataProblem>();
            asset.Check(problems);

            SharedTuning tuning = asset.Read();

            Assert.IsEmpty(problems);
            Assert.AreEqual(10, tuning.NewHearts);
            Assert.AreEqual(2, tuning.HeartMoveCells);
            Assert.AreEqual(3, tuning.DecorPathCost);
            Assert.AreEqual(0.5f, tuning.PathClearance);
            Assert.AreEqual(150, tuning.MaxOwnedDecor);
            Assert.AreEqual(0.5f, tuning.DecorTransitionTime);
            Assert.AreEqual(112f, tuning.TrayHeight);
            Assert.AreEqual(0.25f, tuning.FlyTime);
            Assert.AreEqual(12f, tuning.DragThreshold);
        }

        [Test]
        public void Read_DifferentNumbers_PutsEachInItsPlace()
        {
            var asset = ScriptableObject.CreateInstance<SharedTuningAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("_newHearts").intValue = 7;
            serialized.FindProperty("_heartMoveCells").intValue = 3;
            serialized.FindProperty("_decorPathCost").intValue = 5;
            serialized.FindProperty("_pathClearance").floatValue = 0.4f;
            serialized.FindProperty("_maxOwnedDecor").intValue = 99;
            serialized.FindProperty("_decorTransitionTime").floatValue = 0.6f;
            serialized.FindProperty("_trayHeight").floatValue = 90f;
            serialized.FindProperty("_flyTime").floatValue = 0.3f;
            serialized.FindProperty("_dragThreshold").floatValue = 9f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SharedTuning tuning = asset.Read();
            Object.DestroyImmediate(asset);

            Assert.AreEqual(7, tuning.NewHearts);
            Assert.AreEqual(3, tuning.HeartMoveCells);
            Assert.AreEqual(5, tuning.DecorPathCost);
            Assert.AreEqual(0.4f, tuning.PathClearance);
            Assert.AreEqual(99, tuning.MaxOwnedDecor);
            Assert.AreEqual(0.6f, tuning.DecorTransitionTime);
            Assert.AreEqual(90f, tuning.TrayHeight);
            Assert.AreEqual(0.3f, tuning.FlyTime);
            Assert.AreEqual(9f, tuning.DragThreshold);
        }

        [Test]
        public void Check_AssetWithABrokenNumber_ReportsIt()
        {
            var asset = ScriptableObject.CreateInstance<SharedTuningAsset>();
            asset.name = "Broken";
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("_decorPathCost").intValue = -1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var problems = new List<DataProblem>();

            asset.Check(problems);
            Object.DestroyImmediate(asset);

            Assert.AreEqual("Broken", problems.Single().Source);
            Assert.AreEqual(Severity.Error, problems.Single().Severity);
        }

        // An error, a warning on each side of the safe range, and its two edges.
        [TestCase("new hearts", 0f, 1f, 15f, 16f)]
        [TestCase("heart move cells", 0f, 1f, 4f, 5f)]
        [TestCase("decor path cost", -1f, 0f, 8f, 9f)]
        [TestCase("path clearance", -0.1f, 0.3f, 0.7f, 0.71f)]
        [TestCase("max owned decor", 0f, 80f, 200f, 201f)]
        [TestCase("decor transition time", -0.1f, 0.3f, 0.8f, 0.81f)]
        [TestCase("tray height", -1f, 72f, 160f, 161f)]
        [TestCase("fly time", -0.1f, 0.15f, 0.4f, 0.41f)]
        [TestCase("drag threshold", 0f, 8f, 20f, 21f)]
        public void Check_EdgesOfEachRange_GiveTheRightLevel(
            string label, float broken, float safeMin, float safeMax, float unsafeValue)
        {
            CollectionAssert.AreEqual(new[] { Severity.Error }, LevelsOf(label, broken));
            CollectionAssert.IsEmpty(LevelsOf(label, safeMin));
            CollectionAssert.IsEmpty(LevelsOf(label, safeMax));
            CollectionAssert.AreEqual(new[] { Severity.Warning }, LevelsOf(label, unsafeValue));
        }

        [TestCase("path clearance", 0.29f)]
        [TestCase("max owned decor", 79f)]
        [TestCase("decor transition time", 0.29f)]
        [TestCase("tray height", 71f)]
        [TestCase("fly time", 0.14f)]
        [TestCase("drag threshold", 7f)]
        public void Check_BelowTheSafeRange_Warns(string label, float value) =>
            CollectionAssert.AreEqual(new[] { Severity.Warning }, LevelsOf(label, value));

        [TestCase("new hearts", 100f)]
        [TestCase("heart move cells", 17f)]
        [TestCase("decor path cost", 101f)]
        [TestCase("path clearance", 0.76f)]
        [TestCase("max owned decor", 1001f)]
        [TestCase("decor transition time", 2.1f)]
        [TestCase("tray height", 201f)]
        [TestCase("fly time", 2.1f)]
        [TestCase("drag threshold", 101f)]
        public void Check_AboveTheOuterRange_IsAnError(string label, float value) =>
            CollectionAssert.AreEqual(new[] { Severity.Error }, LevelsOf(label, value));

        private static Severity[] LevelsOf(string label, float value)
        {
            int Pick(string name, int normal) => name == label ? (int)value : normal;
            var tuning = new SharedTuning(
                Pick("new hearts", 10), Pick("heart move cells", 2), Pick("decor path cost", 3),
                label == "path clearance" ? value : 0.5f, Pick("max owned decor", 150),
                label == "decor transition time" ? value : 0.5f, label == "tray height" ? value : 112f,
                label == "fly time" ? value : 0.25f, label == "drag threshold" ? value : 12f);
            var problems = new List<DataProblem>();
            SharedTuning.Check(tuning, "Sample", problems);
            foreach (DataProblem problem in problems)
            {
                Assert.AreEqual("Sample", problem.Source);
                StringAssert.Contains(label, problem.Message);
            }

            return problems.Select(problem => problem.Severity).ToArray();
        }
    }
}
