using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Every rule of a shop map. The startup, the menu, the check before a build and the tests all use it.
    /// Rules: ADR-0003, sections 3 and 4; ADR-0005, sections 5 and 6. Pure functions, thread-safe.
    /// </summary>
    public static class MapRules
    {
        /// <summary>
        /// Checks a map and builds it. Adds every problem to <paramref name="problems"/>, with the map ID as the
        /// source. Returns false when the map cannot be used. A walkable cell that cannot be reached from the door
        /// is an error that stops a build, but the map is still built and the method returns true.
        /// </summary>
        /// <example><code>
        /// if (!MapRules.TryBuild(asset.ToSource(), out ShopMap map, problems)) return;
        /// </code></example>
        public static bool TryBuild(ShopMapSource source, out ShopMap map, List<DataProblem> problems)
        {
            map = null;
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(source.Id)) errors.Add("the map has no ID");

            // The points can only be checked on a grid that was read without an error.
            CellKind[] kinds = ReadRows(source, errors);
            if (kinds != null)
            {
                var candidate = new ShopMap(source, kinds);
                CheckAnchors(candidate, errors);
                if (errors.Count == 0)
                {
                    map = candidate;
                    CheckAllReachable(candidate, errors);
                }
            }

            foreach (string error in errors)
            {
                problems.Add(new DataProblem(Severity.Error, source.Id, error));
            }

            return map != null;
        }

        /// <summary>
        /// Adds a warning for each point that is closer to a cell nobody walks on, or to the edge of the grid, than
        /// half of <paramref name="clearance"/>: paths get an extra bend there. The point in the alley is left out
        /// when it lies outside the grid.
        /// </summary>
        /// <param name="map">A map from <see cref="TryBuild"/>.</param>
        /// <param name="clearance"><see cref="SharedTuning.PathClearance"/>.</param>
        /// <param name="problems">The warnings are added here.</param>
        /// <example><code>MapRules.CheckClearance(map, shared.PathClearance, problems);</code></example>
        public static void CheckClearance(ShopMap map, float clearance, List<DataProblem> problems)
        {
            foreach ((string name, Vector2 point) in WalkPoints(map))
            {
                if (IsNearWall(map, point, clearance / 2f))
                {
                    problems.Add(new DataProblem(
                        Severity.Warning, map.Id, $"{name} is closer to a wall than half the path clearance"));
                }
            }
        }

        private static CellKind[] ReadRows(ShopMapSource source, List<string> errors)
        {
            string[] rows = source.Rows ?? Array.Empty<string>();
            if (source.Width < 1 || source.Depth < 1)
            {
                errors.Add($"the size {source.Width} x {source.Depth} must be 1 x 1 or more");
                return null;
            }

            if (rows.Length != source.Depth)
            {
                errors.Add($"there are {rows.Length} rows, the depth is {source.Depth}");
                return null;
            }

            int errorsBefore = errors.Count;
            for (int i = 0; i < rows.Length; i++)
            {
                int length = rows[i]?.Length ?? 0;
                if (length != source.Width)
                {
                    errors.Add($"row {i + 1} has {length} cells, the width is {source.Width}");
                }
            }

            // Before the array is made: a typing error could make it far too big.
            if (errors.Count > errorsBefore) return null;

            var kinds = new CellKind[source.Width * source.Depth];
            for (int i = 0; i < rows.Length; i++)
            {
                string row = rows[i];

                // The first row of the text is the farthest one.
                int z = source.Depth - 1 - i;
                for (int x = 0; x < row.Length; x++)
                {
                    if (!TryReadKind(row[x], out kinds[x + z * source.Width]))
                    {
                        errors.Add($"row {i + 1} has the unknown character '{row[x]}' at cell {x + 1}");
                    }
                }
            }

            return errors.Count == errorsBefore ? kinds : null;
        }

        private static bool TryReadKind(char letter, out CellKind kind)
        {
            switch (letter)
            {
                case 'S': kind = CellKind.Floor; return true;
                case 'H': kind = CellKind.Alley; return true;
                case 'L': kind = CellKind.Aisle; return true;
                case 'X': kind = CellKind.Blocked; return true;
                case '.': kind = CellKind.Outside; return true;
                default: kind = CellKind.Outside; return false;
            }
        }

        private static void CheckAnchors(ShopMap map, List<string> errors)
        {
            ShopAnchors anchors = map.Anchors;
            if (!KindUnder(map, anchors.Door).IsWalkable()) errors.Add("the door is not on a walkable cell");

            if (anchors.QueueSpots.Count == 0) errors.Add("there is no queue spot");
            for (int i = 0; i < anchors.QueueSpots.Count; i++)
            {
                if (KindUnder(map, anchors.QueueSpots[i]) != CellKind.Aisle)
                {
                    errors.Add($"queue spot {i} is not on an aisle cell");
                }
            }

            if (KindUnder(map, anchors.CounterSpot) != CellKind.Aisle)
            {
                errors.Add("the spot behind the counter is not on an aisle cell");
            }

            // Off the grid is fine: customers appear outside the picture.
            if (map.Contains(map.WorldToCell(anchors.AlleyPoint))
                && !KindUnder(map, anchors.AlleyPoint).IsWalkable())
            {
                errors.Add("the alley point is on a cell nobody walks on");
            }

            FloorRect frame = anchors.CameraFrame;
            if (!(frame.MinX <= frame.MaxX && frame.MinZ <= frame.MaxZ))
            {
                errors.Add("the camera frame has its edges in the wrong order");
            }
        }

        private static CellKind KindUnder(ShopMap map, Vector2 point) => map.KindAt(map.WorldToCell(point));

        // One error for all of them: a wall across the shop would otherwise give dozens.
        private static void CheckAllReachable(ShopMap map, List<string> errors)
        {
            var reached = new HashSet<Cell>();
            var toVisit = new Stack<Cell>();
            Visit(map, map.WorldToCell(map.Anchors.Door), reached, toVisit);
            while (toVisit.Count > 0)
            {
                Cell cell = toVisit.Pop();
                Visit(map, new Cell(cell.X + 1, cell.Z), reached, toVisit);
                Visit(map, new Cell(cell.X - 1, cell.Z), reached, toVisit);
                Visit(map, new Cell(cell.X, cell.Z + 1), reached, toVisit);
                Visit(map, new Cell(cell.X, cell.Z - 1), reached, toVisit);
            }

            int cutOff = 0;
            Cell first = default;
            for (int i = 0; i < map.Width * map.Depth; i++)
            {
                var cell = new Cell(i % map.Width, i / map.Width);
                if (!map.KindAt(cell).IsWalkable() || reached.Contains(cell)) continue;
                if (cutOff == 0) first = cell;
                cutOff++;
            }

            if (cutOff > 0)
            {
                errors.Add($"{cutOff} walkable cells cannot be reached from the door, the first is {first}");
            }
        }

        private static void Visit(ShopMap map, Cell cell, HashSet<Cell> reached, Stack<Cell> toVisit)
        {
            if (map.KindAt(cell).IsWalkable() && reached.Add(cell)) toVisit.Push(cell);
        }

        private static IEnumerable<(string Name, Vector2 Point)> WalkPoints(ShopMap map)
        {
            ShopAnchors anchors = map.Anchors;
            yield return ("the door", anchors.Door);
            yield return ("the spot behind the counter", anchors.CounterSpot);
            for (int i = 0; i < anchors.QueueSpots.Count; i++)
            {
                yield return ($"queue spot {i}", anchors.QueueSpots[i]);
            }

            if (map.Contains(map.WorldToCell(anchors.AlleyPoint)))
            {
                yield return ("the alley point", anchors.AlleyPoint);
            }
        }

        private static bool IsNearWall(ShopMap map, Vector2 point, float distance)
        {
            // Rounding of positions typed with two decimals, far below what a player can see.
            const float Tolerance = 0.0001f;

            Cell from = map.WorldToCell(point - new Vector2(distance));
            Cell to = map.WorldToCell(point + new Vector2(distance));
            var halfCell = new Vector2(ShopMap.CellSize / 2f);
            for (int z = from.Z; z <= to.Z; z++)
            {
                for (int x = from.X; x <= to.X; x++)
                {
                    var cell = new Cell(x, z);
                    if (map.KindAt(cell).IsWalkable()) continue;

                    Vector2 middle = map.CellCenter(cell);
                    Vector2 closest = Vector2.Clamp(point, middle - halfCell, middle + halfCell);
                    if (Vector2.Distance(point, closest) < distance - Tolerance) return true;
                }
            }

            return false;
        }
    }
}
