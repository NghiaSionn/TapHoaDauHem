using NUnit.Framework;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Foundation
{
    /// <summary>AC-1 of app-shell story 007: limits and sum of the real time.</summary>
    public class RealTimeTests
    {
        private RealTimeCounter _counter;

        [SetUp]
        public void SetUp()
        {
            _counter = new RealTimeCounter();
        }

        [Test]
        public void Advance_SeveralFrames_ClampsEachDeltaAndSumsThem()
        {
            float[] rawDeltas = { -0.5f, 0f, 0.033f, 0.1f, 2f };
            float[] expectedDeltas = { 0f, 0f, 0.033f, 0.1f, 0.1f };
            double expectedTime = 0;

            for (int i = 0; i < rawDeltas.Length; i++)
            {
                _counter.Advance(rawDeltas[i]);
                expectedTime += expectedDeltas[i];

                Assert.AreEqual(expectedDeltas[i], _counter.RealDelta, $"RealDelta after {rawDeltas[i]}");
                Assert.AreEqual(expectedTime, _counter.RealTime, $"RealTime after {rawDeltas[i]}");
            }
        }

        [Test]
        public void Advance_VerySmallDelta_IsStillAdded()
        {
            _counter.Advance(0.1f);

            _counter.Advance(0.00001f);

            // Exact: a sum kept as a float would be rounded.
            Assert.AreEqual((double)0.1f + 0.00001f, _counter.RealTime);
        }

        [Test]
        public void Advance_NegativeDelta_RealTimeDoesNotGoBack()
        {
            _counter.Advance(0.1f);
            double before = _counter.RealTime;

            _counter.Advance(-0.5f);

            Assert.AreEqual(before, _counter.RealTime);
        }

        [TestCase(-0.5f, 0f)]
        [TestCase(2f, 2f)]
        public void RawDelta_OutsideRealDeltaLimits_IsOnlyLimitedBelow(float rawDelta, float expected)
        {
            _counter.Advance(rawDelta);

            Assert.AreEqual(expected, _counter.RawDelta);
        }
    }
}
