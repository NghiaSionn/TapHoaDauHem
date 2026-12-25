using System;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Moves a circle over the shop grid. Blocked and outside cells are solid squares, everything else is free, decor
    /// too. It reads each cell at every move, so a shelf that moves counts at once. There is no height, so nothing can
    /// be climbed. Rules: ADR-0008, section 1. Main thread only, allocates nothing except when it logs.
    /// </summary>
    /// <example><code>Position = _body.Move(Position, velocity * realDelta, tuning.BodyRadius);</code></example>
    public sealed class GridBody
    {
        private const int MaxPushes = 4;

        // A numeric tolerance in metres, not a balance value.
        private const float Tolerance = 0.0001f;

        private readonly IShopLayoutRead _layout;
        private readonly ILog _log;

        /// <summary>The log gets a warning when the circle has to jump out of a solid cell.</summary>
        public GridBody(IShopLayoutRead layout, ILog log)
        {
            _layout = layout;
            _log = log;
        }

        /// <summary>
        /// Returns where the circle ends up. It slides along solid cells. When it starts inside one it first goes to
        /// the middle of the nearest free cell, also with a <paramref name="delta"/> of zero.
        /// </summary>
        /// <param name="from">The middle of the circle now, in metres.</param>
        /// <param name="delta">How far it wants to go, in metres.</param>
        /// <param name="radius">Less than half a cell, or it may find no free place.</param>
        /// <example><code>Vector2 next = body.Move(position, new Vector2(0.1f, 0f), 0.3f);</code></example>
        public Vector2 Move(Vector2 from, Vector2 delta, float radius)
        {
            Vector2 position = from;
            if (!TryPushOut(ref position, radius))
            {
                position = NearestFree(from, false);

                // The player may put decor on the shopkeeper, or all around.
                if (!_layout.KindAt(_layout.WorldToCell(from)).IsWalkable())
                {
                    _log.Warning($"Body at {from} is inside a wall, moved to {position}");
                }
            }

            // Short enough that no step crosses a corner.
            int steps = (int)MathF.Ceiling(delta.Length() / (radius / 2f));
            Vector2 step = steps > 0 ? delta / steps : Vector2.Zero;
            for (int i = 0; i < steps; i++)
            {
                Vector2 next = position + step;
                if (TryPushOut(ref next, radius)) position = next;
            }

            return position;
        }

        /// <summary>
        /// Returns the middle of the cell nearest to a point that one can walk on, or the point itself when there is
        /// none.
        /// </summary>
        /// <param name="from">Any point, also off the grid.</param>
        /// <param name="aisleOnly">True to take only an aisle cell, which never holds decor.</param>
        /// <example><code>Vector2 start = body.NearestFree(anchors.CounterSpot, aisleOnly: true);</code></example>
        public Vector2 NearestFree(Vector2 from, bool aisleOnly)
        {
            Vector2 best = from;
            float bestDistance = float.PositiveInfinity;
            for (int z = 0; z < _layout.Depth; z++)
            {
                for (int x = 0; x < _layout.Width; x++)
                {
                    var cell = new Cell(x, z);
                    CellKind kind = _layout.KindAt(cell);
                    if (!_layout.IsOpen(cell) || (aisleOnly && kind != CellKind.Aisle)) continue;

                    Vector2 center = _layout.CellCenter(cell);
                    float distance = Vector2.DistanceSquared(from, center);
                    if (distance >= bestDistance) continue;

                    best = center;
                    bestDistance = distance;
                }
            }

            return best;
        }

        // False when there is no way out, and then the position is of no use.
        private bool TryPushOut(ref Vector2 position, float radius)
        {
            for (int pushes = 0; ; pushes++)
            {
                if (!TryFindDeepest(position, radius, out Vector2 wall, out float distance)) return true;

                // Zero when the middle is inside a solid cell: then no direction leads out.
                if (pushes == MaxPushes || distance < Tolerance) return false;

                position = wall + (position - wall) / distance * radius;
            }
        }

        // The deepest one first. In the order of the cells, the corner of the next cell would stop a slide where two
        // shelves meet.
        private bool TryFindDeepest(Vector2 position, float radius, out Vector2 wall, out float distance)
        {
            wall = default;
            distance = radius - Tolerance;
            bool isFound = false;
            Cell middle = _layout.WorldToCell(position);
            for (int z = middle.Z - 1; z <= middle.Z + 1; z++)
            {
                for (int x = middle.X - 1; x <= middle.X + 1; x++)
                {
                    var cell = new Cell(x, z);
                    if (_layout.IsOpen(cell)) continue;

                    var half = new Vector2(ShopMap.CellSize / 2f);
                    Vector2 center = _layout.CellCenter(cell);
                    Vector2 nearest = Vector2.Clamp(position, center - half, center + half);
                    float toNearest = Vector2.Distance(position, nearest);
                    if (toNearest >= distance) continue;

                    wall = nearest;
                    distance = toNearest;
                    isFound = true;
                }
            }

            return isFound;
        }
    }
}
