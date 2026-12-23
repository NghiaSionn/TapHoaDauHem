using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>Looks at a found way: which cells it touches, and what the cheapest way costs.</summary>
    /// <example><code>PathProbe.AssertWalkable(rig.Layout, from, path);</code></example>
    internal static class PathProbe
    {
        private const float SampleStep = 0.01f;
        private const int Unreached = int.MaxValue;

        /// <summary>Returns every cell on the way, one point each centimetre.</summary>
        public static HashSet<Cell> CellsOn(IShopLayoutRead layout, Vector2 from, IReadOnlyList<Vector2> path)
        {
            var cells = new HashSet<Cell>();
            Vector2 start = from;
            foreach (Vector2 end in path)
            {
                int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(start, end) / SampleStep));
                for (int i = 0; i <= steps; i++)
                {
                    cells.Add(layout.WorldToCell(Vector2.Lerp(start, end, (float)i / steps)));
                }

                start = end;
            }

            return cells;
        }

        /// <summary>Fails when the way touches a cell of the grid that nobody walks on.</summary>
        public static void AssertWalkable(IShopLayoutRead layout, Vector2 from, IReadOnlyList<Vector2> path)
        {
            foreach (Cell cell in CellsOn(layout, from, path))
            {
                bool isInGrid = cell.X >= 0 && cell.X < layout.Width && cell.Z >= 0 && cell.Z < layout.Depth;
                if (isInGrid && !layout.KindAt(cell).IsWalkable())
                {
                    Assert.Fail($"The way from {from} touches {cell}: {string.Join(" ", path)}");
                }
            }
        }

        /// <summary>
        /// The cost of the cheapest way to every cell, by index x + z * width. Goes over the whole grid until
        /// nothing gets cheaper: slow, but not the method of the game.
        /// </summary>
        public static int[] CheapestCosts(IShopLayoutRead layout, Cell start, int decorCost)
        {
            int width = layout.Width;
            var costs = new int[width * layout.Depth];
            Array.Fill(costs, Unreached);
            costs[start.X + start.Z * width] = 0;
            bool hasChanged = true;
            while (hasChanged)
            {
                hasChanged = false;
                for (int i = 0; i < costs.Length; i++)
                {
                    var cell = new Cell(i % width, i / width);
                    if (!layout.KindAt(cell).IsWalkable()) continue;

                    int enter = layout.HasStandingDecor(cell) ? 1 + decorCost : 1;
                    int before = Unreached;
                    if (cell.X > 0) before = Math.Min(before, costs[i - 1]);
                    if (cell.X < width - 1) before = Math.Min(before, costs[i + 1]);
                    if (cell.Z > 0) before = Math.Min(before, costs[i - width]);
                    if (cell.Z < layout.Depth - 1) before = Math.Min(before, costs[i + width]);
                    if (before == Unreached || before + enter >= costs[i]) continue;

                    costs[i] = before + enter;
                    hasChanged = true;
                }
            }

            return costs;
        }

        /// <summary>The cost of a way that was not straightened: one point for each cell.</summary>
        public static int CostOf(IShopLayoutRead layout, Cell start, IReadOnlyList<Vector2> path, int decorCost)
        {
            int cost = 0;
            Cell last = start;
            foreach (Vector2 point in path)
            {
                Cell cell = layout.WorldToCell(point);
                if (cell.Equals(last)) continue;

                Assert.AreEqual(1, Math.Abs(cell.X - last.X) + Math.Abs(cell.Z - last.Z), "Not a neighbour");
                cost += layout.HasStandingDecor(cell) ? 1 + decorCost : 1;
                last = cell;
            }

            return cost;
        }
    }
}
