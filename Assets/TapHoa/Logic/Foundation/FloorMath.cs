using System;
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

        /// <summary>
        /// Goes from <paramref name="current"/> towards <paramref name="target"/>, at most
        /// <paramref name="maxStep"/> far and never past it. Thread-safe, allocates nothing.
        /// </summary>
        /// <example><code>velocity = FloorMath.MoveTowards(velocity, target, acceleration * dt);</code></example>
        public static Vector2 MoveTowards(Vector2 current, Vector2 target, float maxStep)
        {
            Vector2 difference = target - current;
            float distance = difference.Length();
            return distance <= maxStep || distance < MinLength ? target : current + difference / distance * maxStep;
        }

        /// <summary>
        /// Turns a direction on the floor clockwise, seen from above. Thread-safe, allocates nothing.
        /// </summary>
        /// <example><code>Vector2 right = FloorMath.Rotate(Vector2.UnitY, 90f); // (1, 0)</code></example>
        public static Vector2 Rotate(Vector2 direction, float degrees)
        {
            float radians = degrees * (MathF.PI / 180f);
            float sin = MathF.Sin(radians);
            float cos = MathF.Cos(radians);
            return new Vector2(
                direction.X * cos + direction.Y * sin, direction.Y * cos - direction.X * sin);
        }

        /// <summary>
        /// Returns the angle of a direction, from 0 up to 360: 0 is along +z, clockwise from above. Thread-safe,
        /// allocates nothing.
        /// </summary>
        /// <example><code>float facing = FloorMath.ToDegrees(Vector2.UnitX); // 90</code></example>
        public static float ToDegrees(Vector2 direction) =>
            WrapDegrees(MathF.Atan2(direction.X, direction.Y) * (180f / MathF.PI));

        /// <summary>Returns the same angle from 0 up to 360. Thread-safe, allocates nothing.</summary>
        /// <example><code>float facing = FloorMath.WrapDegrees(-90f); // 270</code></example>
        public static float WrapDegrees(float degrees)
        {
            float wrapped = degrees - MathF.Floor(degrees / 360f) * 360f;

            // A tiny negative angle rounds up to 360.
            return wrapped >= 360f ? 0f : wrapped;
        }

        /// <summary>
        /// Turns an angle towards another one the short way, at most <paramref name="maxStep"/> degrees and never past
        /// it. Returns 0 up to 360. Thread-safe, allocates nothing.
        /// </summary>
        /// <example><code>float next = FloorMath.TurnTowards(350f, 10f, 5f); // 355</code></example>
        public static float TurnTowards(float current, float target, float maxStep)
        {
            float difference = WrapDegrees(target - current);
            if (difference > 180f) difference -= 360f;
            return WrapDegrees(
                MathF.Abs(difference) <= maxStep ? target : current + MathF.Sign(difference) * maxStep);
        }
    }
}
