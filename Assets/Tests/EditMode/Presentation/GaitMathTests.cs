using NUnit.Framework;
using TapHoa.Logic.Presentation;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>The walk and the blink: ADR-0010, section 2.</summary>
    public class GaitMathTests
    {
        private const float Tolerance = 0.0001f;

        private static readonly GaitStyle Style = new GaitStyle(
            rate: 1f, hop: 0.05f, tall: 0.1f, legs: 30f, arms: 20f, sway: 4f, bend: 6f);

        [Test]
        public void At_Standing_ChangesNothing()
        {
            GaitPose pose = GaitMath.At(Style, 3.3f, 0f);

            Assert.AreEqual(0f, pose.Height);
            Assert.AreEqual(1f, pose.Tall);
            Assert.AreEqual(0f, pose.Forward);
            Assert.AreEqual(0f, pose.Side);
            Assert.AreEqual(0f, pose.LeftLeg);
            Assert.AreEqual(0f, pose.LeftArm);
        }

        [TestCase(0f, 30f)]
        [TestCase(1f, -30f)]
        [TestCase(2f, 30f)]
        public void At_AFootComesDown_IsOnTheFloorWithTheLegsApart(float stepPhase, float leg)
        {
            GaitPose pose = GaitMath.At(Style, stepPhase, 1f);

            Assert.AreEqual(0f, pose.Height, Tolerance);
            Assert.AreEqual(0.95f, pose.Tall, Tolerance);
            Assert.AreEqual(leg, pose.LeftLeg, 0.001f);
            Assert.AreEqual(-leg * 20f / 30f, pose.LeftArm, 0.001f);
        }

        [TestCase(0.5f, 4f)]
        [TestCase(1.5f, -4f)]
        public void At_BetweenTwoSteps_IsUpAndLeansOverOneFoot(float stepPhase, float side)
        {
            GaitPose pose = GaitMath.At(Style, stepPhase, 1f);

            Assert.AreEqual(0.05f, pose.Height, Tolerance);
            Assert.AreEqual(1.05f, pose.Tall, Tolerance);
            Assert.AreEqual(side, pose.Side, 0.001f);
            Assert.AreEqual(0f, pose.LeftLeg, 0.001f);
        }

        [Test]
        public void At_AHigherRate_TakesMoreSteps()
        {
            var child = new GaitStyle(rate: 2f, hop: 0.05f, tall: 0f, legs: 30f, arms: 0f, sway: 0f, bend: 0f);

            Assert.AreEqual(-30f, GaitMath.At(child, 0.5f, 1f).LeftLeg, 0.001f);
        }

        [Test]
        public void At_StrengthOutsideOfItsRange_IsHeldInside()
        {
            Assert.AreEqual(0.05f, GaitMath.At(Style, 0.5f, 7f).Height, Tolerance);
            Assert.AreEqual(0f, GaitMath.At(Style, 0.5f, -1f).Height, Tolerance);
        }

        [Test]
        public void IsBlinking_TwentySeconds_ClosesForAMomentFourToSevenTimes([Range(0, 7)] int number)
        {
            int closings = 0;
            int closedFrames = 0;
            bool wasClosed = true;
            for (int i = 0; i < 2000; i++)
            {
                bool isClosed = GaitMath.IsBlinking(1000.0 + i * 0.01, number);
                if (isClosed && !wasClosed) closings++;
                if (isClosed) closedFrames++;
                wasClosed = isClosed;
            }

            Assert.That(closings, Is.InRange(3, 7));
            Assert.Less(closedFrames, 100);
        }

        [Test]
        public void IsBlinking_NegativeNumber_StillBlinks() =>
            Assert.DoesNotThrow(() => GaitMath.IsBlinking(5.0, -3));
    }
}
