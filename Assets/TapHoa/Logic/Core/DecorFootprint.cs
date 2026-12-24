using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>The cells that a piece of decor takes. Pure functions, thread-safe.</summary>
    public static class DecorFootprint
    {
        /// <summary>Returns the size of a piece as it is turned, in cells.</summary>
        /// <example><code>(int width, int depth) = DecorFootprint.Size(decor, piece.Facing);</code></example>
        public static (int Width, int Depth) Size(DecorDef decor, Facing facing) =>
            facing == Facing.Deg90 || facing == Facing.Deg270
                ? (decor.Depth, decor.Width)
                : (decor.Width, decor.Depth);

        /// <summary>Returns the floor point under the middle of a piece, in metres.</summary>
        /// <param name="layout">The shop. It must be loaded.</param>
        /// <param name="decor">The item.</param>
        /// <param name="origin">The near left cell of the piece as it is turned.</param>
        /// <param name="facing">How it is turned.</param>
        /// <example><code>Vector2 middle = DecorFootprint.Center(layout, decor, piece.Origin, piece.Facing);</code></example>
        public static Vector2 Center(IShopLayoutRead layout, DecorDef decor, Cell origin, Facing facing)
        {
            (int width, int depth) = Size(decor, facing);
            return layout.CellCenter(origin) + new Vector2(width - 1, depth - 1) * ShopMap.CellSize / 2f;
        }
    }
}
