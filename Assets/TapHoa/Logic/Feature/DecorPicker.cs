using System;
using System.Collections.Generic;
using System.Numerics;

namespace TapHoa.Logic.Feature
{
    /// <summary>Finds the piece under a finger. Rules: design/gdd/decorate-mode.md, core rule 13. Pure function.</summary>
    public static class DecorPicker
    {
        /// <summary>
        /// Returns the number of the piece that a touch means, 0 for none. Small frames are widened first. A standing
        /// piece comes before a rug, then the nearest middle, then the lower number.
        /// </summary>
        /// <param name="areas">Every piece.</param>
        /// <param name="screen">The touch, in the unit of the areas.</param>
        /// <param name="minTouch">The least width and height of a frame.</param>
        /// <example><code>int id = DecorPicker.Pick(areas, finger, 48f * screen.PixelsPerDp);</code></example>
        public static int Pick(List<DecorHitArea> areas, Vector2 screen, float minTouch)
        {
            int best = 0;
            bool isBestStanding = false;
            float bestDistance = 0f;
            for (int i = 0; i < areas.Count; i++)
            {
                DecorHitArea area = areas[i];
                Vector2 middle = (area.Min + area.Max) / 2f;
                Vector2 half = Vector2.Max(area.Max - area.Min, new Vector2(minTouch)) / 2f;
                Vector2 away = screen - middle;
                if (MathF.Abs(away.X) > half.X || MathF.Abs(away.Y) > half.Y) continue;

                float distance = away.LengthSquared();
                bool isBetter = best == 0
                    || (area.IsStanding != isBestStanding
                        ? area.IsStanding
                        : distance < bestDistance || (distance == bestDistance && area.PlacedId < best));
                if (!isBetter) continue;

                best = area.PlacedId;
                isBestStanding = area.IsStanding;
                bestDistance = distance;
            }

            return best;
        }
    }
}
