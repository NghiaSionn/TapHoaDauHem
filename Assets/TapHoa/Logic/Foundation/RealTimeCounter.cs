using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Turns the engine's raw frame time into <see cref="IRealTime"/>. Rules: ADR-0002, section 1.
    /// Not thread-safe. Allocates nothing after construction.
    /// </summary>
    /// <example><code>
    /// var counter = new RealTimeCounter();
    /// counter.Advance(rawDelta); // once per frame
    /// float step = counter.RealDelta;
    /// </code></example>
    public sealed class RealTimeCounter : IRealTime
    {
        // A technical limit fixed by ADR-0002, not a balance value.
        private const float MaxRealDelta = 0.1f;

        /// <summary>
        /// Seconds since the previous frame, 0 or more and with no upper limit. For the game clock, which has
        /// its own limit.
        /// </summary>
        /// <example><code>float rawDelta = counter.RawDelta;</code></example>
        public float RawDelta { get; private set; }

        /// <inheritdoc/>
        public float RealDelta { get; private set; }

        /// <inheritdoc/>
        public double RealTime { get; private set; }

        /// <summary>Moves on by one frame. A negative <paramref name="rawDelta"/> counts as 0.</summary>
        /// <param name="rawDelta">Seconds since the previous frame, as the engine reports them.</param>
        /// <example><code>counter.Advance(0.033f);</code></example>
        public void Advance(float rawDelta)
        {
            RawDelta = Math.Max(0f, rawDelta);
            RealDelta = Math.Min(RawDelta, MaxRealDelta);
            RealTime += RealDelta;
        }
    }
}
