using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>
    /// Builds map data that passes every check. The numbers are typed here again, so a wrong edit of the asset
    /// fails a test.
    /// </summary>
    /// <example><code>
    /// ShopMapSource source = MapSamples.Tier1();
    /// source.Door = new Vector2(-1f, 2.9f); // on a shelf
    /// </code></example>
    public static class MapSamples
    {
        /// <summary>Returns the map of tier 1: design/gdd/shop-layout.md.</summary>
        public static ShopMapSource Tier1() => new ShopMapSource
        {
            Id = "map_tier1",
            Width = 16,
            Depth = 9,
            Rows = new[]
            {
                "SXXXXXXXSSSS....",
                "SLLLLLLLXXSS....",
                "SSSSSSSSLLSS....",
                "SSSSSSSSSSSSHHHH",
                "SSSSSSSSSSSSHHHH",
                "SSSLLLLLLLSSHHHH",
                "SSXXXXSSSLLL....",
                "XLLLLLSSSLLL....",
                "XLLLLLSSSLLL....",
            },
            Origin = new Vector2(-4f, -3.5f),
            AlleyPoint = new Vector2(8f, -0.2f),
            Door = new Vector2(4.6f, -0.2f),
            QueueSpots = new[]
            {
                new Vector2(-1.2f, -0.6f), new Vector2(-0.35f, -0.6f), new Vector2(0.5f, -0.6f),
                new Vector2(1.35f, -0.6f),
            },
            CounterSpot = new Vector2(-1.2f, -2.6f),
            CounterFacingDegrees = 67.5f,
            CameraFrame = new FloorRect(-2f, 5f, -2.8f, 1.8f),
        };

        /// <summary>Returns the map of tier 2, six columns wider on the left: design/gdd/shop-tier.md.</summary>
        public static ShopMapSource Tier2()
        {
            string[] wing =
            {
                "XXXXXS", "LLLLLS", "SSSSSS", "XSSSSS", "XSSSSS", "XSSSSS", "SSSSSS", "SSSSSS", "SSSSSS",
            };
            ShopMapSource source = Tier1();
            source.Id = "map_tier2";
            source.Width += 6;
            source.Rows = wing.Zip(source.Rows, (left, right) => left + right).ToArray();
            source.Origin = new Vector2(-8.5f, -3.5f);
            source.Shift = new Cell(6, 0);
            source.CameraFrame = new FloorRect(-6.5f, 5f, -2.8f, 1.8f);
            return source;
        }

        /// <summary>
        /// Returns a map of these rows, the farthest first, with its corner at (0, 0). All fixed points are on the
        /// first aisle cell, so there must be one.
        /// </summary>
        public static ShopMapSource Room(params string[] rows)
        {
            int row = Array.FindIndex(rows, text => text.Contains('L'));
            var aisle = new Vector2(rows[row].IndexOf('L') + 0.5f, rows.Length - 1 - row + 0.5f) * ShopMap.CellSize;
            return new ShopMapSource
            {
                Id = "map_tier1",
                Width = rows[0].Length,
                Depth = rows.Length,
                Rows = rows,
                AlleyPoint = aisle,
                Door = aisle,
                QueueSpots = new[] { aisle },
                CounterSpot = aisle,
            };
        }

        /// <summary>Builds a map that must have no problem, except one about cells that cannot be reached.</summary>
        public static ShopMap Build(ShopMapSource source)
        {
            var problems = new List<DataProblem>();
            Assert.IsTrue(
                MapRules.TryBuild(source, out ShopMap map, problems),
                string.Join("; ", problems.Select(problem => problem.Message)));
            return map;
        }
    }
}
