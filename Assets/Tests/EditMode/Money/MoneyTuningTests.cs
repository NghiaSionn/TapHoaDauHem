using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Money
{
    /// <summary>AC-1 of money story 004: the start money and its checks.</summary>
    public class MoneyTuningTests
    {
        private const string AssetPath = "Assets/TapHoa/Data/MoneyTuning.asset";
        private const string SampleName = "SampleMoney";

        [Test]
        public void Read_AssetOfTheGame_GivesSixtyWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<MoneyTuningAsset>(AssetPath);
            Assert.IsNotNull(asset);

            Assert.AreEqual(60, asset.Read().StartMoney);
            Assert.IsEmpty(CheckAsset(asset));
        }

        [TestCase(-1)]
        [TestCase(10_000_000)]
        public void Check_WalletCannotHoldIt_AddsOneErrorWithTheAssetName(int startMoney) =>
            AssertOneProblem(startMoney, Severity.Error);

        [TestCase(0)]
        [TestCase(29)]
        [TestCase(121)]
        [TestCase(9_999_999)]
        public void Check_OutsideSafeRange_AddsOneWarningWithTheAssetName(int startMoney) =>
            AssertOneProblem(startMoney, Severity.Warning);

        [TestCase(30)]
        [TestCase(120)]
        public void Check_EdgeOfSafeRange_AddsNothing(int startMoney) => Assert.IsEmpty(CheckSample(startMoney));

        private static void AssertOneProblem(int startMoney, Severity severity)
        {
            List<DataProblem> problems = CheckSample(startMoney);

            Assert.AreEqual(1, problems.Count);
            Assert.AreEqual(severity, problems[0].Severity);
            Assert.AreEqual(SampleName, problems[0].Source);
        }

        private static List<DataProblem> CheckSample(int startMoney)
        {
            var asset = ScriptableObject.CreateInstance<MoneyTuningAsset>();
            try
            {
                asset.name = SampleName;
                var serialized = new SerializedObject(asset);
                serialized.FindProperty("_startMoney").intValue = startMoney;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreEqual(startMoney, asset.Read().StartMoney);
                return CheckAsset(asset);
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        private static List<DataProblem> CheckAsset(MoneyTuningAsset asset)
        {
            var problems = new List<DataProblem>();
            asset.Check(problems);
            return problems;
        }
    }
}
