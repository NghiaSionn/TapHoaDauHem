using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>AC-1, AC-3 and AC-4 of shop-layout story 001: coordinates and the rules of a map.</summary>
    public class MapRulesTests
    {
        private const float Clearance = 0.5f;

        // AC-1

        [Test]
        public void CellCenter_Tier1_IsTheOneOfTheGdd()
        {
            ShopMap map = MapSamples.Build(MapSamples.Tier1());

            Vector2 center = map.CellCenter(new Cell(3, 4));

            Assert.AreEqual(-1.375f, center.X, 0.001f);
            Assert.AreEqual(-0.125f, center.Y, 0.001f);
        }

        [TestCase(-1.2f, 0.4f, 3, 5, CellKind.Floor)]
        [TestCase(-1.75f, 0f, 3, 4, CellKind.Floor)]
        [TestCase(-5f, 0f, -2, 4, CellKind.Outside)]
        [TestCase(6f, 3f, 13, 8, CellKind.Outside)]
        [TestCase(8f, -0.2f, 16, 4, CellKind.Outside)]
        [TestCase(0f, 3.3f, 5, 9, CellKind.Outside)]
        [TestCase(0f, -3.6f, 5, -1, CellKind.Outside)]
        [TestCase(5.5f, 0f, 12, 4, CellKind.Alley)]
        [TestCase(-1.2f, -2.6f, 3, 1, CellKind.Aisle)]
        [TestCase(-1f, 2.8f, 4, 8, CellKind.Blocked)]
        public void WorldToCell_Tier1_GivesTheCellAndItsKind(float x, float z, int cellX, int cellZ, CellKind kind)
        {
            ShopMap map = MapSamples.Build(MapSamples.Tier1());

            Cell cell = map.WorldToCell(new Vector2(x, z));

            Assert.AreEqual(new Cell(cellX, cellZ), cell);
            Assert.AreEqual(kind, map.KindAt(cell));
        }

        [Test]
        public void WorldToCell_CenterOfEveryCell_GivesTheSameCell()
        {
            ShopMap map = MapSamples.Build(MapSamples.Tier1());
            for (int x = -3; x < map.Width + 3; x++)
            {
                for (int z = -3; z < map.Depth + 3; z++)
                {
                    var cell = new Cell(x, z);
                    Assert.AreEqual(cell, map.WorldToCell(map.CellCenter(cell)));
                }
            }
        }

        [Test]
        public void Anchors_Tier1_AreTheOnesOfTheSource()
        {
            ShopMapSource source = MapSamples.Tier1();

            ShopAnchors anchors = MapSamples.Build(source).Anchors;

            Assert.AreEqual(source.AlleyPoint, anchors.AlleyPoint);
            Assert.AreEqual(source.Door, anchors.Door);
            CollectionAssert.AreEqual(source.QueueSpots, anchors.QueueSpots);
            Assert.AreEqual(source.CounterSpot, anchors.CounterSpot);
            Assert.AreEqual(67.5f, anchors.CounterFacingDegrees);
            Assert.AreEqual(-2f, anchors.CameraFrame.MinX);
            Assert.AreEqual(5f, anchors.CameraFrame.MaxX);
            Assert.AreEqual(-2.8f, anchors.CameraFrame.MinZ);
            Assert.AreEqual(1.8f, anchors.CameraFrame.MaxZ);
        }

        [TestCase(CellKind.Outside, false)]
        [TestCase(CellKind.Floor, true)]
        [TestCase(CellKind.Alley, true)]
        [TestCase(CellKind.Aisle, true)]
        [TestCase(CellKind.Blocked, false)]
        public void IsWalkable_EachKind_FollowsTheGdd(CellKind kind, bool expected) =>
            Assert.AreEqual(expected, kind.IsWalkable());

        // AC-3

        private static readonly (string Name, Action<ShopMapSource> Break, string Mention)[] BrokenMaps =
        {
            ("no ID", s => s.Id = " ", "ID"),
            ("no size", s => s.Width = 0, "size"),
            ("width too big for any array", s => s.Width = 300_000_000, "row 1 has 16"),
            ("no rows", s => s.Rows = null, "0 rows"),
            ("row missing", s => s.Rows = s.Rows.Skip(1).ToArray(), "8 rows"),
            ("short row", s => s.Rows[2] = "SSSSSSSSLLSS...", "row 3 has 15"),
            ("null row", s => s.Rows[0] = null, "row 1 has 0"),
            ("unknown letter", s => s.Rows[3] = "SSsSSSSSSSSSHHHH", "'s' at cell 3"),
            ("no queue", s => s.QueueSpots = null, "no queue"),
            ("queue on floor", s => s.QueueSpots[2] = new Vector2(0.5f, 0f), "queue spot 2"),
            ("counter spot on the counter", s => s.CounterSpot = new Vector2(-1.2f, -1.7f), "behind the counter"),
            ("counter spot on floor", s => s.CounterSpot = new Vector2(1f, -2.6f), "behind the counter"),
            ("door on a shelf", s => s.Door = new Vector2(-1f, 2.9f), "door"),
            ("door off the grid", s => s.Door = new Vector2(9f, 0f), "door"),
            ("alley point on a shelf", s => s.AlleyPoint = new Vector2(-1f, 2.9f), "alley point"),
            ("alley point on an outside cell", s => s.AlleyPoint = new Vector2(6f, 2f), "alley point"),
            ("camera x reversed", s => s.CameraFrame = new FloorRect(5f, -2f, -2.8f, 1.8f), "camera"),
            ("camera z reversed", s => s.CameraFrame = new FloorRect(-2f, 5f, 1.8f, -2.8f), "camera"),
            ("camera not a number", s => s.CameraFrame = new FloorRect(float.NaN, 5f, -2.8f, 1.8f), "camera"),
        };

        [Test]
        public void TryBuild_OneThingBroken_IsRefusedWithOneError(
            [Range(0, 18)] int index)
        {
            (string name, Action<ShopMapSource> breakIt, string mention) = BrokenMaps[index];
            ShopMapSource source = MapSamples.Tier1();
            breakIt(source);
            var problems = new List<DataProblem>();

            bool isBuilt = MapRules.TryBuild(source, out ShopMap map, problems);

            Assert.IsFalse(isBuilt, name);
            Assert.IsNull(map);
            Assert.AreEqual(source.Width > 16 ? 9 : 1, problems.Count, name);
            Assert.AreEqual(Severity.Error, problems[0].Severity);
            Assert.AreEqual(source.Id, problems[0].Source);
            StringAssert.Contains(mention, problems[0].Message);
        }

        [Test]
        public void TryBuild_TwoCellsCutOff_IsBuiltWithOneError()
        {
            var problems = new List<DataProblem>();

            bool isBuilt = MapRules.TryBuild(
                MapSamples.Room("SXS", "XLX", "LXX"), out ShopMap map, problems);

            Assert.IsTrue(isBuilt);
            Assert.IsNotNull(map);
            Assert.AreEqual(1, problems.Count);
            Assert.AreEqual(Severity.Error, problems[0].Severity);
            StringAssert.Contains("3 walkable cells", problems[0].Message);
            StringAssert.Contains("(0, 0)", problems[0].Message);
        }

        [Test]
        public void TryBuild_SourceChangedLater_LeavesTheMapAlone()
        {
            ShopMapSource source = MapSamples.Tier1();
            ShopMap map = MapSamples.Build(source);

            source.QueueSpots[0] = Vector2.Zero;

            Assert.AreEqual(new Vector2(-1.2f, -0.85f), map.Anchors.QueueSpots[0]);
        }

        // AC-4

        [Test]
        public void CheckClearance_Tier1_FindsNothing()
        {
            var problems = new List<DataProblem>();

            MapRules.CheckClearance(MapSamples.Build(MapSamples.Tier1()), Clearance, problems);

            Assert.IsEmpty(problems);
        }

        // The counter fills x -2.5 to 0.5 and z -2 to -1.25. The alley ends at z -1.25, the grid at x -4 and x 8.
        [TestCase("door", 5.3f, -1.05f, true)]
        [TestCase("door", 5.3f, -1f, false)]
        [TestCase("behind", -1.2f, -2.2f, true)]
        [TestCase("behind", -1.2f, -2.25f, false)]
        [TestCase("behind", -3.8f, -2.4f, true)]
        [TestCase("behind", -3.75f, -2.4f, false)]
        [TestCase("queue spot 3", 0.6f, -1.1f, true)]
        [TestCase("queue spot 3", 0.68f, -1.07f, false)]
        [TestCase("alley", 7.9f, 0f, true)]
        [TestCase("alley", 7.75f, 0f, false)]
        [TestCase("alley", 8.1f, 0f, false)]
        public void CheckClearance_PointNearAWall_WarnsBelowHalfTheClearance(
            string point, float x, float z, bool warns)
        {
            ShopMapSource source = MapSamples.Tier1();
            var place = new Vector2(x, z);
            if (point == "door") source.Door = place;
            else if (point == "behind") source.CounterSpot = place;
            else if (point == "alley") source.AlleyPoint = place;
            else source.QueueSpots[3] = place;
            var problems = new List<DataProblem>();

            MapRules.CheckClearance(MapSamples.Build(source), Clearance, problems);

            Assert.AreEqual(warns ? 1 : 0, problems.Count);
            if (!warns) return;
            Assert.AreEqual(Severity.Warning, problems[0].Severity);
            Assert.AreEqual("map_tier1", problems[0].Source);
            StringAssert.Contains(point, problems[0].Message);
        }
    }
}
