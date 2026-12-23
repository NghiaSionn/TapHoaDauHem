using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Clock
{
    /// <summary>AC-1 of day-night-clock story 005: the clock numbers and their checks.</summary>
    public class ClockTuningTests
    {
        private const string AssetPath = "Assets/TapHoa/Data/ClockTuning.asset";
        private const string SampleName = "SampleClock";

        [Test]
        public void Read_AssetOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ClockTuningAsset>(AssetPath);
            Assert.IsNotNull(asset);
            var problems = new List<DataProblem>();
            asset.Check(problems);

            ClockTuning tuning = asset.Read();

            Assert.IsEmpty(problems);
            Assert.AreEqual(80f, tuning.MorningHold);
            Assert.AreEqual(50f, tuning.AfternoonHold);
            Assert.AreEqual(50f, tuning.NightHold);
            Assert.AreEqual(20f, tuning.BlendLength);
            Assert.AreEqual(10f, tuning.AwayResetMinutes);
            Assert.AreEqual(0.25f, tuning.MaxDelta);
            Assert.AreEqual(1f, tuning.TimeScale);
            Assert.AreEqual(240f, tuning.DayLength);
        }

        [Test]
        public void Read_SevenDifferentNumbers_PutsEachInItsPlace()
        {
            var asset = ScriptableObject.CreateInstance<ClockTuningAsset>();
            var serialized = new SerializedObject(asset);
            string[] fields =
            {
                "_morningHold", "_afternoonHold", "_nightHold", "_blendLength", "_awayResetMinutes", "_maxDelta",
                "_timeScale",
            };
            float[] values = { 41f, 31f, 61f, 11f, 6f, 0.2f, 2f };
            for (int i = 0; i < fields.Length; i++) serialized.FindProperty(fields[i]).floatValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            ClockTuning tuning = asset.Read();
            Object.DestroyImmediate(asset);

            CollectionAssert.AreEqual(
                values,
                new[]
                {
                    tuning.MorningHold, tuning.AfternoonHold, tuning.NightHold, tuning.BlendLength,
                    tuning.AwayResetMinutes, tuning.MaxDelta, tuning.TimeScale,
                });
        }

        [Test]
        public void Marks_ThreeDifferentHolds_FollowTheOrderOfTheDay()
        {
            ClockTuning tuning = ClockSamples.Tuning(
                morningHold: 40f, afternoonHold: 30f, nightHold: 60f, blendLength: 10f);

            Assert.AreEqual(40f, tuning.AfternoonStart);
            Assert.AreEqual(80f, tuning.NightStart);
            Assert.AreEqual(150f, tuning.DawnStart);
            Assert.AreEqual(160f, tuning.DayLength);
        }

        // Each number just outside its range, just inside it, and at the edges of its safe range.
        [TestCase("morning", 19.9f, 20f, 40f, 150f, 200f, 200.1f)]
        [TestCase("afternoon", 19.9f, 20f, 30f, 120f, 200f, 200.1f)]
        [TestCase("night", 19.9f, 20f, 30f, 120f, 200f, 200.1f)]
        [TestCase("blend", 0.9f, 1f, 10f, 40f, 60f, 60.1f)]
        [TestCase("away", 0.9f, 1f, 5f, 60f, 120f, 120.1f)]
        [TestCase("time scale", 0.09f, 0.1f, 1f, 1f, 10f, 10.1f)]
        public void Check_OneNumber_IsAnErrorOutsideItsRangeAndAWarningOutsideTheSafeRange(
            string label, float below, float min, float safeMin, float safeMax, float max, float above)
        {
            AssertProblem(label, below, Severity.Error);
            AssertProblem(label, min, Severity.Warning);
            Assert.IsEmpty(CheckNumber(label, safeMin));
            Assert.IsEmpty(CheckNumber(label, safeMax));
            AssertProblem(label, max, Severity.Warning);
            AssertProblem(label, above, Severity.Error);
            AssertProblem(label, float.NaN, Severity.Error);
        }

        [Test]
        public void Check_MaxDelta_IsAnErrorOutsideItsRange()
        {
            AssertProblem("max delta", 0.09f, Severity.Error);
            Assert.IsEmpty(CheckNumber("max delta", 0.1f));
            Assert.IsEmpty(CheckNumber("max delta", 0.5f));
            AssertProblem("max delta", 0.51f, Severity.Error);
        }

        private static void AssertProblem(string label, float value, Severity severity)
        {
            List<DataProblem> problems = CheckNumber(label, value);

            Assert.AreEqual(1, problems.Count, $"{label} {value}");
            Assert.AreEqual(severity, problems[0].Severity, $"{label} {value}");
            Assert.AreEqual(SampleName, problems[0].Source);
            StringAssert.StartsWith(label, problems[0].Message);
        }

        private static List<DataProblem> CheckNumber(string label, float value)
        {
            ClockTuning tuning = label switch
            {
                "morning" => ClockSamples.Tuning(morningHold: value),
                "afternoon" => ClockSamples.Tuning(afternoonHold: value),
                "night" => ClockSamples.Tuning(nightHold: value),
                "blend" => ClockSamples.Tuning(blendLength: value),
                "away" => ClockSamples.Tuning(awayResetMinutes: value),
                "max delta" => ClockSamples.Tuning(maxDelta: value),
                _ => ClockSamples.Tuning(timeScale: value),
            };
            var problems = new List<DataProblem>();
            ClockTuning.Check(tuning, SampleName, problems);
            return problems;
        }
    }
}
