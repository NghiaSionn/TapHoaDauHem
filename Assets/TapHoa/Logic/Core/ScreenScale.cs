using System;

namespace TapHoa.Logic.Core
{
    /// <summary>The size of a dp on this screen. Rules: ADR-0006, section 6. Pure functions, thread-safe.</summary>
    public static class ScreenScale
    {
        // Definitions, not balance values: a dp is a 160th of an inch, and the UI is drawn for 360 dp of height.
        private const float DotsPerInchOfOneDp = 160f;
        private const float MinHeightDp = 360f;
        private const float SmallestGain = 1.05f;

        /// <summary>
        /// Returns the pixels in one dp. Never so many that the safe area would be lower than 360 dp.
        /// </summary>
        /// <param name="dpi">0 when the density is not known.</param>
        /// <param name="safeHeightPixels">Height of the safe area.</param>
        /// <example><code>float scale = ScreenScale.PixelsPerDp(420f, 1080f); // 2.625</code></example>
        public static float PixelsPerDp(float dpi, float safeHeightPixels)
        {
            float fit = safeHeightPixels / MinHeightDp;
            return dpi > 0f ? Math.Min(dpi / DotsPerInchOfOneDp, fit) : fit;
        }

        /// <summary>The same for a player who wants everything bigger. Only as big as the screen has room for.</summary>
        /// <param name="factor">How many times as big, 1 or more.</param>
        /// <example><code>float scale = ScreenScale.BigPixelsPerDp(320f, 1080f, 1.3f); // 2.6</code></example>
        public static float BigPixelsPerDp(float dpi, float safeHeightPixels, float factor) =>
            Math.Min(PixelsPerDp(dpi, safeHeightPixels) * factor, safeHeightPixels / MinHeightDp);

        /// <summary>Whether bigger is so much bigger that it is worth a switch. design/gdd/settings.md, Formulas.</summary>
        /// <example><code>bool isOffered = ScreenScale.HasRoomForBig(420f, 1080f, 1.3f); // true</code></example>
        public static bool HasRoomForBig(float dpi, float safeHeightPixels, float factor) =>
            BigPixelsPerDp(dpi, safeHeightPixels, factor) >= PixelsPerDp(dpi, safeHeightPixels) * SmallestGain;
    }
}
