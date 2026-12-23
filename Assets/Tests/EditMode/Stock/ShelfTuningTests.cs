using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Stock
{
    /// <summary>The numbers of the shelves.</summary>
    public class ShelfTuningTests
    {
        private const string AssetPath = "Assets/TapHoa/Data/ShelfTuning.asset";

        [Test]
        public void Read_AssetOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ShelfTuningAsset>(AssetPath);
            Assert.IsNotNull(asset);
            var problems = new List<DataProblem>();
            asset.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(new[] { 12, 6, 3, 3 }, Values(asset.Read()));
        }

        [Test]
        public void Read_DifferentNumbers_PutsEachInItsPlace()
        {
            var asset = ScriptableObject.CreateInstance<ShelfTuningAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("_capacity").intValue = 10;
            serialized.FindProperty("_slotsPerRow").intValue = 5;
            serialized.FindProperty("_lowStock").intValue = 2;
            serialized.FindProperty("_startStock").intValue = 4;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            int[] values = Values(asset.Read());
            Object.DestroyImmediate(asset);

            CollectionAssert.AreEqual(new[] { 10, 5, 2, 4 }, values);
        }

        // Safe.
        [TestCase(6, 6, 3, 3, null)]
        [TestCase(24, 8, 4, 6, null)]
        [TestCase(12, 4, 2, 0, null)]

        // Unusual.
        [TestCase(5, 5, 3, 3, "Warning shelf capacity")]
        [TestCase(30, 6, 3, 3, "Warning shelf capacity")]
        [TestCase(12, 3, 3, 3, "Warning slots per row")]
        [TestCase(18, 9, 3, 3, "Warning slots per row")]
        [TestCase(12, 6, 1, 3, "Warning low stock")]
        [TestCase(12, 6, 5, 3, "Warning low stock")]
        [TestCase(12, 6, 3, 7, "Warning start stock")]

        // Broken.
        [TestCase(12, 5, 3, 3, "Error the last row")]
        [TestCase(12, 6, 0, 3, "Error low stock")]
        [TestCase(12, 6, 3, -1, "Error start stock")]
        [TestCase(12, 0, 3, 3, "Error slots per row")]
        [TestCase(54, 6, 3, 3, "Error shelf capacity")]
        [TestCase(6, 6, 7, 3, "Error low stock is more")]
        [TestCase(6, 6, 3, 7, "Error start stock is more")]
        public void Check_Numbers_ReportsWhatIsWrong(int capacity, int perRow, int low, int start, string expected)
        {
            var problems = new List<DataProblem>();

            ShelfTuning.Check(new ShelfTuning(capacity, perRow, low, start), "Sample", problems);

            if (expected == null) Assert.IsEmpty(problems);
            else Assert.IsTrue(problems.Any(p => $"{p.Severity} {p.Message}".StartsWith(expected)), expected);
        }

        private static int[] Values(ShelfTuning tuning) =>
            new[] { tuning.Capacity, tuning.SlotsPerRow, tuning.LowStock, tuning.StartStock };
    }
}
