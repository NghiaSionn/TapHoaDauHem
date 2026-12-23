using System;
using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Where the shopkeeper is and how they walk, to read. No system may read this from a Transform. Rules:
    /// ADR-0008, section 2. Main thread only.
    /// </summary>
    /// <example><code>bool isInside = Vector2.Distance(shopkeeper.Position, spot.Center) <= radius;</code></example>
    public interface IShopkeeper
    {
        /// <summary>The middle of the body on the floor, in metres.</summary>
        Vector2 Position { get; }

        /// <summary>Where the face looks, 0 up to 360: 0 is along +z, clockwise from above.</summary>
        float FacingDegrees { get; }

        /// <summary>
        /// True while the player steers past the dead zone. False as soon as the finger is up, although the shopkeeper
        /// still slides for a moment.
        /// </summary>
        bool IsMoving { get; }

        /// <summary>How fast the player wants to go, 0 to 1.</summary>
        float SpeedFactor { get; }

        /// <summary>Grows by 1 with each step and goes back to 0 at the start of a walk.</summary>
        float StepPhase { get; }

        /// <summary>Raised each time <see cref="StepPhase"/> passes a whole number.</summary>
        event Action Footstep;

        /// <summary>Raised when <see cref="IsMoving"/> becomes false.</summary>
        event Action Stopped;
    }
}
