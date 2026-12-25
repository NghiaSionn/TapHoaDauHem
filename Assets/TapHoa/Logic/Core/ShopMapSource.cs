using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The raw data of one shop map, copied from its asset and not checked yet. Pass it to
    /// <see cref="MapRules.TryBuild"/>. Positions are metres on the floor. Not thread-safe.
    /// </summary>
    /// <example><code>
    /// ShopMapSource source = mapAsset.ToSource();
    /// bool isUsable = MapRules.TryBuild(source, out ShopMap map, problems);
    /// </code></example>
    public sealed class ShopMapSource
    {
        /// <summary>Fixed ID, for example <c>map_tier1</c>. Save files hold it.</summary>
        public string Id { get; set; }

        /// <summary>Cells from left to right.</summary>
        public int Width { get; set; }

        /// <summary>Cells from near to far.</summary>
        public int Depth { get; set; }

        /// <summary>
        /// One text for each row of cells, the farthest row first. S is floor, H alley, L aisle, X blocked and a
        /// dot outside.
        /// </summary>
        public string[] Rows { get; set; }

        /// <summary>The near left corner of cell (0, 0).</summary>
        public Vector2 Origin { get; set; }

        /// <summary>See <see cref="ShopAnchors.AlleyPoint"/>.</summary>
        public Vector2 AlleyPoint { get; set; }

        /// <summary>See <see cref="ShopAnchors.Door"/>.</summary>
        public Vector2 Door { get; set; }

        /// <summary>See <see cref="ShopAnchors.DoorFacingDegrees"/>.</summary>
        public float DoorFacingDegrees { get; set; }

        /// <summary>See <see cref="ShopAnchors.QueueSpots"/>.</summary>
        public Vector2[] QueueSpots { get; set; }

        /// <summary>See <see cref="ShopAnchors.CounterSpot"/>.</summary>
        public Vector2 CounterSpot { get; set; }

        /// <summary>See <see cref="ShopAnchors.CounterFacingDegrees"/>.</summary>
        public float CounterFacingDegrees { get; set; }

        /// <summary>See <see cref="ShopAnchors.CameraFrame"/>.</summary>
        public FloorRect CameraFrame { get; set; }

        /// <summary>Cells to the right and away from the camera by which the cells of the tier before moved.</summary>
        public Cell Shift { get; set; }
    }
}
