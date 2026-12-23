using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Control
{
    /// <summary>Shopkeeper-control story 001: the numbers of the shopkeeper and their checks.</summary>
    public class ShopkeeperTuningTests
    {
        private const string AssetPath = "Assets/TapHoa/Data/ShopkeeperTuning.asset";

        private static readonly string[] Fields =
        {
            "_maxSpeed", "_stickRadius", "_edgeGuard", "_deadZone", "_fullTilt", "_accelTime", "_stopTime", "_turnRate",
            "_stepHzMin", "_stepHzMax", "_bodyRadius", "_squashAmount", "_squashTime",
        };

        // AC-1

        [Test]
        public void Read_AssetOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ShopkeeperTuningAsset>(AssetPath);
            Assert.IsNotNull(asset);
            var problems = new List<DataProblem>();
            asset.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(
                new[] { 3.6f, 56f, 16f, 0.1f, 0.5f, 0.08f, 0.06f, 720f, 2.2f, 3.4f, 0.3f, 0.08f, 0.15f },
                Values(asset.Read()));
        }

        [Test]
        public void Read_DifferentNumbers_PutsEachInItsPlace()
        {
            float[] values = { 3f, 50f, 10f, 0.12f, 0.6f, 0.1f, 0.05f, 600f, 2f, 3f, 0.25f, 0.05f, 0.2f };

            CollectionAssert.AreEqual(values, Values(ReadTyped(values, out _)));
        }

        // AC-2. Each number just outside its range, just inside it, and at the edges of its safe range.

        [TestCase("max speed", 0, 2.49f, 2.5f, 2.8f, 4.5f, 5f, 5.01f)]
        [TestCase("stick radius", 1, 39.9f, 40f, 44f, 72f, 80f, 80.1f)]
        [TestCase("dead zone", 3, 0.049f, float.NaN, 0.05f, 0.2f, 0.25f, 0.251f)]
        [TestCase("turn rate", 7, 359f, 360f, 480f, 1080f, 1440f, 1441f)]
        [TestCase("slowest steps", 8, 1.49f, 1.5f, 1.8f, 3f, float.NaN, 3.01f)]
        [TestCase("fastest steps", 9, 2.49f, 2.5f, 2.8f, 4.2f, 4.5f, 4.51f)]
        [TestCase("body radius", 10, 0.04f, 0.05f, 0.2f, 0.35f, float.NaN, 0.351f)]
        [TestCase("edge guard", 2, -0.1f, float.NaN, 0f, 32f, float.NaN, 32.1f)]
        [TestCase("squash amount", 11, -0.01f, 0f, 0.04f, 0.12f, 0.5f, 0.51f)]
        public void Check_OneNumber_IsAnErrorOutsideItsRangeAndAWarningOutsideTheSafeRange(
            string label, int index, float below, float min, float safeMin, float safeMax, float max, float above)
        {
            AssertProblem(label, index, below, Severity.Error);
            if (!float.IsNaN(min)) AssertProblem(label, index, min, Severity.Warning);
            Assert.IsEmpty(CheckNumber(index, safeMin));
            Assert.IsEmpty(CheckNumber(index, safeMax));
            if (!float.IsNaN(max)) AssertProblem(label, index, max, Severity.Warning);
            AssertProblem(label, index, above, Severity.Error);
        }

        [TestCase("full tilt", 4, 0.8f, 1f, 1.01f)]
        [TestCase("acceleration time", 5, 0.2f, 0.3f, 0.31f)]
        [TestCase("stop time", 6, 0.15f, 0.3f, 0.31f)]
        [TestCase("squash time", 12, 0.5f, 1f, 1.01f)]
        public void Check_NumberThatIsRepairedWhenLow_IsAnErrorOnlyWhenHigh(
            string label, int index, float safeMax, float max, float above)
        {
            Assert.IsEmpty(CheckNumber(index, safeMax));
            AssertProblem(label, index, max, Severity.Warning);
            AssertProblem(label, index, above, Severity.Error);
            AssertProblem(label, index, 0f, Severity.Warning);
        }

        [Test]
        public void Check_LowTimes_WarnBelowTheSafeRange()
        {
            AssertProblem("acceleration time", 5, 0.039f, Severity.Warning);
            Assert.IsEmpty(CheckNumber(5, 0.04f));
            AssertProblem("stop time", 6, 0.029f, Severity.Warning);
            Assert.IsEmpty(CheckNumber(6, 0.03f));
        }

        [Test]
        public void Check_NotANumber_IsAnError([NUnit.Framework.Range(0, 12)] int index) =>
            Assert.IsTrue(CheckNumber(index, float.NaN).Any(problem => problem.Severity == Severity.Error));

        // AC-3

        [Test]
        public void Read_FullTiltAtTheDeadZone_IsRaisedWithAWarning()
        {
            float[] values = Values(ControlRig.Numbers(deadZone: 0.1f, fullTilt: 0.1f));

            ShopkeeperTuning tuning = ReadTyped(values, out List<DataProblem> problems);

            Assert.AreEqual(0.2f, tuning.FullTilt, 0.0001f);
            Assert.AreEqual(Severity.Warning, problems.Single().Severity);
            StringAssert.Contains("full tilt", problems.Single().Message);
        }

        [Test]
        public void Read_FullTiltBelowAnotherDeadZone_IsATenthOverIt() => Assert.AreEqual(
            0.3f, ReadTyped(Values(ControlRig.Numbers(deadZone: 0.2f, fullTilt: 0.2f)), out _).FullTilt, 0.0001f);

        [Test]
        public void Read_TimesJustAboveZero_AreRaised()
        {
            float[] values = Values(ControlRig.Numbers(accelTime: 0.005f, stopTime: 0.005f, squashTime: 0.005f));

            ShopkeeperTuning tuning = ReadTyped(values, out _);

            CollectionAssert.AreEqual(
                new[] { 0.01f, 0.01f, 0.01f }, new[] { tuning.AccelTime, tuning.StopTime, tuning.SquashTime });
        }

        [Test]
        public void Check_StepsThatSlowDownWithSpeed_IsAnError()
        {
            ReadTyped(Values(ControlRig.Numbers(stepHzMin: 3f, stepHzMax: 2.8f)), out List<DataProblem> problems);

            Assert.AreEqual(Severity.Error, problems.Single().Severity);
            StringAssert.Contains("faster", problems.Single().Message);
        }

        [Test]
        public void Read_TimesOfZero_AreRaisedWithOneWarningEach()
        {
            float[] values = Values(ControlRig.Numbers(accelTime: 0f, stopTime: 0f, squashTime: 0f));

            ShopkeeperTuning tuning = ReadTyped(values, out List<DataProblem> problems);

            Assert.AreEqual(0.01f, tuning.AccelTime);
            Assert.AreEqual(0.01f, tuning.StopTime);
            Assert.AreEqual(0.01f, tuning.SquashTime);
            Assert.AreEqual(3, problems.Count);
            Assert.IsTrue(problems.All(problem => problem.Severity == Severity.Warning));
        }

        private static ShopkeeperTuning ReadTyped(float[] values, out List<DataProblem> problems)
        {
            var asset = ScriptableObject.CreateInstance<ShopkeeperTuningAsset>();
            var serialized = new SerializedObject(asset);
            for (int i = 0; i < Fields.Length; i++) serialized.FindProperty(Fields[i]).floatValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            problems = new List<DataProblem>();
            asset.Check(problems);
            ShopkeeperTuning tuning = asset.Read();
            Object.DestroyImmediate(asset);
            return tuning;
        }

        private static void AssertProblem(string label, int index, float value, Severity severity)
        {
            DataProblem problem = CheckNumber(index, value).Single();
            Assert.AreEqual(severity, problem.Severity, $"{label} {value}");
            StringAssert.StartsWith(label, problem.Message);
            Assert.AreEqual("Sample", problem.Source);
        }

        private static List<DataProblem> CheckNumber(int index, float value)
        {
            float[] v = Values(ControlRig.Numbers());
            v[index] = value;
            var problems = new List<DataProblem>();
            ShopkeeperTuning.Check(
                new ShopkeeperTuning(
                    v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12]),
                "Sample", problems);
            return problems;
        }

        private static float[] Values(ShopkeeperTuning t) => new[]
        {
            t.MaxSpeed, t.StickRadius, t.EdgeGuard, t.DeadZone, t.FullTilt, t.AccelTime, t.StopTime, t.TurnRate,
            t.StepHzMin, t.StepHzMax, t.BodyRadius, t.SquashAmount, t.SquashTime,
        };
    }
}
