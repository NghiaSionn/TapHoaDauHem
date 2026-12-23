namespace TapHoa.Logic.Core
{
    /// <summary>A rectangle on the shop floor, in metres. Immutable.</summary>
    /// <example><code>float x = Math.Clamp(target.X, frame.MinX, frame.MaxX);</code></example>
    public readonly struct FloorRect
    {
        /// <summary>Left edge.</summary>
        public readonly float MinX;

        /// <summary>Right edge.</summary>
        public readonly float MaxX;

        /// <summary>Near edge.</summary>
        public readonly float MinZ;

        /// <summary>Far edge.</summary>
        public readonly float MaxZ;

        /// <summary>Creates a rectangle from its four edges. The order of the edges is not checked.</summary>
        public FloorRect(float minX, float maxX, float minZ, float maxZ)
        {
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
        }
    }
}
