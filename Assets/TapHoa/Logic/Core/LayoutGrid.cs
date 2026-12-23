using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The cells of the shop: their kind and the piece in each of the two layers. Rules: ADR-0005, section 1.
    /// </summary>
    internal sealed class LayoutGrid
    {
        // Index x + z * width. The two layers hold the number of the piece, 0 for an empty cell.
        private readonly CellKind[] _kinds;
        private readonly int[] _floorLayer;
        private readonly int[] _standingLayer;

        public LayoutGrid(ShopMap map)
        {
            Map = map;
            _kinds = map.CopyKinds();
            _floorLayer = new int[_kinds.Length];
            _standingLayer = new int[_kinds.Length];
        }

        public ShopMap Map { get; }

        public CellKind KindAt(Cell cell) => Map.Contains(cell) ? _kinds[IndexOf(cell)] : CellKind.Outside;

        public int PlacedIdAt(Cell cell, DecorLayer layer) =>
            Map.Contains(cell) ? LayerOf(layer)[IndexOf(cell)] : 0;

        /// <summary>Returns why the piece cannot be put there, or None.</summary>
        public LayoutFail Check(DecorDef decor, Cell origin, Facing facing, int ignoredId)
        {
            (int width, int depth) = Footprint(decor, facing);

            // Written so that a huge index cannot overflow.
            if (origin.X < 0 || origin.Z < 0 || origin.X > Map.Width - width || origin.Z > Map.Depth - depth)
            {
                return LayoutFail.OutsideGrid;
            }

            int[] layer = LayerOf(decor.Layer);
            for (int z = origin.Z; z < origin.Z + depth; z++)
            {
                for (int x = origin.X; x < origin.X + width; x++)
                {
                    int index = x + z * Map.Width;
                    if (!IsAllowed(decor.AllowedCells, _kinds[index])) return LayoutFail.WrongCellKind;
                    if (layer[index] != 0 && layer[index] != ignoredId) return LayoutFail.Occupied;
                }
            }

            return LayoutFail.None;
        }

        /// <summary>Writes a number into every cell of the piece. 0 clears them. The place must have been checked.</summary>
        public void Fill(DecorDef decor, Cell origin, Facing facing, int id)
        {
            (int width, int depth) = Footprint(decor, facing);
            int[] layer = LayerOf(decor.Layer);
            for (int z = origin.Z; z < origin.Z + depth; z++)
            {
                for (int x = origin.X; x < origin.X + width; x++)
                {
                    layer[x + z * Map.Width] = id;
                }
            }
        }

        private static (int Width, int Depth) Footprint(DecorDef decor, Facing facing) =>
            facing == Facing.Deg90 || facing == Facing.Deg270
                ? (decor.Depth, decor.Width)
                : (decor.Width, decor.Depth);

        private static bool IsAllowed(PlaceableCells allowed, CellKind kind) =>
            (kind == CellKind.Floor && (allowed & PlaceableCells.Floor) != 0)
            || (kind == CellKind.Alley && (allowed & PlaceableCells.Alley) != 0);

        private int[] LayerOf(DecorLayer layer) => layer == DecorLayer.Floor ? _floorLayer : _standingLayer;

        private int IndexOf(Cell cell) => cell.X + cell.Z * Map.Width;
    }
}
