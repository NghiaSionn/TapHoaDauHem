using System;
using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// One shop map that passed <see cref="MapRules.TryBuild"/>. In the game ask <see cref="IShopLayoutRead"/>
    /// instead: the kind of a cell may change while playing in a later version. Rules: ADR-0003, section 4;
    /// design/gdd/shop-layout.md, core rule 1. Immutable and thread-safe.
    /// </summary>
    /// <example><code>
    /// if (MapRules.TryBuild(source, out ShopMap map, problems)) maps.Add(map);
    /// </code></example>
    public sealed class ShopMap
    {
        /// <summary>Side of a cell in metres. A fixed rule of the GDD, <c>grid_cell</c>, not a balance value.</summary>
        public const float CellSize = 0.75f;

        // Index x + z * Width.
        private readonly CellKind[] _kinds;

        internal ShopMap(ShopMapSource source, CellKind[] kinds)
        {
            Id = source.Id;
            Width = source.Width;
            Depth = source.Depth;
            Origin = source.Origin;
            Shift = source.Shift;
            Anchors = new ShopAnchors(source);
            _kinds = kinds;
        }

        /// <summary>Fixed ID, for example <c>map_tier1</c>.</summary>
        public string Id { get; }

        /// <summary>Cells from left to right.</summary>
        public int Width { get; }

        /// <summary>Cells from near to far.</summary>
        public int Depth { get; }

        /// <summary>The near left corner of cell (0, 0), in metres.</summary>
        public Vector2 Origin { get; }

        /// <summary>The fixed points of the map.</summary>
        public ShopAnchors Anchors { get; }

        /// <summary>A cell of the map of the tier before is this many cells further on this one.</summary>
        public Cell Shift { get; }

        /// <summary>True when the cell is part of the grid.</summary>
        /// <example><code>if (!map.Contains(map.WorldToCell(point))) return;</code></example>
        public bool Contains(Cell cell) => cell.X >= 0 && cell.X < Width && cell.Z >= 0 && cell.Z < Depth;

        /// <summary>Returns the kind the map gives a cell, <see cref="CellKind.Outside"/> for one off the grid.</summary>
        /// <example><code>bool isAisle = map.KindAt(cell) == CellKind.Aisle;</code></example>
        public CellKind KindAt(Cell cell) =>
            Contains(cell) ? _kinds[cell.X + cell.Z * Width] : CellKind.Outside;

        /// <summary>
        /// Returns the cell of a floor point. A point on an edge belongs to the cell on its right or behind it.
        /// The cell may be off the grid.
        /// </summary>
        /// <example><code>Cell cell = map.WorldToCell(new Vector2(-1.2f, 0.4f)); // (3, 5) on tier 1</code></example>
        public Cell WorldToCell(Vector2 floor) => new Cell(
            (int)MathF.Floor((floor.X - Origin.X) / CellSize),
            (int)MathF.Floor((floor.Y - Origin.Y) / CellSize));

        /// <summary>Returns the middle of a cell in metres.</summary>
        /// <example><code>Vector2 middle = map.CellCenter(new Cell(3, 4));</code></example>
        public Vector2 CellCenter(Cell cell) => new Vector2(
            Origin.X + (cell.X + 0.5f) * CellSize,
            Origin.Y + (cell.Z + 0.5f) * CellSize);

        internal CellKind[] CopyKinds() => (CellKind[])_kinds.Clone();
    }
}
