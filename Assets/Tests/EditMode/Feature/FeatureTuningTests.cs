using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The numbers of ordering, carrying, customers, checkout, decorating and the computer panel.</summary>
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
        public void Read_UnlocksOfTheGame_HasTheNumberOfTheGddWithoutProblems()
        {
            var unlocks = AssetDatabase.LoadAssetAtPath<UnlockTuningAsset>("Assets/TapHoa/Data/UnlockTuning.asset");
            Assert.IsNotNull(unlocks);
            var problems = new List<DataProblem>();
            unlocks.Check(problems);

            Assert.IsEmpty(problems);
            Assert.AreEqual(0.8f, unlocks.Read().SwapHold);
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
                    2f, 360f, 3f,
                },
                Values(customers.Read()));
            CollectionAssert.AreEqual(new[] { 0.2f, 0.15f, 1.5f, 4f, 20f, 0.3f }, Values(checkout.Read()));
        }

        [Test]
        public void Read_HudOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var hud = AssetDatabase.LoadAssetAtPath<HudTuningAsset>("Assets/TapHoa/Data/HudTuning.asset");
            Assert.IsNotNull(hud);
            var problems = new List<DataProblem>();
            hud.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(
                new[] { 0.4f, 0.3f, 0.5f, 0.1f, 0.2f, 0.12f, 0.05f, 0.2f, 0.2f, 6f, 0.7f, 1.3f }, Values(hud.Read()));
        }

        [Test]
        public void Check_HudNumberOutsideTheSafeRange_Warns()
        {
            string[] names =
            {
                "count time", "stand time", "fly time", "plus gap", "arc lift", "pill bounce", "pill shrink",
                "button move time", "reveal time", "notice time", "notice width", "big UI factor",
            };
            string[] expected = names.Select(name => "Warning " + name).ToArray();
            CollectionAssert.AreEqual(expected, ProblemsOfEach<HudTuningAsset>(
                names.Length, 0.81f, 0.61f, 0.81f, 0.31f, 0.31f, 0.21f, 0.09f, 0.31f, 0.41f, 8.1f, 0.81f, 1.51f));
            CollectionAssert.AreEqual(expected, ProblemsOfEach<HudTuningAsset>(
                names.Length, 0.19f, 0.19f, 0.29f, 0.04f, 0.09f, 0.07f, 0.02f, 0.09f, 0.09f, 3.9f, 0.49f, 1.09f));
        }

        [Test]
        public void Read_GuideOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var guide = AssetDatabase.LoadAssetAtPath<GuideTuningAsset>("Assets/TapHoa/Data/GuideTuning.asset");
            Assert.IsNotNull(guide);
            var problems = new List<DataProblem>();
            guide.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(new[] { 3f, 20f, 8f, 0.8f, 32f, 24f, 0.5f }, Values(guide.Read()));
        }

        [Test]
        public void Check_GuideNumberOutsideTheSafeRange_Warns()
        {
            string[] names =
            {
                "target hold", "idle nudge", "bob height", "bob time", "arrow size", "edge margin", "box switch",
            };
            string[] expected = names.Select(name => "Warning " + name).ToArray();
            CollectionAssert.AreEqual(expected, ProblemsOfEach<GuideTuningAsset>(
                names.Length, 6.1f, 46f, 14.1f, 1.21f, 45f, 49f, 1.1f));
            CollectionAssert.AreEqual(expected, ProblemsOfEach<GuideTuningAsset>(
                names.Length, 0.9f, 11f, 3.9f, 0.49f, 23f, 15f, 0.29f));
        }

        [Test]
        public void Read_DecorateAndPanelOfTheGame_HaveTheNumbersOfTheGddsWithoutProblems()
        {
            var decorate = AssetDatabase.LoadAssetAtPath<DecorateTuningAsset>("Assets/TapHoa/Data/DecorateTuning.asset");
            var panel = AssetDatabase.LoadAssetAtPath<PanelTuningAsset>("Assets/TapHoa/Data/PanelTuning.asset");
            Assert.IsNotNull(decorate);
            Assert.IsNotNull(panel);
            var problems = new List<DataProblem>();
            decorate.Check(problems);
            panel.Check(problems);

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(
                new[] { 56f, 0.35f, 45f, 48f, 72f, 16f, 0.25f, 0.2f, 0.3f, 0.1f, 0.15f, 0.7f, 0.35f, 0.6f },
                Values(decorate.Read()));
            CollectionAssert.AreEqual(
                new[] { 0.6f, 104f, 112f, 0.4f, 0.2f, 0.15f, 0.45f, 0.25f, 0.45f, 0.4f }, Values(panel.Read()));
        }

        // One number at a time outside its safe range, in the order of the asset.
        [Test]
        public void Check_DecorateAndPanelNumbers_FindEachProblem()
        {
            string[] decorate =
            {
                "finger offset", "tap max time", "take angle", "min touch", "slot size", "tray margin", "UI time",
                "fly back time", "stow time", "select bounce", "ghost lift", "tint alpha", "grid alpha",
                "grid drag alpha",
            };
            string[] panel =
            {
                "width share", "tile width", "tile height", "buy cooldown", "open time", "close time", "flight time",
                "shake time", "dimmed alpha", "back alpha",
            };

            CollectionAssert.AreEqual(
                decorate.Select(n => "Error " + n), ProblemsOfEach<DecorateTuningAsset>(decorate.Length, float.NaN));
            CollectionAssert.AreEqual(
                panel.Select(n => "Error " + n), ProblemsOfEach<PanelTuningAsset>(panel.Length, float.NaN));
            CollectionAssert.AreEqual(
                decorate.Select(n => "Warning " + n),
                ProblemsOfEach<DecorateTuningAsset>(
                    decorate.Length, 81f, 0.61f, 61f, 65f, 89f, 25f, 0.41f, 0.41f, 0.51f, 0.21f, 0.31f, 0.71f, 0.71f,
                    0.71f));
            CollectionAssert.AreEqual(
                panel.Select(n => "Warning " + n),
                ProblemsOfEach<PanelTuningAsset>(
                    panel.Length, 0.71f, 141f, 121f, 0.81f, 0.31f, 0.31f, 0.71f, 0.41f, 0.61f, 0.56f));
            CollectionAssert.AreEqual(
                decorate.Select(n => "Warning " + n),
                ProblemsOfEach<DecorateTuningAsset>(
                    decorate.Length, 31f, 0.24f, 29f, 47f, 63f, 7f, 0.14f, 0.09f, 0.19f, 0.04f, 0.09f, 0.39f, 0.19f,
                    0.19f));
            CollectionAssert.AreEqual(
                panel.Select(n => "Warning " + n),
                ProblemsOfEach<PanelTuningAsset>(
                    panel.Length, 0.49f, 95f, 95f, 0.24f, 0.09f, 0.09f, 0.29f, 0.14f, 0.34f, 0.24f));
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
            CollectionAssert.AreEqual(Expected(22), Values(ReadNumbered<CustomerTuningAsset, CustomerTuning>()));
            CollectionAssert.AreEqual(Expected(6), Values(ReadNumbered<CheckoutTuningAsset, CheckoutTuning>()));
            CollectionAssert.AreEqual(Expected(9), Values(ReadNumbered<OrderingTuningAsset, OrderingTuning>()));
            CollectionAssert.AreEqual(Expected(8), Values(ReadNumbered<CarryTuningAsset, CarryTuning>()));
            CollectionAssert.AreEqual(Expected(14), Values(ReadNumbered<DecorateTuningAsset, DecorateTuning>()));
            CollectionAssert.AreEqual(Expected(10), Values(ReadNumbered<PanelTuningAsset, PanelTuning>()));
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

        // Changes one field at a time and gives the start of the only problem.
        private static IEnumerable<string> ProblemsOfEach<TAsset>(int count, params float[] values)
            where TAsset : TuningAsset
        {
            for (int i = 0; i < count; i++)
            {
                var asset = ScriptableObject.CreateInstance<TAsset>();
                var serialized = new SerializedObject(asset);
                SerializedProperty property = serialized.GetIterator();
                property.NextVisible(true);
                for (int skip = 0; skip <= i; skip++) property.NextVisible(false);
                property.floatValue = values[i % values.Length];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var problems = new List<DataProblem>();
                asset.Check(problems);
                Object.DestroyImmediate(asset);
                string message = problems.Single().Message;
                yield return $"{problems[0].Severity} {message.Substring(0, message.IndexOf(" is "))}";
            }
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
