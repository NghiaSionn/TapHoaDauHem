using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The curves of every motion made in code. Each takes a progress and keeps it within 0 to 1. Rules: ADR-0002,
    /// section 5. Pure functions, thread-safe.
    /// </summary>
    /// <example><code>float w = Ease.Smooth(clock.PhaseBlend);</code></example>
    public static class Ease
    {
        // The usual constant of this curve: it goes 10% past the end.
        private const float Overshoot = 1.70158f;

        /// <summary>Starts and ends slowly: t² × (3 - 2t).</summary>
        /// <param name="t">The progress.</param>
        /// <returns>0 to 1.</returns>
        /// <example><code>float w = Ease.Smooth(0.25f); // 0.156</code></example>
        public static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Goes a little past 1, then settles at 1. For things that pop into place.</summary>
        /// <param name="t">The progress.</param>
        /// <returns>0 to about 1.1, exactly 0 at the start and 1 at the end.</returns>
        /// <example><code>float scale = Ease.OutBack(motion.Progress(now));</code></example>
        public static float OutBack(float t)
        {
            t = Clamp01(t);

            // Rounding would leave a tiny number instead of 0.
            if (t <= 0f)
            {
                return 0f;
            }

            float back = t - 1f;
            return 1f + back * back * ((Overshoot + 1f) * back + Overshoot);
        }

        private static float Clamp01(float t) => Math.Min(Math.Max(t, 0f), 1f);
    }
}
