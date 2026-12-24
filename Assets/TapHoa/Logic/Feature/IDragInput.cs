using System.Collections.Generic;
using System.Numerics;

namespace TapHoa.Logic.Feature
{
    /// <summary>The part of the decorate screen under a finger.</summary>
    public enum DragZone : byte
    {
        /// <summary>The shop: pieces and the floor.</summary>
        Floor,

        /// <summary>The tray, down to the lower edge of the screen.</summary>
        Tray,

        /// <summary>A button. Nothing can be dropped there.</summary>
        Blocked,
    }

    /// <summary>
    /// The first finger and what is under it. The counts grow, so a tap that is over within one frame is not lost.
    /// Positions are in pixels from the lower left corner. Rules: ADR-0006, section 4. Main thread only.
    /// </summary>
    /// <example><code>if (input.PressCount != seen) Begin(input.PressPosition, input.PressZone);</code></example>
    public interface IDragInput
    {
        /// <summary>Grows with each finger that came down.</summary>
        int PressCount { get; }

        /// <summary>True while a finger is down.</summary>
        bool IsHeld { get; }

        /// <summary>Where the last finger came down.</summary>
        Vector2 PressPosition { get; }

        /// <summary>What is under <see cref="PressPosition"/>.</summary>
        DragZone PressZone { get; }

        /// <summary>The item whose slot is under <see cref="PressPosition"/>, null when there is none.</summary>
        string PressTrayDecorId { get; }

        /// <summary>Where the last finger is.</summary>
        Vector2 Position { get; }

        /// <summary>What is under <see cref="Position"/>.</summary>
        DragZone Zone { get; }

        /// <summary>Grows each time the finger goes up or is taken away.</summary>
        int ReleaseCount { get; }

        /// <summary>Where the last finger ended.</summary>
        Vector2 LastReleasePosition { get; }

        /// <summary>What is under <see cref="LastReleasePosition"/>.</summary>
        DragZone LastReleaseZone { get; }

        /// <summary>True when the last finger was taken away instead of lifted.</summary>
        bool LastReleaseCancelled { get; }
    }

    /// <summary>The frame of one piece on the screen, in pixels.</summary>
    /// <example><code>into.Add(new DecorHitArea(piece.Id, isStanding, min, max));</code></example>
    public readonly struct DecorHitArea
    {
        /// <summary>The piece.</summary>
        public readonly int PlacedId;

        /// <summary>False for a piece of the floor layer, such as a rug.</summary>
        public readonly bool IsStanding;

        /// <summary>The lower left corner.</summary>
        public readonly Vector2 Min;

        /// <summary>The upper right corner.</summary>
        public readonly Vector2 Max;

        /// <summary>Creates an area.</summary>
        public DecorHitArea(int placedId, bool isStanding, Vector2 min, Vector2 max)
        {
            PlacedId = placedId;
            IsStanding = isStanding;
            Min = min;
            Max = max;
        }
    }

    /// <summary>Where the pieces are on the screen, from a view. Main thread only.</summary>
    /// <example><code>screen.FillHitAreas(_areas);</code></example>
    public interface IDecorScreen
    {
        /// <summary>Empties the list and adds the frame of every piece on the floor, as in the last drawn frame.</summary>
        void FillHitAreas(List<DecorHitArea> into);
    }
}
