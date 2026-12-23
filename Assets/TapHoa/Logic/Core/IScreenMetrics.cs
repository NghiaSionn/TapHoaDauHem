using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The measures of the screen, from a view. Read them at each use: a folding phone changes them while the game
    /// runs. Rules: ADR-0006, sections 6 and 7. Main thread only.
    /// </summary>
    /// <example><code>float radiusPixels = tuning.Value.StickRadius * screen.PixelsPerDp;</code></example>
    public interface IScreenMetrics
    {
        /// <summary>How many pixels make one dp, the unit of every size in the GDDs.</summary>
        float PixelsPerDp { get; }

        /// <summary>Width and height of the screen in pixels.</summary>
        Vector2 SizePixels { get; }

        /// <summary>Height below the safe area in pixels.</summary>
        float SafeBottomPixels { get; }

        /// <summary>The part of the screen without a camera hole or system bars.</summary>
        ScreenRect SafeAreaPixels { get; }
    }
}
