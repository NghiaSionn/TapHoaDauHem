using System;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Index of one cell of the shop grid. (0, 0) is the near left cell. An index outside the grid is allowed,
    /// also a negative one. Immutable.
    /// </summary>
    /// <example><code>bool canWalk = layout.KindAt(new Cell(3, 4)).IsWalkable();</code></example>
    public readonly struct Cell : IEquatable<Cell>
    {
        /// <summary>Counts from left to right.</summary>
        public readonly int X;

        /// <summary>Counts from near to far.</summary>
        public readonly int Z;

        /// <summary>Creates the index of column <paramref name="x"/> and row <paramref name="z"/>.</summary>
        public Cell(int x, int z)
        {
            X = x;
            Z = z;
        }

        /// <inheritdoc/>
        public bool Equals(Cell other) => X == other.X && Z == other.Z;

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is Cell other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(X, Z);

        /// <inheritdoc/>
        public override string ToString() => $"({X}, {Z})";
    }
}
