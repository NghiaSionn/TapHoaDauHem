using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// A motion that starts at one time and takes some seconds. It stores no progress, so a stopped clock holds it
    /// still with no extra code. Use one source of time for its whole life: <see cref="IGameClock.GameTime"/> or
    /// <see cref="IRealTime.RealTime"/>. Rules: ADR-0002, section 5. Immutable. The default value is done.
    /// </summary>
    /// <example><code>
    /// _pop = new TimedMotion(realTime.RealTime, 0.3f);
    /// float scale = Ease.OutBack(_pop.Progress(realTime.RealTime)); // in each LateUpdate
    /// </code></example>
    public readonly struct TimedMotion
    {
        /// <summary>When the motion starts, in seconds.</summary>
        public readonly double Start;

        /// <summary>How long it takes, in seconds.</summary>
        public readonly float Duration;

        /// <summary>Creates a motion. A duration of 0 or less is done from the start.</summary>
        public TimedMotion(double start, float duration)
        {
            Start = start;
            Duration = duration;
        }

        /// <summary>Returns how far the motion is, from 0 to 1. It is 0 before the start.</summary>
        /// <param name="now">The time now, from the same source as <see cref="Start"/>.</param>
        /// <example><code>float t = motion.Progress(clock.GameTime);</code></example>
        public float Progress(double now)
        {
            if (Duration <= 0f)
            {
                return 1f;
            }

            return (float)Math.Min(Math.Max((now - Start) / Duration, 0), 1);
        }

        /// <summary>True once <see cref="Progress"/> is 1.</summary>
        /// <example><code>if (motion.IsDone(clock.GameTime)) Land();</code></example>
        public bool IsDone(double now) => Progress(now) >= 1f;
    }
}
