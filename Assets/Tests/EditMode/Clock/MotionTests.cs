using NUnit.Framework;
using TapHoa.Logic.Foundation;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Clock
{
    /// <summary>AC-1 to AC-3 of day-night-clock story 004.</summary>
    public class MotionTests
    {
        private const float Tolerance = 1e-5f;

        // Story 004, AC-1

        [TestCase(9, 0f, false)]
        [TestCase(10, 0f, false)]
        [TestCase(11, 0.5f, false)]
        [TestCase(12, 1f, true)]
        [TestCase(50, 1f, true)]
        public void Progress_TwoSecondsFromTen_GoesFromZeroToOne(double now, float expected, bool isDone)
        {
            var motion = new TimedMotion(10, 2f);

            Assert.AreEqual(expected, motion.Progress(now), Tolerance);
            Assert.AreEqual(isDone, motion.IsDone(now));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void Progress_NoDuration_IsDoneAtOnce(float duration)
        {
            var motion = new TimedMotion(10, duration);

            Assert.AreEqual(1f, motion.Progress(10));
            Assert.AreEqual(1f, motion.Progress(5));
            Assert.IsTrue(motion.IsDone(5));
        }

        [Test]
        public void IsDone_DefaultValue_IsTrue()
        {
            Assert.IsTrue(default(TimedMotion).IsDone(0));
        }

        // A float start could not tell these times apart.
        [Test]
        public void Progress_AfterManyHours_KeepsItsPrecision()
        {
            var motion = new TimedMotion(1_000_000, 0.3f);

            Assert.AreEqual(0.1f, motion.Progress(1_000_000.03), 1e-4f);
        }

        // Story 004, AC-2

        [TestCase(0f, 0f)]
        [TestCase(0.25f, 0.15625f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(1f, 1f)]
        [TestCase(-1f, 0f)]
        [TestCase(2f, 1f)]
        public void Smooth_Progress_FollowsTheFormula(float t, float expected)
        {
            Assert.AreEqual(expected, Ease.Smooth(t), Tolerance);
        }

        [Test]
        public void Smooth_Ends_AreExact()
        {
            Assert.AreEqual(0f, Ease.Smooth(0f));
            Assert.AreEqual(1f, Ease.Smooth(1f));
        }

        // Story 004, AC-3

        [TestCase(-1f, 0f)]
        [TestCase(0f, 0f)]
        [TestCase(1f, 1f)]
        [TestCase(2f, 1f)]
        public void OutBack_EndsAndOutside_AreExact(float t, float expected)
        {
            Assert.AreEqual(expected, Ease.OutBack(t));
        }

        [Test]
        public void OutBack_WholeCurve_RisesPastOneOnceThenSettles()
        {
            float highest = 0f;
            int peak = 0;
            for (int i = 0; i <= 100; i++)
            {
                float value = Ease.OutBack(i / 100f);
                Assert.GreaterOrEqual(value, 0f);
                if (value > highest)
                {
                    highest = value;
                    peak = i;
                }
            }

            Assert.AreEqual(1.1f, highest, 0.001f);
            Assert.That(peak, NUnit.Framework.Is.InRange(50, 70));

            for (int i = 1; i <= 100; i++)
            {
                float step = Ease.OutBack(i / 100f) - Ease.OutBack((i - 1) / 100f);
                Assert.AreEqual(i <= peak, step > 0f, $"at {i}");
            }
        }

        [Test]
        public void ProgressAndCurves_EachFrame_AllocateNothing()
        {
            var motion = new TimedMotion(0, 1f);
            float sum = 0f;

            Assert.That(
                () => { sum += Ease.OutBack(motion.Progress(0.5)) + Ease.Smooth(0.5f); },
                Is.Not.AllocatingGCMemory());
            Assert.Greater(sum, 0f);
        }
    }
}
