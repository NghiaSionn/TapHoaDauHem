using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Foundation
{
    /// <summary>AC-1 of app-shell story 002: normalizing never gives NaN.</summary>
    public class FloorMathTests
    {
        private const float Tolerance = 0.0001f;

        [TestCase(0f, 0f)]
        [TestCase(0.00005f, 0f)]
        public void SafeNormalize_ShorterThanThreshold_ReturnsZero(float x, float y)
        {
            Vector2 result = FloorMath.SafeNormalize(new Vector2(x, y));

            Assert.AreEqual(Vector2.Zero, result);
        }

        [TestCase(3f, 4f, 0.6f, 0.8f)]
        [TestCase(-3f, 4f, -0.6f, 0.8f)]
        [TestCase(-3f, -4f, -0.6f, -0.8f)]
        [TestCase(5f, 0f, 1f, 0f)]
        [TestCase(0f, -5f, 0f, -1f)]
        [TestCase(0.0002f, 0f, 1f, 0f)]
        [TestCase(600f, 800f, 0.6f, 0.8f)]
        public void SafeNormalize_LongEnough_ReturnsLengthOneSameDirection(
            float x, float y, float expectedX, float expectedY)
        {
            Vector2 result = FloorMath.SafeNormalize(new Vector2(x, y));

            Assert.AreEqual(1f, result.Length(), Tolerance);
            Assert.AreEqual(expectedX, result.X, Tolerance);
            Assert.AreEqual(expectedY, result.Y, Tolerance);
        }
    }
}
