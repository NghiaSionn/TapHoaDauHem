using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>A rectangle on the screen, in pixels from the lower left corner. Immutable.</summary>
    /// <example><code>float height = metrics.SafeAreaPixels.Max.Y - metrics.SafeAreaPixels.Min.Y;</code></example>
    public readonly struct ScreenRect
    {
        /// <summary>The lower left corner.</summary>
        public readonly Vector2 Min;

        /// <summary>The upper right corner.</summary>
        public readonly Vector2 Max;

        /// <summary>Creates a rectangle. The order of the corners is not checked.</summary>
        public ScreenRect(Vector2 min, Vector2 max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>True when a point is inside or on the edge.</summary>
        public bool Contains(Vector2 point) =>
            point.X >= Min.X && point.X <= Max.X && point.Y >= Min.Y && point.Y <= Max.Y;
    }
}
