using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Which cells one can walk on when decor stands in the shop. Every aisle cell of the map, so every shelf, the counter,
    /// the computer and the delivery place, must stay reachable from the alley. Rules: design/gdd/clear-paths.md.
    /// </summary>
    /// <remarks>
    /// Decor of an older save file may already close a way. Then no decor stops anybody, and none is refused, until the
    /// player has moved a piece out of the way.
    /// </remarks>
    /// <example><code>
    /// ways.Update();
    /// bool isFree = ways.IsOpen(index);
    /// </code></example>
    internal sealed class LayoutWays
    {
        private readonly LayoutGrid _grid;
        private readonly bool[] _isReached;
        private readonly bool[] _isOpen;

        // Closed off by the walls of the map alone. No real map has such cells.
        private readonly bool[] _isCutOff;
        private readonly int[] _toVisit;
        private readonly int _start;
        private readonly int _aisleCount;

        // A piece that is not there yet, or that is about to leave its place.
        private Cell _addedFrom;
        private Cell _addedTo;
        private int _ignoredId;
        private bool _addedIsShelf;

        public LayoutWays(LayoutGrid grid)
        {
            _grid = grid;
            int count = grid.Map.Width * grid.Map.Depth;
            _isReached = new bool[count];
            _isOpen = new bool[count];
            _isCutOff = new bool[count];
            _toVisit = new int[count];
            _start = FindStart();
            _addedFrom = _addedTo = new Cell(-1, -1);
            _aisleCount = CountReachedAisles(withDecor: false);
            for (int i = 0; i < count; i++) _isCutOff[i] = _grid.KindAt(i).IsWalkable() && !_isReached[i];

            Update();
        }

        /// <summary>False while decor closes a way. Then nobody is stopped by decor.</summary>
        public bool IsSolid { get; private set; }

        /// <summary>One can stand on this cell and walk to it from the alley.</summary>
        public bool IsOpen(int index) => _isOpen[index];

        /// <summary>Call it after every change of the decor.</summary>
        public void Update()
        {
            IsSolid = CountReachedAisles(withDecor: true) == _aisleCount && AreFrontsReached();
            for (int i = 0; i < _isOpen.Length; i++)
            {
                _isOpen[i] = IsSolid ? _isReached[i] || _isCutOff[i] : _grid.KindAt(i).IsWalkable();
            }
        }

        /// <summary>Whether every way stays open with this piece here.</summary>
        /// <param name="decor">The piece.</param>
        /// <param name="origin">A place that passed <see cref="LayoutGrid.Check"/>.</param>
        /// <param name="facing">How it is turned.</param>
        /// <param name="ignoredId">The piece itself when it only moves, or 0.</param>
        public bool StayOpen(DecorDef decor, Cell origin, Facing facing, int ignoredId)
        {
            if (!decor.BlocksPath || !IsSolid) return true;

            (int width, int depth) = DecorFootprint.Size(decor, facing);
            _addedFrom = origin;
            _addedTo = new Cell(origin.X + width - 1, origin.Z + depth - 1);
            _ignoredId = ignoredId;
            _addedIsShelf = decor.IsShelf;
            bool stayOpen = CountReachedAisles(withDecor: true) == _aisleCount && AreFrontsReached();
            _addedFrom = _addedTo = new Cell(-1, -1);
            _ignoredId = 0;
            _addedIsShelf = false;
            return stayOpen;
        }

        // Every shelf the player placed can be reached: design/gdd/extra-shelves.md.
        private bool AreFrontsReached()
        {
            for (int i = 0; i < _isReached.Length; i++)
            {
                if (!_isReached[i] && (_grid.IsFrontAt(i, _ignoredId) || IsAddedFront(CellAt(i)))) return false;
            }

            return true;
        }

        private bool IsAddedFront(Cell cell) =>
            _addedIsShelf && cell.Z == _addedFrom.Z - 1 && cell.X >= _addedFrom.X && cell.X <= _addedTo.X;

        // Customers come in at the walkable cell that is nearest to the point in the alley: GridPathfinder does the same.
        private int FindStart()
        {
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < _isOpen.Length; i++)
            {
                if (!_grid.KindAt(i).IsWalkable()) continue;

                float distance = System.Numerics.Vector2.DistanceSquared(
                    _grid.Map.Anchors.AlleyPoint, _grid.Map.CellCenter(CellAt(i)));
                if (distance >= bestDistance) continue;

                best = i;
                bestDistance = distance;
            }

            return best;
        }

        private int CountReachedAisles(bool withDecor)
        {
            Array.Clear(_isReached, 0, _isReached.Length);
            int count = 0;
            int aisles = 0;
            if (_start >= 0) Visit(CellAt(_start), withDecor, ref count);
            for (int next = 0; next < count; next++)
            {
                Cell cell = CellAt(_toVisit[next]);
                if (_grid.KindAt(_toVisit[next]) == CellKind.Aisle) aisles++;
                Visit(new Cell(cell.X + 1, cell.Z), withDecor, ref count);
                Visit(new Cell(cell.X - 1, cell.Z), withDecor, ref count);
                Visit(new Cell(cell.X, cell.Z + 1), withDecor, ref count);
                Visit(new Cell(cell.X, cell.Z - 1), withDecor, ref count);
            }

            return aisles;
        }

        private void Visit(Cell cell, bool withDecor, ref int count)
        {
            if (!_grid.Map.Contains(cell)) return;

            int index = cell.X + cell.Z * _grid.Map.Width;
            if (_isReached[index] || !_grid.KindAt(index).IsWalkable()) return;
            if (withDecor && (IsAdded(cell) || _grid.IsBlockedAt(index, _ignoredId))) return;

            _isReached[index] = true;
            _toVisit[count++] = index;
        }

        private bool IsAdded(Cell cell) =>
            cell.X >= _addedFrom.X && cell.X <= _addedTo.X && cell.Z >= _addedFrom.Z && cell.Z <= _addedTo.Z;

        private Cell CellAt(int index) => new Cell(index % _grid.Map.Width, index / _grid.Map.Width);
    }
}
