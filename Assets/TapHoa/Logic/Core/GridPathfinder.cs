using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The <see cref="IPathfinder"/> of the game: A* over the four neighbours of a cell, then straight lines where
    /// a strip of <see cref="SharedTuning.PathClearance"/> is free. The same layout always gives the same way.
    /// Rules: ADR-0005, sections 3 to 5. Main thread only. Allocates only on the first call, when the size of the
    /// map changes and when the caller's list has to grow.
    /// </summary>
    /// <example><code>var pathfinder = new GridPathfinder(layout, sharedTuning, log);</code></example>
    public sealed class GridPathfinder : IPathfinder
    {
        private const int NoCell = -1;

        private readonly IShopLayoutRead _layout;
        private readonly ITuned<SharedTuning> _tuning;
        private readonly ILog _log;

        // Buffers, one entry for each cell. Index x + z * width.
        // The floor is copied once for each way, because a way looks at the same cells many times.
        private CellFloor[] _floors;
        private int[] _costs = Array.Empty<int>();
        private int[] _parents;
        private bool[] _isDone;
        private bool[] _isOnPath;
        private OpenCells _open;

        // The way before smoothing: the start point, middles of cells, the end point.
        private Vector2[] _points;
        private int _pointCount;

        private int _width;
        private int _depth;
        private Vector2 _gridCorner;
        private int _decorCost;
        private float _clearance;

        /// <summary>Makes a pathfinder. It reads the map at each call, so the layout may still be empty.</summary>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        /// <example><code>var pathfinder = new GridPathfinder(layout, sharedTuning, log);</code></example>
        public GridPathfinder(IShopLayoutRead layout, ITuned<SharedTuning> tuning, ILog log)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <inheritdoc/>
        public bool TryFindPath(Vector2 from, Vector2 to, List<Vector2> result)
        {
            result.Clear();
            Prepare();

            Endpoint start = Locate(from);
            Endpoint end = Locate(to);
            if (start.Cell == NoCell || !Search(start.Cell, end.Cell))
            {
                _log.Error($"Path: no way from {from} to {to}, the map is wrong or not loaded");
                return false;
            }

            CollectPoints(start, end);
            if (start.IsReplaced) result.Add(start.Point);
            AddStraightened(result);
            if (end.IsOffGrid) result.Add(to);
            return true;
        }

        private void Prepare()
        {
            _width = _layout.Width;
            _depth = _layout.Depth;
            _decorCost = _tuning.Value.DecorPathCost;
            _clearance = _tuning.Value.PathClearance;
            int count = _width * _depth;
            if (count > 0) _gridCorner = _layout.CellCenter(default) - new Vector2(ShopMap.CellSize / 2f);
            if (count != _costs.Length) MakeBuffers(count);
            for (int i = 0; i < count; i++) _floors[i] = FloorOf(CellAt(i));
        }

        private CellFloor FloorOf(Cell cell)
        {
            if (!_layout.KindAt(cell).IsWalkable()) return CellFloor.Blocked;

            return _layout.HasStandingDecor(cell) ? CellFloor.Decor : CellFloor.Free;
        }

        private void MakeBuffers(int count)
        {
            _floors = new CellFloor[count];
            _costs = new int[count];
            _parents = new int[count];
            _isDone = new bool[count];
            _isOnPath = new bool[count];
            _open = new OpenCells(count);

            // Two points even when the way is a single cell.
            _points = new Vector2[count + 1];
        }

        // ADR-0005, section 4: where a way really starts or ends in the grid.
        private Endpoint Locate(Vector2 point)
        {
            if (_costs.Length == 0) return new Endpoint(NoCell, point, false, false);

            Cell cell = _layout.WorldToCell(point);
            if (FloorAt(cell.X, cell.Z) != CellFloor.Blocked) return new Endpoint(IndexOf(cell), point, false, false);

            int closest = NoCell;
            float closestDistance = float.MaxValue;
            for (int i = 0; i < _costs.Length; i++)
            {
                if (_floors[i] == CellFloor.Blocked) continue;

                float distance = Vector2.DistanceSquared(point, _layout.CellCenter(CellAt(i)));
                if (distance < closestDistance)
                {
                    closest = i;
                    closestDistance = distance;
                }
            }

            if (closest == NoCell) return new Endpoint(NoCell, point, false, false);

            return new Endpoint(closest, _layout.CellCenter(CellAt(closest)), true, !IsOnGrid(cell.X, cell.Z));
        }

        private bool IsOnGrid(int x, int z) => x >= 0 && x < _width && z >= 0 && z < _depth;

        private CellFloor FloorAt(int x, int z) => IsOnGrid(x, z) ? _floors[x + z * _width] : CellFloor.Blocked;

        private bool Search(int start, int goal)
        {
            Array.Fill(_costs, int.MaxValue);
            Array.Clear(_isDone, 0, _isDone.Length);
            _open.Clear();

            _costs[start] = 0;
            _parents[start] = NoCell;
            _open.Add(start, Estimate(start, goal));
            while (_open.TryTakeBest(out int index))
            {
                // A cell is added again each time a cheaper way to it is found.
                if (_isDone[index]) continue;

                _isDone[index] = true;
                if (index == goal) return true;

                // The order is fixed, so equal ways always end the same.
                Cell cell = CellAt(index);
                Reach(new Cell(cell.X + 1, cell.Z), index, goal);
                Reach(new Cell(cell.X - 1, cell.Z), index, goal);
                Reach(new Cell(cell.X, cell.Z + 1), index, goal);
                Reach(new Cell(cell.X, cell.Z - 1), index, goal);
            }

            return false;
        }

        private void Reach(Cell cell, int from, int goal)
        {
            CellFloor floor = FloorAt(cell.X, cell.Z);
            if (floor == CellFloor.Blocked) return;

            int index = IndexOf(cell);
            int cost = _costs[from] + 1 + (floor == CellFloor.Decor ? _decorCost : 0);
            if (cost >= _costs[index]) return;

            _costs[index] = cost;
            _parents[index] = from;
            _open.Add(index, cost + Estimate(index, goal));
        }

        // Never more than the real cost, so the way found is the cheapest.
        private int Estimate(int index, int goal) =>
            Math.Abs(index % _width - goal % _width) + Math.Abs(index / _width - goal / _width);

        // Goes from the end back to the start, then turns the points around.
        private void CollectPoints(Endpoint start, Endpoint end)
        {
            Array.Clear(_isOnPath, 0, _isOnPath.Length);
            _pointCount = 0;
            _points[_pointCount++] = end.Point;
            _isOnPath[end.Cell] = true;
            for (int i = end.Cell; i != start.Cell; i = _parents[i])
            {
                int parent = _parents[i];
                _isOnPath[parent] = true;
                if (parent != start.Cell) _points[_pointCount++] = _layout.CellCenter(CellAt(parent));
            }

            _points[_pointCount++] = start.Point;
            Array.Reverse(_points, 0, _pointCount);
        }

        // From each point goes to the farthest one that can be reached in a straight line. The next point can
        // always be reached, also where the strip does not fit.
        private void AddStraightened(List<Vector2> result)
        {
            int last = _pointCount - 1;
            int current = 0;
            while (current < last)
            {
                int next = last;
                while (next > current + 1 && !IsStripFree(_points[current], _points[next])) next--;

                // Start and end may be the middle of the same cell.
                if (result.Count == 0 || result[result.Count - 1] != _points[next]) result.Add(_points[next]);
                current = next;
            }
        }

        private bool IsStripFree(Vector2 from, Vector2 to)
        {
            // Most lines already fail in their middle, so the sides are worked out only after it.
            if (!IsLineFree(from, to)) return false;

            Vector2 direction = FloorMath.SafeNormalize(to - from);
            Vector2 side = new Vector2(-direction.Y, direction.X) * (_clearance / 2f);
            return IsLineFree(from + side, to + side) && IsLineFree(from - side, to - side);
        }

        private bool IsLineFree(Vector2 from, Vector2 to)
        {
            var line = new GridLine((from - _gridCorner) / ShopMap.CellSize, (to - _gridCorner) / ShopMap.CellSize);
            if (!IsFree(line.X, line.Z)) return false;

            while (!line.IsAtEnd)
            {
                // Through a corner the body touches both cells beside the line.
                if (line.IsAtCorner && (!IsFree(line.X + line.StepX, line.Z) || !IsFree(line.X, line.Z + line.StepZ)))
                {
                    return false;
                }

                line.MoveOn();
                if (!IsFree(line.X, line.Z)) return false;
            }

            return true;
        }

        // A straight line may not cut through decor that the way itself goes around.
        private bool IsFree(int x, int z)
        {
            CellFloor floor = FloorAt(x, z);
            return floor == CellFloor.Free
                || (floor == CellFloor.Decor && (_decorCost == 0 || _isOnPath[x + z * _width]));
        }

        private int IndexOf(Cell cell) => cell.X + cell.Z * _width;

        private Cell CellAt(int index) => new Cell(index % _width, index / _width);

        private enum CellFloor : byte
        {
            Blocked,
            Free,
            Decor,
        }

        private readonly struct Endpoint
        {
            /// <summary>Index of the cell the search uses, or NoCell.</summary>
            public readonly int Cell;

            /// <summary>The given point, or the middle of the cell that replaces it.</summary>
            public readonly Vector2 Point;

            public readonly bool IsReplaced;
            public readonly bool IsOffGrid;

            public Endpoint(int cell, Vector2 point, bool isReplaced, bool isOffGrid)
            {
                Cell = cell;
                Point = point;
                IsReplaced = isReplaced;
                IsOffGrid = isOffGrid;
            }
        }
    }
}
