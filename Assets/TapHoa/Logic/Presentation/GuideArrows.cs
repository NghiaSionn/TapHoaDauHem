using System;
using System.Numerics;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// The arrow at the edge of the screen, for something outside of it. Rules: design/gdd/guide-hints.md, edge_arrow.
    /// Pure function, thread-safe.
    /// </summary>
    public static class EdgeArrow
    {
        /// <summary>
        /// Works out the arrow. Every length has the same unit, dp or pixels, and y goes up. Returns false when the point
        /// can be seen, so no arrow at the edge is needed.
        /// </summary>
        /// <param name="point">Where the camera puts the target.</param>
        /// <param name="isBehind">True when the target is behind the camera, which turns its place around.</param>
        /// <param name="safe">The safe area of the screen.</param>
        /// <param name="margin">From the edge of the safe area to the arrow.</param>
        /// <param name="position">The middle of the arrow.</param>
        /// <param name="degrees">Where it points: 0 is right, 90 is up.</param>
        /// <example><code>
        /// bool isAtEdge = EdgeArrow.Place(point, isBehind, safe, margin, out Vector2 place, out float degrees);
        /// </code></example>
        public static bool Place(
            Vector2 point, bool isBehind, in ScreenRect safe, float margin, out Vector2 position, out float degrees)
        {
            Vector2 middle = (safe.Min + safe.Max) / 2f;
            Vector2 half = Vector2.Max((safe.Max - safe.Min) / 2f - new Vector2(margin), Vector2.Zero);
            Vector2 way = isBehind ? middle - point : point - middle;
            if (!isBehind && Math.Abs(way.X) <= half.X && Math.Abs(way.Y) <= half.Y)
            {
                position = point;
                degrees = 0f;
                return false;
            }

            float reachX = way.X == 0f ? float.PositiveInfinity : half.X / Math.Abs(way.X);
            float reachY = way.Y == 0f ? float.PositiveInfinity : half.Y / Math.Abs(way.Y);
            float reach = Math.Min(reachX, reachY);
            position = float.IsInfinity(reach) ? middle : middle + way * reach;
            degrees = MathF.Atan2(way.Y, way.X) * 180f / MathF.PI;
            return true;
        }
    }

    /// <summary>
    /// The arrow inside the computer panel. Rules: design/ux/computer-panel.md, "Chỗ đặt mũi tên hướng dẫn". Pure
    /// function, thread-safe.
    /// </summary>
    public static class PanelArrow
    {
        /// <summary>Space between the upper edge of a cell and the highest the arrow hops, in dp.</summary>
        public const float CellInset = 4f;

        /// <summary>
        /// Works out the lowest place of the arrow, from which it hops up. In dp from the upper left corner of the panel,
        /// with y going down.
        /// </summary>
        /// <param name="target">The tab or the cell.</param>
        /// <param name="isTab">True for a tab.</param>
        /// <param name="viewport">The part of the panel in which the cells are seen.</param>
        /// <param name="size">Width and height of the arrow.</param>
        /// <param name="bob">How high it hops.</param>
        /// <param name="position">The middle of the arrow.</param>
        /// <param name="pointsUp">False when it points down.</param>
        /// <example><code>
        /// PanelArrow.Place(cell, false, viewport, 32f, 8f, out Vector2 place, out bool pointsUp);
        /// </code></example>
        public static void Place(
            in ScreenRect target, bool isTab, in ScreenRect viewport, float size, float bob, out Vector2 position,
            out bool pointsUp)
        {
            float x = (target.Min.X + target.Max.X) / 2f;
            float lowest = bob + size / 2f;
            if (isTab)
            {
                position = new Vector2(x, target.Max.Y + lowest);
                pointsUp = true;
                return;
            }

            float top = target.Min.Y + CellInset;

            // A cell that is still half there keeps its arrow, or a small scroll would turn it away.
            bool isAbove = (target.Min.Y + target.Max.Y) / 2f < viewport.Min.Y;
            bool isBelow = top + bob + size > viewport.Max.Y;
            if (isBelow) top = viewport.Max.Y - bob - size;
            top = Math.Max(top, viewport.Min.Y);

            position = new Vector2(x, top + lowest);
            pointsUp = isAbove;
        }
    }

    /// <summary>How the arrow moves. Rules: design/gdd/guide-hints.md, marker_bob. Pure function, thread-safe.</summary>
    public static class GuideMotion
    {
        /// <summary>Returns how high the arrow is over its lowest place, in the unit of <paramref name="height"/>.</summary>
        /// <param name="height">The highest hop.</param>
        /// <param name="time">Seconds for one hop.</param>
        /// <param name="realTime">Real time, so the arrow also hops while the game is paused.</param>
        /// <example><code>float up = GuideMotion.Bob(8f, 0.8f, time.RealTime);</code></example>
        public static float Bob(float height, float time, double realTime) =>
            height * (float)Math.Sin(Math.PI * (realTime / time % 1));
    }
}
