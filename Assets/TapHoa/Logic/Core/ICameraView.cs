using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The camera as the rules see it, implemented by a view. Everything here is about the last drawn frame, the one
    /// the player saw when touching. Rules: ADR-0008, section 5. Main thread only.
    /// </summary>
    /// <example><code>if (camera.TryScreenToFloor(finger, out Vector2 floor)) cell = layout.WorldToCell(floor);</code></example>
    public interface ICameraView
    {
        /// <summary>Where the camera looks: 0 is along +z, clockwise from above. Always 0 in the MVP.</summary>
        float YawDegrees { get; }

        /// <summary>
        /// Finds the floor point under a screen point. False when that ray never meets the floor. The point may be
        /// outside the shop.
        /// </summary>
        /// <param name="screen">Pixels from the lower left corner.</param>
        /// <param name="floor">Metres. Zero when the result is false.</param>
        bool TryScreenToFloor(Vector2 screen, out Vector2 floor);

        /// <summary>Returns where a point above the floor is on the screen, in pixels. It may be off the screen.</summary>
        /// <param name="floor">Metres.</param>
        /// <param name="height">Metres above the floor.</param>
        Vector2 FloorToScreen(Vector2 floor, float height);
    }
}
