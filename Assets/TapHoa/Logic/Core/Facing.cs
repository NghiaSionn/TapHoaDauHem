namespace TapHoa.Logic.Core
{
    /// <summary>
    /// How a piece of decor is turned, clockwise from above. The number times 90 is the angle in degrees.
    /// </summary>
    /// <example><code>float angle = (int)piece.Facing * 90f;</code></example>
    public enum Facing : byte
    {
        /// <summary>Not turned.</summary>
        Deg0,

        /// <summary>A quarter turn. Swaps width and depth.</summary>
        Deg90,

        /// <summary>Half a turn.</summary>
        Deg180,

        /// <summary>Three quarter turns. Swaps width and depth.</summary>
        Deg270,
    }
}
