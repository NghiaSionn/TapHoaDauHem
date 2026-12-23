using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.EditMode.Rings
{
    /// <summary>Story 003: the numbers of the spots.</summary>
    public class InteractionTuningTests
    {
        private const string AssetPath = "Assets/TapHoa/Data/InteractionTuning.asset";

        private static readonly string[] Fields =
        {
            "_counterRadius", "_computerRadius", "_deliveryRadius", "_shelfRadius", "_exitMargin", "_computerStillTime",
        };

        [Test]
        public void Read_AssetOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InteractionTuningAsset>(AssetPath);
            Assert.IsNotNull(asset);
            var problems = new List<DataProblem>();
            asset.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(new[] { 0.6f, 0.55f, 0.95f, 1.1f, 0.1f, 0.25f }, Values(asset.Read()));
        }

        [Test]
        public void Read_DifferentNumbers_PutsEachInItsPlace()
        {
            var expected = new[] { 0.5f, 0.6f, 0.7f, 0.8f, 0.15f, 0.4f };
            var asset = ScriptableObject.CreateInstance<InteractionTuningAsset>();
            var serialized = new SerializedObject(asset);
            for (int i = 0; i < Fields.Length; i++) serialized.FindProperty(Fields[i]).floatValue = expected[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            float[] values = Values(asset.Read());
            Object.DestroyImmediate(asset);

            CollectionAssert.AreEqual(expected, values);
        }

        [Test]
        public void StillTime_EachKind_OnlyTheComputerWaits()
        {
            InteractionTuning tuning = RingRig.Numbers();

            CollectionAssert.AreEqual(
                new[] { 0f, 0.25f, 0f, 0f },
                new[] { SpotKind.Counter, SpotKind.Computer, SpotKind.Delivery, SpotKind.Shelf }
                    .Select(tuning.StillTime));
        }

        // The two examples of ring_spacing in the GDD.
        [TestCase(SpotKind.Counter, SpotKind.Computer, 1.35f)]
        [TestCase(SpotKind.Shelf, SpotKind.Delivery, 2.25f)]
        public void MinDistance_TwoKinds_IsTheNumberOfTheGdd(SpotKind first, SpotKind second, float expected) =>
            Assert.AreEqual(expected, RingRig.Numbers().MinDistance(first, second), 0.0001f);

        [Test]
        public void Radius_NoSuchKind_Throws() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => RingRig.Numbers().Radius((SpotKind)9));

        // Safe.
        [TestCase(0.45f, 0.4f, 0.7f, 0.8f, 0.05f, 0.15f, null)]
        [TestCase(0.8f, 0.7f, 1.2f, 1.4f, 0.2f, 0.5f, null)]

        // Unusual.
        [TestCase(0.44f, 0.55f, 0.95f, 1.1f, 0.1f, 0.25f, "Warning counter radius")]
        [TestCase(0.81f, 0.55f, 0.95f, 1.1f, 0.1f, 0.25f, "Warning counter radius")]
        [TestCase(0.6f, 0.39f, 0.95f, 1.1f, 0.1f, 0.25f, "Warning computer radius")]
        [TestCase(0.6f, 0.34f, 0.95f, 1.1f, 0.1f, 0.25f, "Warning computer radius")]
        [TestCase(0.6f, 0.71f, 0.95f, 1.1f, 0.1f, 0.25f, "Warning computer radius")]
        [TestCase(0.6f, 0.55f, 0.69f, 1.1f, 0.1f, 0.25f, "Warning delivery radius")]
        [TestCase(0.6f, 0.55f, 1.21f, 1.1f, 0.1f, 0.25f, "Warning delivery radius")]
        [TestCase(0.6f, 0.55f, 0.95f, 0.79f, 0.1f, 0.25f, "Warning shelf radius")]
        [TestCase(0.6f, 0.55f, 0.95f, 1.1f, 0.04f, 0.25f, "Warning exit margin")]
        [TestCase(0.6f, 0.55f, 0.95f, 1.1f, 0.21f, 0.25f, "Warning exit margin")]
        [TestCase(0.6f, 0.55f, 0.95f, 1.1f, 0.1f, 0.14f, "Warning computer still time")]
        [TestCase(0.6f, 0.55f, 0.95f, 1.1f, 0.1f, 0.51f, "Warning computer still time")]

        // Broken. 0.33 m is three times the way the shopkeeper slides.
        [TestCase(0.32f, 0.55f, 0.95f, 1.1f, 0.1f, 0.25f, "Error counter radius")]
        [TestCase(0.6f, 0.32f, 0.95f, 1.1f, 0.1f, 0.25f, "Error computer radius")]
        [TestCase(0.6f, 0.55f, 0.32f, 1.1f, 0.1f, 0.25f, "Error delivery radius")]
        [TestCase(0.6f, 0.55f, 0.95f, 0.32f, 0.1f, 0.25f, "Error shelf radius")]
        [TestCase(0.6f, 0.55f, 0.95f, 1.41f, 0.1f, 0.25f, "Error shelf radius")]
        [TestCase(0.6f, 0.55f, 0.95f, 1.1f, 0f, 0.25f, "Error exit margin")]
        [TestCase(0.6f, 0.55f, 0.95f, 1.1f, 0.1f, -0.1f, "Error computer still time")]
        [TestCase(float.NaN, 0.55f, 0.95f, 1.1f, 0.1f, 0.25f, "Error counter radius")]
        public void Check_Numbers_ReportsWhatIsWrong(
            float counter, float computer, float delivery, float shelf, float margin, float still, string expected)
        {
            var problems = new List<DataProblem>();

            InteractionTuning.Check(
                RingRig.Numbers(counter, computer, delivery, shelf, margin, still), "Sample", problems);

            if (expected == null)
            {
                Assert.IsEmpty(problems);
                return;
            }

            DataProblem problem = problems.Single();
            StringAssert.StartsWith(expected, $"{problem.Severity} {problem.Message}");
        }

        private static float[] Values(InteractionTuning tuning) => new[]
        {
            tuning.CounterRadius, tuning.ComputerRadius, tuning.DeliveryRadius, tuning.ShelfRadius, tuning.ExitMargin,
            tuning.ComputerStillTime,
        };
    }
}
