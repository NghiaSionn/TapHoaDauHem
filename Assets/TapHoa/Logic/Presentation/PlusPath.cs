using System.Numerics;

namespace TapHoa.Logic.Presentation
{
    /// <summary>The way of a "+N" to the money pill. The formula plus_n_path of design/gdd/camera-hud.md.</summary>
    public static class PlusPath
    {
        /// <summary>Returns a point of the curve. It starts slowly and ends fast.</summary>
        /// <param name="from">Over the head of the customer.</param>
        /// <param name="to">The coin of the pill.</param>
        /// <param name="lift">How far the middle of the curve is pulled up, in the same unit.</param>
        /// <param name="progress">Part of the time that has passed, 0 to 1.</param>
        /// <example><code>PlusPath.Place(head, coin, 0.2f * screenHeight, motion.Progress(now));</code></example>
        public static Vector2 Place(Vector2 from, Vector2 to, float lift, float progress)
        {
            float u = progress * progress;
            Vector2 middle = (from + to) / 2f + new Vector2(0f, lift);
            return (1f - u) * (1f - u) * from + 2f * (1f - u) * u * middle + u * u * to;
        }
    }
}
