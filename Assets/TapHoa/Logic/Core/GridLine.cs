using System;
using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Goes along a straight line and stops in every cell the line passes through. Lengths are in cells, so cell
    /// (0, 0) reaches from 0 to 1. A mutable struct for use in one loop: it allocates nothing.
    /// </summary>
    internal struct GridLine
    {
        // In cells. Two edges crossed closer together than this count as the corner between them.
        private const float CornerTolerance = 0.0001f;

        private readonly int _endX;
        private readonly int _endZ;
        private readonly float _perCellX;
        private readonly float _perCellZ;
        private readonly float _tolerance;

        // Part of the line, 0 to 1, at which the next edge is crossed. Means nothing when none is left to cross.
        private float _nextX;
        private float _nextZ;

        public GridLine(Vector2 from, Vector2 to)
        {
            X = (int)MathF.Floor(from.X);
            Z = (int)MathF.Floor(from.Y);
            _endX = (int)MathF.Floor(to.X);
            _endZ = (int)MathF.Floor(to.Y);
            StepX = Math.Sign(_endX - X);
            StepZ = Math.Sign(_endZ - Z);
            Vector2 line = to - from;
            _nextX = StepX == 0 ? 0f : (X + Math.Max(StepX, 0) - from.X) / line.X;
            _nextZ = StepZ == 0 ? 0f : (Z + Math.Max(StepZ, 0) - from.Y) / line.Y;
            _perCellX = StepX == 0 ? 0f : StepX / line.X;
            _perCellZ = StepZ == 0 ? 0f : StepZ / line.Y;
            _tolerance = CornerTolerance / Math.Max(line.Length(), CornerTolerance);
        }

        /// <summary>Column of the current cell.</summary>
        public int X { get; private set; }

        /// <summary>Row of the current cell.</summary>
        public int Z { get; private set; }

        /// <summary>-1, 0 or 1: the way the line goes from left to right.</summary>
        public int StepX { get; }

        /// <summary>-1, 0 or 1: the way the line goes from near to far.</summary>
        public int StepZ { get; }

        public readonly bool IsAtEnd => X == _endX && Z == _endZ;

        /// <summary>True when the line leaves the current cell through its corner.</summary>
        public readonly bool IsAtCorner => X != _endX && Z != _endZ && MathF.Abs(_nextX - _nextZ) < _tolerance;

        /// <summary>
        /// Goes to the next cell, straight across at a corner. Each call moves towards the end, so a loop always
        /// ends whatever the rounding does.
        /// </summary>
        public void MoveOn()
        {
            bool isAtCorner = IsAtCorner;
            bool goesX = isAtCorner || Z == _endZ || (X != _endX && _nextX < _nextZ);
            if (goesX)
            {
                X += StepX;
                _nextX += _perCellX;
            }

            if (isAtCorner || !goesX)
            {
                Z += StepZ;
                _nextZ += _perCellZ;
            }
        }
    }
}
