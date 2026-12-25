using System.Numerics;

namespace TapHoa.Logic.Presentation
{
    /// <summary>Mixes two sets of light. No state. Rules: design/gdd/day-night-clock.md, Formulas (light_value).</summary>
    /// <example><code>LightingState dusk = LightingBlend.Lerp(afternoon, night, 0.5f);</code></example>
    public static class LightingBlend
    {
        /// <summary>Returns the light at the part <paramref name="w"/> of the way. 0 is the first set, 1 the second.</summary>
        /// <example><code>LightingState now = LightingBlend.Lerp(from, to, Ease.Smooth(clock.PhaseBlend));</code></example>
        public static LightingState Lerp(in LightingState from, in LightingState to, float w)
        {
            // Rounding must not move the light while nothing changes.
            if (w <= 0f) return from;
            if (w >= 1f) return to;

            return new LightingState(
                Vector3.Lerp(from.Sun, to.Sun, w),
                Lerp(from.SunIntensity, to.SunIntensity, w),
                Lerp(from.SunPitch, to.SunPitch, w),
                Lerp(from.SunYaw, to.SunYaw, w),
                Lerp(from.Shadow, to.Shadow, w),
                Vector3.Lerp(from.AmbientAbove, to.AmbientAbove, w),
                Vector3.Lerp(from.AmbientBelow, to.AmbientBelow, w),
                Vector3.Lerp(from.Sky, to.Sky, w),
                Lerp(from.Lamp, to.Lamp, w),
                Lerp(from.Painted, to.Painted, w));
        }

        private static float Lerp(float from, float to, float w) => from + (to - from) * w;
    }
}
