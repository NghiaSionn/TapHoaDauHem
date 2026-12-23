using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Cameras
{
    /// <summary>AC-4 of camera story 001: the numbers of the camera and their checks.</summary>
    public class CameraTuningTests
    {
        private const string AssetPath = "Assets/TapHoa/Data/CameraTuning.asset";

        private static readonly string[] Fields =
        {
            "_pitch", "_height", "_back", "_baseFov", "_followRate", "_decorPitch", "_decorFitMargin",
        };

        [Test]
        public void Read_AssetOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<CameraTuningAsset>(AssetPath);
            Assert.IsNotNull(asset);
            var problems = new List<DataProblem>();
            asset.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(new[] { 50f, 6.6f, 5.4f, 60f, 5f, 64f, 0.04f }, Values(asset.Read()));
        }

        [Test]
        public void Read_DifferentNumbers_PutsEachInItsPlace()
        {
            float[] values = { 45f, 6f, 5.8f, 55f, 4f, 66f, 0.05f };

            CollectionAssert.AreEqual(values, Values(ReadTyped(values, out _)));
        }

        // Each number just outside its range, at its edges, and at the edges of its safe range.
        [TestCase("base field of view", 3, 29f, 30f, 45f, 65f, float.NaN, 65.1f)]
        [TestCase("follow rate", 4, 0.4f, 0.5f, 3f, 10f, 30f, 31f)]
        [TestCase("decor pitch", 5, 49f, 50f, 60f, 70f, 80f, 81f)]
        [TestCase("decor fit margin", 6, -0.01f, 0f, 0.02f, 0.1f, 0.2f, 0.21f)]
        public void Check_OneNumber_IsAnErrorOutsideItsRangeAndAWarningOutsideTheSafeRange(
            string label, int index, float below, float min, float safeMin, float safeMax, float max, float above)
        {
            AssertProblem(label, index, below, Severity.Error);
            AssertProblem(label, index, min, Severity.Warning);
            Assert.IsEmpty(CheckNumber(index, safeMin));
            Assert.IsEmpty(CheckNumber(index, safeMax));
            if (!float.IsNaN(max)) AssertProblem(label, index, max, Severity.Warning);
            AssertProblem(label, index, above, Severity.Error);
        }

        // These three belong together, so one alone also raises the warning about the middle of the picture.
        [TestCase("camera pitch", 0, 29f, Severity.Error)]
        [TestCase("camera pitch is outside 40", 0, 39f, Severity.Warning)]
        [TestCase("camera pitch is outside 40", 0, 61f, Severity.Warning)]
        [TestCase("camera pitch", 0, 81f, Severity.Error)]
        [TestCase("camera height", 1, 0.9f, Severity.Error)]
        [TestCase("camera height", 1, 21f, Severity.Error)]
        [TestCase("camera back", 2, 0.4f, Severity.Error)]
        [TestCase("camera back", 2, 21f, Severity.Error)]
        [TestCase("do not fit", 0, 45f, Severity.Warning)]
        [TestCase("do not fit", 0, 56f, Severity.Warning)]
        public void Check_PlayView_ReportsTheNumber(string message, int index, float value, Severity severity) =>
            Assert.IsTrue(CheckNumber(index, value)
                .Any(problem => problem.Severity == severity && problem.Message.Contains(message)));

        [TestCase(40f)]
        [TestCase(60f)]
        public void Check_PitchAtTheEdgeOfTheSafeRange_IsInside(float pitch) =>
            Assert.IsFalse(CheckNumber(0, pitch).Any(problem => problem.Message.Contains("is outside")));

        [TestCase(5.2f, 4.3f, 1)]
        [TestCase(5.5f, 4.5f, 0)]
        [TestCase(7.6f, 6.3f, 0)]
        [TestCase(8f, 6.6f, 1)]
        public void Check_DistanceOutside7To10_Warns(float height, float back, int warnings)
        {
            var problems = new List<DataProblem>();
            CameraTuning.Check(CameraSamples.Numbers(height: height, back: back), "Sample", problems);

            Assert.AreEqual(warnings, problems.Count);
            Assert.IsTrue(problems.All(problem =>
                problem.Severity == Severity.Warning && problem.Message.Contains("camera distance")));
        }

        private static void AssertProblem(string label, int index, float value, Severity severity)
        {
            DataProblem problem = CheckNumber(index, value).Single();
            Assert.AreEqual(severity, problem.Severity, $"{label} {value}");
            Assert.AreEqual("Sample", problem.Source);
            StringAssert.Contains(label, problem.Message);
        }

        private static List<DataProblem> CheckNumber(int index, float value)
        {
            float[] values = Values(CameraSamples.Numbers());
            values[index] = value;
            ReadTyped(values, out List<DataProblem> problems);
            return problems;
        }

        private static CameraTuning ReadTyped(float[] values, out List<DataProblem> problems)
        {
            var asset = ScriptableObject.CreateInstance<CameraTuningAsset>();
            asset.name = "Sample";
            var serialized = new SerializedObject(asset);
            for (int i = 0; i < Fields.Length; i++) serialized.FindProperty(Fields[i]).floatValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            problems = new List<DataProblem>();
            asset.Check(problems);
            CameraTuning tuning = asset.Read();
            Object.DestroyImmediate(asset);
            return tuning;
        }

        private static float[] Values(CameraTuning tuning) => new[]
        {
            tuning.Pitch, tuning.Height, tuning.Back, tuning.BaseFov, tuning.FollowRate, tuning.DecorPitch,
            tuning.DecorFitMargin,
        };
    }
}
