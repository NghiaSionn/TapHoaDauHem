using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Finds the place of the two buttons beside a selected piece. Everything is in dp with y going up. Rules:
    /// design/gdd/decorate-mode.md, button_place. Pure function.
    /// </summary>
    public static class DecorButtonLayout
    {
        // The formula of the GDD fits buttons of 48 dp. Change all four together.
        private const float HalfSize = 24f;
        private const float SideStep = 36f;
        private const float UpStep = 44f;
        private const float BlockedMargin = 8f;

        /// <summary>
        /// Puts the buttons over the piece, under it when there is no room, and else moves both as little as needed.
        /// </summary>
        /// <param name="item">The frame of the piece on the screen.</param>
        /// <param name="safe">The safe area.</param>
        /// <param name="blocked">The tray, the exit button and the money pill, without a margin.</param>
        /// <param name="rotate">Middle of the turn button.</param>
        /// <param name="stow">Middle of the button that puts the piece away.</param>
        /// <example><code>DecorButtonLayout.Place(frame, safe, _blocked, out Vector2 turn, out Vector2 stow);</code></example>
        public static void Place(
            in ScreenRect item, in ScreenRect safe, List<ScreenRect> blocked, out Vector2 rotate, out Vector2 stow)
        {
            float middle = (item.Min.X + item.Max.X) / 2f;
            var above = new Vector2(middle, item.Max.Y + UpStep);
            var below = new Vector2(middle, item.Min.Y - UpStep);
            Vector2 pair = above;
            if (!Fits(above, safe, blocked))
            {
                bool isInUpperHalf = item.Min.Y + item.Max.Y > safe.Min.Y + safe.Max.Y;
                pair = Fits(below, safe, blocked) ? below : Push(isInUpperHalf ? below : above, safe, blocked);
            }

            rotate = pair - new Vector2(SideStep, 0f);
            stow = pair + new Vector2(SideStep, 0f);
        }

        private static bool Fits(Vector2 pair, in ScreenRect safe, List<ScreenRect> blocked)
        {
            ScreenRect both = Around(pair);
            if (!safe.Contains(both.Min) || !safe.Contains(both.Max)) return false;

            for (int i = 0; i < blocked.Count; i++)
            {
                if (Overlaps(both, blocked[i])) return false;
            }

            return true;
        }

        private static Vector2 Push(Vector2 pair, in ScreenRect safe, List<ScreenRect> blocked)
        {
            Vector2 half = HalfPair;
            pair = Vector2.Min(Vector2.Max(pair, safe.Min + half), safe.Max - half);
            float middle = (safe.Min.X + safe.Max.X) / 2f;
            for (int i = 0; i < blocked.Count; i++)
            {
                ScreenRect wall = blocked[i];
                if (!Overlaps(Around(pair), wall)) continue;

                // The tray is as wide as the screen: the only way is up.
                if (wall.Min.X <= safe.Min.X && wall.Max.X >= safe.Max.X) pair.Y = wall.Max.Y + BlockedMargin + half.Y;
                else if (wall.Min.X + wall.Max.X > 2f * middle) pair.X = wall.Min.X - BlockedMargin - half.X;
                else pair.X = wall.Max.X + BlockedMargin + half.X;
            }

            return pair;
        }

        private static Vector2 HalfPair => new Vector2(SideStep + HalfSize, HalfSize);

        private static ScreenRect Around(Vector2 pair) => new ScreenRect(pair - HalfPair, pair + HalfPair);

        // Edges that touch do not overlap.
        private static bool Overlaps(in ScreenRect both, in ScreenRect wall) =>
            both.Min.X < wall.Max.X + BlockedMargin && both.Max.X > wall.Min.X - BlockedMargin
            && both.Min.Y < wall.Max.Y + BlockedMargin && both.Max.Y > wall.Min.Y - BlockedMargin;
    }
}
