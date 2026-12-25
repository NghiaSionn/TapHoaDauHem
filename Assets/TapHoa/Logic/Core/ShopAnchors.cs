using System;
using System.Collections.Generic;
using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The fixed points of a shop map, in metres on the floor. Rules: design/gdd/shop-layout.md, core rule 1.
    /// Immutable.
    /// </summary>
    /// <example><code>shopkeeper.PlaceAt(layout.Anchors.CounterSpot, layout.Anchors.CounterFacingDegrees);</code></example>
    public sealed class ShopAnchors
    {
        internal ShopAnchors(ShopMapSource source)
        {
            AlleyPoint = source.AlleyPoint;
            Door = source.Door;
            DoorFacingDegrees = source.DoorFacingDegrees;
            QueueSpots = Array.AsReadOnly((Vector2[])(source.QueueSpots ?? Array.Empty<Vector2>()).Clone());
            CounterSpot = source.CounterSpot;
            CounterFacingDegrees = source.CounterFacingDegrees;
            CameraFrame = source.CameraFrame;
        }

        /// <summary>Where customers appear and disappear. May lie outside the grid.</summary>
        public Vector2 AlleyPoint { get; }

        /// <summary>The point customers pass on the way in and out.</summary>
        public Vector2 Door { get; }

        /// <summary>The way into the shop at <see cref="Door"/>: 0 is away from the camera, clockwise from above.</summary>
        public float DoorFacingDegrees { get; }

        /// <summary>Where customers wait to pay. Spot 0 is at the counter.</summary>
        public IReadOnlyList<Vector2> QueueSpots { get; }

        /// <summary>Where the shopkeeper stands after loading, behind the counter.</summary>
        public Vector2 CounterSpot { get; }

        /// <summary>
        /// Where the shopkeeper looks at <see cref="CounterSpot"/>: 0 is away from the camera, clockwise from above.
        /// </summary>
        public float CounterFacingDegrees { get; }

        /// <summary>The camera's target stays inside this rectangle.</summary>
        public FloorRect CameraFrame { get; }
    }
}
