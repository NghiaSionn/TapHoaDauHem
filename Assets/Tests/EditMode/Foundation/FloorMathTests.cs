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

        [TestCase(0.5f, 1.5f)]
        [TestCase(2f, 3f)]
        [TestCase(9f, 3f)]
        public void MoveTowards_AlongALine_NeverGoesPastTheTarget(float step, float expected) =>
            Assert.AreEqual(expected, FloorMath.MoveTowards(Vector2.UnitX, Vector2.UnitX * 3f, step).X, 0.0001f);

        [Test]
        public void MoveTowards_AlreadyThere_IsNotNaN() =>
            Assert.AreEqual(Vector2.One, FloorMath.MoveTowards(Vector2.One, Vector2.One, 0f));

        [TestCase(0f, 1f, 0f)]
        [TestCase(1f, 0f, 90f)]
        [TestCase(0f, -1f, 180f)]
        [TestCase(-1f, 0f, 270f)]
        public void ToDegreesAndRotate_FourDirections_AreClockwiseFromAbove(float x, float z, float degrees)
        {
            Assert.AreEqual(degrees, FloorMath.ToDegrees(new Vector2(x, z)), 0.001f);

            Vector2 turned = FloorMath.Rotate(Vector2.UnitY, degrees);
            Assert.AreEqual(x, turned.X, 0.0001f);
            Assert.AreEqual(z, turned.Y, 0.0001f);
        }

        [TestCase(0f, 0f)]
        [TestCase(360f, 0f)]
        [TestCase(-90f, 270f)]
        [TestCase(725f, 5f)]
        [TestCase(-0.000001f, 0f)]
        public void WrapDegrees_AnyAngle_IsFromZeroUpTo360(float degrees, float expected) =>
            Assert.AreEqual(expected, FloorMath.WrapDegrees(degrees), 0.0001f);

        [TestCase(350f, 10f, 5f, 355f)]
        [TestCase(350f, 10f, 15f, 5f)]
        [TestCase(10f, 350f, 15f, 355f)]
        [TestCase(10f, 350f, 25f, 350f)]
        [TestCase(0f, 180f, 30f, 30f)]
        public void TurnTowards_AnyAngles_TakesTheShortWay(float from, float to, float step, float expected) =>
            Assert.AreEqual(expected, FloorMath.TurnTowards(from, to, step), 0.0001f);
    }
}
