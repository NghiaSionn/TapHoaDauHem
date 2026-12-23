namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Compares a time with a moment that was planned earlier. All rules share one tolerance: steps that are added up
    /// may end a hair before the moment, and it would then wait for one more frame. Rules: ADR-0009, section 5.
    /// </summary>
    /// <example><code>if (Deadline.IsReached(clock.GameTime, _landsAt)) Land();</code></example>
    public static class Deadline
    {
        /// <summary>Seconds that a time may still be short of its moment.</summary>
        public const double Tolerance = 0.0001;

        /// <summary>True from <paramref name="moment"/> on. Both are in seconds, from the same clock.</summary>
        /// <example><code>bool hasArrived = Deadline.IsReached(clock.GameTime, arriveAt);</code></example>
        public static bool IsReached(double now, double moment) => now + Tolerance >= moment;
    }
}
