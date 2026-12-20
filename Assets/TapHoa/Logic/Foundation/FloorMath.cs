using System.Numerics;

namespace TapHoa.Logic.Foundation
{
    /// <summary>Vector math on the shop floor, in metres. Rules: ADR-0001, section 1.</summary>
    public static class FloorMath
    {
        // A numeric tolerance, not a balance value.
        private const float MinLength = 0.0001f;

        /// <summary>
        /// Returns <paramref name="vector"/> scaled to length 1, or zero when it is shorter than 0.0001.
        /// Use it instead of <see cref="Vector2.Normalize"/>, which turns the zero vector into NaN.
        /// Thread-safe, allocates nothing.
        /// </summary>
        /// <example><code>Vector2 direction = FloorMath.SafeNormalize(target - position);</code></example>
        public static Vector2 SafeNormalize(Vector2 vector)
        {
            float length = vector.Length();
            return length < MinLength ? Vector2.Zero : vector / length;
        }
    }
}
