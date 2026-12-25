using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEditor;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Funny customers stories 001 and 002: the check before a build, the data of the game, and the tricks.</summary>
    public class FunnyGuestTests
    {
        private static readonly Trick[] Tricks = (Trick[])Enum.GetValues(typeof(Trick));

        [Test]
        public void Check_EverythingIsThere_FindsNothing() => Assert.IsEmpty(Check(Guest("fun_a"), Guest("fun_b")));

        // AC-FUN-15
        [Test]
        public void Check_BrokenGuests_NamesEachProblem()
        {
            CollectionAssert.AreEqual(new[]
            {
                "fun_a is there twice",
                "fun_c has 5 lines, not 6",
                "fun_d.2 is empty",
                "fun_e.6 has 33 letters, more than 32",
                "the funny guest \"reg_f\" has an ID that does not begin with fun_",
                "fun_g has no trick",
                "the height of fun_h is outside 0.5 to 1",
                "the thing of fun_i is outside 0 to 2 metres high",
            }, Check(
                Guest("fun_a"), Guest("fun_a"),
                Guest("fun_c", lines: new[] { "a", "b", "c", "d", "e" }),
                Guest("fun_d", lines: new[] { "a", "", "c", "d", "e", "f" }),
                Guest("fun_e", lines: new[] { "a", "b", "c", "d", "e", new string('f', 33) }),
                Guest("reg_f"), Guest("fun_g", trick: (Trick)99), Guest("fun_h", height: 0.4f),
                Guest("fun_i", above: 2.1f)));
        }

        // AC-FUN-15
        [TestCase(2.5f, 3.9f, "trick repeat must be 1.5 more than trick time")]
        [TestCase(2.5f, float.NaN, "trick repeat must be more than 0")]
        [TestCase(0f, 6f, "trick time must be more than 0")]
        public void CheckTuning_ImpossibleTricks_IsAnError(float time, float repeat, string message)
        {
            var problems = new List<DataProblem>();

            FunnyTuning.Check(new FunnyTuning(24, 34, 15, time, repeat, 1.5f), "test", problems);

            CollectionAssert.AreEqual(
                new[] { message }, problems.Where(p => p.Severity == Severity.Error).Select(p => p.Message));
        }

        [Test]
        public void CheckTuning_ImpossibleGaps_AreErrorsAndStrangeOnesWarnings()
        {
            var problems = new List<DataProblem>();

            FunnyTuning.Check(new FunnyTuning(0, -1, 0, 2.5f, 6f, 1.5f), "test", problems);
            Assert.AreEqual(3, problems.Count(p => p.Severity == Severity.Error));

            problems.Clear();
            FunnyTuning.Check(new FunnyTuning(5, 70, 40, 1f, 20f, 3f), "test", problems);
            Assert.AreEqual(6, problems.Count);
            Assert.IsTrue(problems.All(p => p.Severity == Severity.Warning));
        }

        // The table of design/gdd/funny-customers.md.
        [Test]
        public void Asset_IsTheTableOfTheDesign()
        {
            FunnyGuest[] guests =
                AssetDatabase.LoadAssetAtPath<FunnyGuestsAsset>("Assets/TapHoa/Data/FunnyGuests.asset").Read();

            CollectionAssert.AreEqual(new[]
            {
                "fun_chicken Look", "fun_stilts Bow", "fun_balloons Float", "fun_pillow Doze", "fun_wardrobe Spin",
                "fun_umbrella Pop", "fun_bush Rustle", "fun_lion Dance",
            }, guests.Select(guest => $"{guest.Guest.Id} {guest.Trick}"));
            Assert.AreEqual(48, guests.SelectMany(guest => guest.Lines).Distinct().Count());
            Assert.AreEqual("Ai thấy con gà tui đâu hông?", guests[0].Lines[0]);
            Assert.AreEqual("Tùng cheng, hẹn bữa khác nha!", guests[7].Lines[5]);
        }

        // AC-FUN-07
        [Test]
        public void At_StartAndEnd_IsStanding([ValueSource(nameof(Tricks))] Trick trick)
        {
            foreach (float progress in new[] { -1f, 0f, 0.00001f, 0.99999f, 1f, float.PositiveInfinity, float.NaN })
            {
                AssertNear(TrickPose.Standing, TrickMath.At(trick, progress), 0.02f, $"{trick} at {progress}");
            }
        }

        [Test]
        public void At_BrokenOff_GoesBackToStandingWithoutAJump([ValueSource(nameof(Tricks))] Trick trick)
        {
            for (float progress = 0.05f; progress < 1f; progress += 0.05f)
            {
                AssertNear(
                    TrickMath.At(trick, progress), TrickMath.At(trick, progress, 0.9999f), 0.05f, $"{trick} at {progress}");
                AssertNear(TrickPose.Standing, TrickMath.At(trick, progress, 0f), 0.001f, $"{trick} at {progress}");
            }
        }

        // The formulas of design/gdd/funny-customers.md, trick_pose.
        [Test]
        public void At_OnTheWay_FollowsTheFormulas()
        {
            Assert.AreEqual(50f, TrickMath.At(Trick.Look, 0.125f).Turn, 0.01f);
            Assert.AreEqual(-50f, Seen(TrickMath.At(Trick.Look, 0.125f)), 0.01f, "The hen looks the other way");
            Assert.AreEqual(35f, TrickMath.At(Trick.Bow, 0.5f).Forward, 0.01f);
            Assert.AreEqual(0.6f, TrickMath.At(Trick.Float, 0.5f).Height, 0.001f);
            Assert.AreEqual(0.424f, TrickMath.At(Trick.Float, 0.25f).Height, 0.001f);
            Assert.AreEqual(18f, TrickMath.At(Trick.Doze, 0.5f).Side, 0.01f);
            Assert.AreEqual(0.92f, TrickMath.At(Trick.Doze, 0.5f).Tall, 0.001f);
            Assert.AreEqual(360f, TrickMath.At(Trick.Spin, 0.5f).Turn, 0.01f);
            Assert.AreEqual(0.4f, TrickMath.At(Trick.Pop, 0.25f).ThingWide, 0.001f);
            Assert.AreEqual(0f, TrickMath.At(Trick.Rustle, 0.5f).Side, 0.01f);
            Assert.AreEqual(0.25f, TrickMath.At(Trick.Dance, 0.125f).Height, 0.001f);
            Assert.AreEqual(12f, TrickMath.At(Trick.Dance, 0.125f).ThingSide, 0.01f);

            float Seen(TrickPose pose) => pose.Turn + pose.ThingTurn;
        }

        private static void AssertNear(TrickPose expected, TrickPose pose, float most, string message)
        {
            Assert.AreEqual(0f, MathF.IEEERemainder(expected.Turn - pose.Turn, 360f), most, message);
            Assert.AreEqual(expected.Forward, pose.Forward, most, message);
            Assert.AreEqual(expected.Side, pose.Side, most, message);
            Assert.AreEqual(expected.Height, pose.Height, 0.001f, message);
            Assert.AreEqual(expected.Tall, pose.Tall, 0.001f, message);
            Assert.AreEqual(expected.ThingTurn, pose.ThingTurn, most, message);
            Assert.AreEqual(expected.ThingSide, pose.ThingSide, most, message);
            Assert.AreEqual(expected.ThingWide, pose.ThingWide, 0.001f, message);
        }

        private static FunnyGuest Guest(
            string id, float height = 1f, float above = 0.4f, Trick trick = Trick.Look, string[] lines = null) =>
            new FunnyGuest(new SpecialGuest(id, height, above), trick, lines ?? new[] { "a", "b", "c", "d", "e", "f" });

        private static string[] Check(params FunnyGuest[] guests)
        {
            var problems = new List<DataProblem>();
            FunnyGuest.Check(guests, "test", problems);
            return problems.Select(problem => problem.Message).ToArray();
        }
    }
}
