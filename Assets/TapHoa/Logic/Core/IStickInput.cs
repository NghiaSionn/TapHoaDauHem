using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// What the player asks for with the joystick. Read it at each use. Rules: ADR-0006, section 3. Main thread only.
    /// </summary>
    /// <example><code>float tilt = stick.IsHeld ? stick.Tilt : 0f;</code></example>
    public interface IStickInput
    {
        /// <summary>True while the player steers. When false, the other values are zero.</summary>
        bool IsHeld { get; }

        /// <summary>The direction on the screen, y up, with a length of 1, or 0 when there is none.</summary>
        Vector2 Direction { get; }

        /// <summary>How far the knob is from the middle, 0 to 1. The dead zone is still in it.</summary>
        float Tilt { get; }
    }
}
