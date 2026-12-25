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
        /// <summary>
        /// Returns the map of tier 1 as it was with the door at the side. The rules do not care where the door is, so
        /// their tests stay on it. The map of the game is <see cref="StreetTier1"/>.
        /// </summary>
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
            DoorFacingDegrees = -90f,
            QueueSpots = new[]
            {
                new Vector2(-1.2f, -0.6f), new Vector2(-0.35f, -0.6f), new Vector2(0.5f, -0.6f),
                new Vector2(1.35f, -0.6f),
            },
            CounterSpot = new Vector2(-1.2f, -2.6f),
            CounterFacingDegrees = 67.5f,
            CameraFrame = new FloorRect(-2f, 5f, -2.8f, 1.8f),
        };

        /// <summary>Returns <see cref="Tier1"/> with six more columns on the left.</summary>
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
        /// Returns the map of tier 1 in the game: the door to the street and two rows of pavement in front of it.
        /// design/gdd/shop-layout.md.
        /// </summary>
        public static ShopMapSource StreetTier1() => OpenToTheStreet(Tier1());

        /// <summary>Returns the map of tier 2 in the game: design/gdd/shop-tier.md.</summary>
        public static ShopMapSource StreetTier2() => OpenToTheStreet(Tier2());

        private static ShopMapSource OpenToTheStreet(ShopMapSource source)
        {
            string left = new string('.', source.Width - 16);
            string[] street = { left + "......LLL.X.....", left + "...HHHLLLLLLL..." };
            source.Rows = source.Rows.Concat(street).ToArray();
            source.Depth = source.Rows.Length;

            // The wall of the alley with its small door, and nothing in the way behind the big one.
            source.Rows[3] = source.Rows[3].Replace("HHHH", ".HHH");
            source.Rows[4] = source.Rows[4].Replace("HHHH", "LHHH");
            source.Rows[5] = source.Rows[5].Replace("HHHH", ".HHH");
            source.Rows[8] = source.Rows[8].Replace("LLLLLSSSLLL", "LLLLLLLLLLL");
            source.Origin = new Vector2(source.Origin.X, -5f);
            source.AlleyPoint = new Vector2(8f, -4.6f);
            source.Door = new Vector2(1.65f, -3.05f);
            source.DoorFacingDegrees = 0f;
            source.CameraFrame = new FloorRect(source.CameraFrame.MinX, source.CameraFrame.MaxX, -3f, 1.8f);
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
