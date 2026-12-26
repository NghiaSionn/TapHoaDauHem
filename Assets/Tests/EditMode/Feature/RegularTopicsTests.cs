using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Layout;
using UnityEditor;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Regular customers story 002: the check of the lines before a build, and the lines of the game.</summary>
    public class RegularTopicsTests
    {
        private static readonly SpecialGuest[] Two = { new SpecialGuest("reg_a", 1f), new SpecialGuest("reg_b", 0.9f) };

        [Test]
        public void Check_EverythingIsThere_FindsNothing() => Assert.IsEmpty(Check(Two, Complete()));

        // AC-REG-15
        [TestCase("Một câu dài quá ba mươi hai ký tự nè", "hello_a.1 has 36 letters, more than 32")]
        [TestCase("Chào\nnha", "hello_a.1 has more than one row")]
        [TestCase(" ", "hello_a.1 is empty")]
        [TestCase("Cha\u0300o", "hello_a.1 has loose accents")]
        public void Check_BadLine_NamesIt(string line, string message)
        {
            Dictionary<string, string[]> topics = Complete();
            topics["hello_a"] = new[] { line };

            CollectionAssert.AreEqual(new[] { message }, Check(Two, topics));
        }

        [TestCase("bye_b")]
        [TestCase("shelf_empty")]
        [TestCase(LayoutRig.Lamp)]
        public void Check_TopicIsMissing_NamesIt(string topic)
        {
            Dictionary<string, string[]> topics = Complete();
            topics.Remove(topic);

            CollectionAssert.AreEqual(new[] { "nobody has a line about " + topic }, Check(Two, topics));
        }

        [Test]
        public void Check_TwiceTheSame_NamesBoth()
        {
            var problems = new List<DataProblem>();
            List<SpeechTopic> topics = Complete().Select(pair => new SpeechTopic(pair.Key, pair.Value)).ToList();
            topics.Add(topics[0]);

            RegularTopics.Check(new[] { Two[0], Two[1], Two[0] }, topics, LayoutRig.Catalog(), "test", problems);

            CollectionAssert.AreEqual(
                new[] { topics[0].Id + " is there twice", "reg_a is there twice" }, problems.Select(p => p.Message));
        }

        // The numbers of design/gdd/regular-customers.md.
        [Test]
        public void Asset_HasEveryLineOfTheDesign()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RegularsAsset>("Assets/TapHoa/Data/Regulars.asset");

            Assert.AreEqual("reg_co_ba 0.97, reg_chu_tu 1, reg_ong_sau 0.95, reg_be_ti 0.9",
                string.Join(", ", asset.ReadGuests().Select(g => System.FormattableString.Invariant($"{g.Id} {g.Height}"))));
            Assert.AreEqual(102, asset.ReadTopics().Length);
            Assert.AreEqual(251, asset.ReadTopics().Sum(topic => topic.Lines.Count));
            var tuning = AssetDatabase.LoadAssetAtPath<RegularTuningAsset>("Assets/TapHoa/Data/RegularTuning.asset").Read();
            Assert.AreEqual((4, 6, 3), (tuning.GapMin, tuning.GapMax, tuning.FirstRegular));
            Assert.AreEqual((3f, 0.5f, 3.5f), (tuning.StopTime, tuning.OldDecorChance, tuning.BubbleTime));
        }

        [Test]
        public void Check_TuningGapsTurnedAround_IsAnError()
        {
            var problems = new List<DataProblem>();

            RegularTuning.Check(new RegularTuning(6, 4, 3, 3f, 0.5f, 3.5f), "test", problems);

            CollectionAssert.AreEqual(new[] { "gap max is less than gap min" }, problems.Select(p => p.Message));
        }

        private static string[] Check(SpecialGuest[] guests, Dictionary<string, string[]> topics)
        {
            var problems = new List<DataProblem>();
            RegularTopics.Check(
                guests, topics.Select(pair => new SpeechTopic(pair.Key, pair.Value)).ToList(), LayoutRig.Catalog(), "test",
                problems);
            Assert.IsTrue(problems.All(problem => problem.Severity == Severity.Error && problem.Source == "test"));
            return problems.Select(problem => problem.Message).ToArray();
        }

        private static Dictionary<string, string[]> Complete()
        {
            var names = new List<string> { "shelf_empty", RegularTopics.Tet, RegularTopics.MidAutumn };
            foreach (string person in new[] { "a", "b" }) names.AddRange(new[] { "meet_" + person, "hello_" + person, "bye_" + person });
            ItemCatalog catalog = LayoutRig.Catalog();
            names.AddRange(catalog.GoodsOnSale.Select(good => good.Id));
            names.AddRange(catalog.DecorOnSale.Select(decor => decor.Id));
            return names.ToDictionary(name => name, _ => new[] { "Chào nha!" });
        }
    }
}
