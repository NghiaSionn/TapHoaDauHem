using System.Numerics;

namespace TapHoa.Logic.Feature
{
    /// <summary>The way of things that fly: boxes and units. Thread-safe.</summary>
    public static class FlightMath
    {
        /// <summary>Returns a point on the way: a straight line, raised by an arc that is highest in the middle.</summary>
        /// <param name="height">How far the middle is above the line, in metres.</param>
        /// <param name="progress">0 at the start, 1 at the end.</param>
        /// <example><code>Vector3 place = FlightMath.Arc(hand, slot, 0.3f, motion.Progress(now));</code></example>
        public static Vector3 Arc(Vector3 from, Vector3 to, float height, float progress) =>
            Vector3.Lerp(from, to, progress) + new Vector3(0f, height * 4f * progress * (1f - progress), 0f);
    }
}
