using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The numbers of ordering, carrying, customers and checkout.</summary>
    public class FeatureTuningTests
    {
        [Test]
        public void Read_AssetsOfTheGame_HaveTheNumbersOfTheGddsWithoutProblems()
        {
            var ordering = AssetDatabase.LoadAssetAtPath<OrderingTuningAsset>("Assets/TapHoa/Data/OrderingTuning.asset");
            var carry = AssetDatabase.LoadAssetAtPath<CarryTuningAsset>("Assets/TapHoa/Data/CarryTuning.asset");
            Assert.IsNotNull(ordering);
            Assert.IsNotNull(carry);
            var problems = new List<DataProblem>();
            ordering.Check(problems);
            carry.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(
                new[] { 3.5f, 6f, 1.5f, 1f, 0.15f, 0.3f, 0.3f, 0.3f, 1.2f }, Values(ordering.Read()));
            Assert.AreEqual(BoxRig.Noodle, ordering.Read().FirstBoxGoodId);
            CollectionAssert.AreEqual(
                new[] { 2f, 0.45f, 0.15f, 0.15f, 0.3f, 0.55f, 0.36f, 0.04f }, Values(carry.Read()));
        }

        [Test]
        public void Read_CustomersAndCheckoutOfTheGame_HaveTheNumbersOfTheGddsWithoutProblems()
        {
            var customers = AssetDatabase.LoadAssetAtPath<CustomerTuningAsset>("Assets/TapHoa/Data/CustomerTuning.asset");
            var checkout = AssetDatabase.LoadAssetAtPath<CheckoutTuningAsset>("Assets/TapHoa/Data/CheckoutTuning.asset");
            Assert.IsNotNull(customers);
            Assert.IsNotNull(checkout);
            var problems = new List<DataProblem>();
            customers.Check(problems);
            checkout.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(
                new[]
                {
                    5f, 9f, 1.7f, 8f, 4f, 3f, 0.5f, 0.8f, 0.9f, 2f, 1.6f, 1.5f, 0.6f, 1f, 0.7f, 0.7f, 0.75f, 0.3f, 0.25f,
                    2f, 360f,
                },
                Values(customers.Read()));
            CollectionAssert.AreEqual(new[] { 0.2f, 0.15f, 1.5f, 4f }, Values(checkout.Read()));
        }

        [TestCase(5f, 9f, 8, null)]
        [TestCase(9f, 5f, 8, "Error gap max is less than gap min")]
        [TestCase(2f, 9f, 8, "Warning gap min")]
        [TestCase(5f, 9f, 11, "Error max customers")]
        public void Check_CustomerNumbers_FindsTheProblem(float gapMin, float gapMax, int most, string expected)
        {
            var problems = new List<DataProblem>();
            CustomerTuning.Check(CustomerRig.Numbers(gapMin, gapMax, most), "asset", problems);

            if (expected == null) Assert.IsEmpty(problems);
            else StringAssert.StartsWith(expected, $"{problems.Single().Severity} {problems[0].Message}");
        }

        [TestCase(0f, 4, "Error scan time")]
        [TestCase(0.5f, 4, "Warning scan time")]
        [TestCase(0.2f, 5, "Warning streak cap")]
        public void Check_CheckoutNumbers_FindsTheProblem(float scanTime, int cap, string expected)
        {
            var problems = new List<DataProblem>();
            CheckoutTuning.Check(new CheckoutTuning(scanTime, 0.15f, 1.5f, cap), "asset", problems);

            StringAssert.StartsWith(expected, $"{problems.Single().Severity} {problems[0].Message}");
        }

        [Test]
        public void Read_DifferentNumbers_PutsEachInItsPlace()
        {
            CollectionAssert.AreEqual(Expected(21), Values(ReadNumbered<CustomerTuningAsset, CustomerTuning>()));
            CollectionAssert.AreEqual(Expected(4), Values(ReadNumbered<CheckoutTuningAsset, CheckoutTuning>()));
            CollectionAssert.AreEqual(Expected(9), Values(ReadNumbered<OrderingTuningAsset, OrderingTuning>()));
            CollectionAssert.AreEqual(Expected(8), Values(ReadNumbered<CarryTuningAsset, CarryTuning>()));
        }

        // Too short a delivery: a new order could join a courier who is already on the screen.
        [TestCase(2.5f, null)]
        [TestCase(8f, null)]
        [TestCase(8.5f, "Warning delivery time")]
        [TestCase(2.4f, "Error delivery time is less than ride in and batch window together")]
        [TestCase(float.NaN, "Error delivery time")]
        public void Check_DeliveryTime_FindsTheProblem(float deliveryTime, string expected)
        {
            var problems = new List<DataProblem>();
            OrderingTuning.Check(BoxRig.OrderNumbers(deliveryTime), "asset", problems);

            if (expected == null) Assert.IsEmpty(problems);
            else Assert.IsTrue(problems.Any(p => $"{p.Severity} {p.Message}".StartsWith(expected)));
        }

        [TestCase(null)]
        [TestCase(" ")]
        public void Check_NoFirstGoods_IsAnError(string goodId)
        {
            var problems = new List<DataProblem>();
            OrderingTuning.Check(BoxRig.OrderNumbers(firstBox: goodId), "asset", problems);

            Assert.AreEqual(Severity.Error, problems.Single().Severity);
        }

        [TestCase(2, 0.45f, 0.15f, null)]
        [TestCase(0, 0.45f, 0.15f, "Error")]
        [TestCase(4, 0.45f, 0.15f, "Warning")]
        [TestCase(2, 0.6f, 0.15f, "Warning")]
        [TestCase(2, 0.45f, 0f, "Error")]
        [TestCase(2, 0.45f, 0.3f, "Warning")]
        public void Check_CarryNumbers_FindsTheProblem(int maxCarry, float radius, float interval, string expected)
        {
            var problems = new List<DataProblem>();
            CarryTuning.Check(
                new CarryTuning(maxCarry, radius, interval, 0.15f, 0.3f, 0.55f, 0.36f, 0.04f), "asset", problems);

            Assert.AreEqual(expected, problems.Count == 0 ? null : problems.Single().Severity.ToString());
        }

        // design/gdd/carry-stock.md, formula box_height.
        [TestCase(6, 6, 0.4f)]
        [TestCase(3, 6, 0.22f)]
        [TestCase(1, 6, 0.1f)]
        [TestCase(9, 6, 0.4f)]
        [TestCase(12, 12, 0.4f)]
        public void BoxHeight_AnyCount_IsThePartAndTheBase(int count, int unitsPerBox, float height)
        {
            var tuning = new CarryTuning(2, 0.45f, 0.15f, 0.15f, 0.3f, 0.55f, 0.36f, 0.04f);

            Assert.AreEqual(height, tuning.BoxHeight(count, unitsPerBox), 0.0001f);
        }

        private static float[] Expected(int count) => Enumerable.Range(1, count).Select(i => (float)i).ToArray();

        // Each number field of the asset gets its place in the list.
        private static T ReadNumbered<TAsset, T>() where TAsset : TuningAsset<T> where T : class
        {
            var asset = ScriptableObject.CreateInstance<TAsset>();
            var serialized = new SerializedObject(asset);
            SerializedProperty property = serialized.GetIterator();
            int next = 1;
            for (bool isFirst = true; property.NextVisible(isFirst); isFirst = false)
            {
                if (property.propertyType == SerializedPropertyType.Float) property.floatValue = next++;
                else if (property.propertyType == SerializedPropertyType.Integer) property.intValue = next++;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            T numbers = asset.Read();
            Object.DestroyImmediate(asset);
            return numbers;
        }

        // In the order of the constructor.
        private static float[] Values(object tuning) => tuning.GetType().GetProperties()
            .Where(p => p.PropertyType != typeof(string))
            .Select(p => System.Convert.ToSingle(p.GetValue(tuning))).ToArray();
    }
}
