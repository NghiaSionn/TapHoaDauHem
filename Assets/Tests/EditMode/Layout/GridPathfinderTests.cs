using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>AC-1, AC-2 and AC-4 of shop-layout story 004.</summary>
    public class GridPathfinderTests
    {
        private static readonly string[] OpenRoom =
        {
            "SSSSSSSSS",
            "SSSSSSSSS",
            "SSSSSSSSS",
            "SSSSSSSSS",
            "LSSSSSSSS",
        };

        private readonly List<Vector2> _path = new List<Vector2>();

        [SetUp]
        public void SetUp() => _path.Clear();

        // AC-1

        [Test]
        public void TryFindPath_OpenRoom_IsOneStraightLine()
        {
            var rig = new LayoutRig(MapSamples.Room(OpenRoom));

            Find(rig, At(0, 0), At(8, 4));

            CollectionAssert.AreEqual(new[] { At(8, 4) }, _path);
        }

        [Test]
        public void TryFindPath_ShelfInTheWay_GoesAroundWithRoomForTheBody()
        {
            var rig = new LayoutRig(MapSamples.Room("SSSSS", "SXXXS", "SSSSS", "LSSSS"));

            Find(rig, At(2, 0), At(2, 3));

            PathProbe.AssertWalkable(rig.Layout, At(2, 0), _path);
            Assert.AreEqual(At(2, 3), _path.Last());
            Assert.Greater(_path.Count, 1);
        }

        [TestCase(3, true)]
        [TestCase(1, false)]
        [TestCase(0, false)]
        public void TryFindPath_StoolInTheWay_GoesAroundWhenThatIsCheaper(int decorCost, bool goesAround)
        {
            var rig = new LayoutRig(MapSamples.Room(OpenRoom));
            rig.Tuning.Value = LayoutRig.Numbers(decorPathCost: decorCost);
            rig.Put(LayoutRig.Stool, 4, 2);

            Find(rig, At(0, 2), At(8, 2));

            Assert.AreEqual(goesAround, !Cells(rig, At(0, 2)).Contains(new Cell(4, 2)));
            Assert.AreEqual(goesAround, _path.Count > 1);
        }

        // A way around of 2 cells for a cost of 1: straight through is cheaper.
        [Test]
        public void TryFindPath_StoolCheaperThanTheWayAround_GoesThrough()
        {
            var rig = new LayoutRig(MapSamples.Room(OpenRoom));
            rig.Tuning.Value = LayoutRig.Numbers(decorPathCost: 1);
            for (int z = 1; z < 4; z++) rig.Put(LayoutRig.Stool, 4, z);

            Find(rig, At(0, 2), At(8, 2));

            CollectionAssert.AreEqual(new[] { At(8, 2) }, _path);
        }

        [Test]
        public void TryFindPath_RowOfStoolsWithAFarGap_GoesThroughTheRow()
        {
            var rig = new LayoutRig(MapSamples.Room(OpenRoom));
            for (int x = 0; x < 8; x++) rig.Put(LayoutRig.Stool, x, 2);

            Find(rig, At(0, 0), At(0, 4));

            Assert.IsTrue(Cells(rig, At(0, 0)).Contains(new Cell(0, 2)));
            Assert.AreEqual(At(0, 4), _path.Last());
        }

        [Test]
        public void TryFindPath_RowOfStoolsWithANearGap_TakesTheGap()
        {
            var rig = new LayoutRig(MapSamples.Room(OpenRoom));
            for (int x = 0; x < 9; x++)
            {
                if (x != 1) rig.Put(LayoutRig.Stool, x, 2);
            }

            Find(rig, At(0, 0), At(0, 4));

            Assert.IsFalse(Cells(rig, At(0, 0)).Any(rig.Layout.HasStandingDecor));
        }

        [Test]
        public void TryFindPath_RugInTheWay_WalksStraightOverIt()
        {
            var rig = new LayoutRig(MapSamples.Room(OpenRoom));
            rig.Put(LayoutRig.Rug, 4, 2);

            Find(rig, At(0, 2), At(8, 2));

            CollectionAssert.AreEqual(new[] { At(8, 2) }, _path);
        }

        // The straight line passes 0.09 m from the corner of the shelf, which is on its left or on its right.
        [TestCase(0.16f, true, false)]
        [TestCase(0.2f, false, false)]
        [TestCase(0.16f, true, true)]
        [TestCase(0.2f, false, true)]
        public void TryFindPath_CornerNearTheLine_CutsItOnlyWhenTheBodyFits(
            float clearance, bool isStraight, bool isOnTheRight)
        {
            var rig = new LayoutRig(isOnTheRight
                ? MapSamples.Room("LSSSS", "SXSSS", "SSSSS")
                : MapSamples.Room("SSSSS", "SXSSS", "LSSSS"));
            rig.Tuning.Value = LayoutRig.Numbers(pathClearance: clearance);
            Vector2 from = At(0, isOnTheRight ? 2 : 0);

            Find(rig, from, At(4, 1));

            PathProbe.AssertWalkable(rig.Layout, from, _path);
            Assert.AreEqual(isStraight, _path.Count == 1);
        }

        // The line goes exactly through the corner of four cells. It needs both cells beside it.
        [TestCase("SSS", "SSS", "SLS", true)]
        [TestCase("SSS", "XSS", "SLS", false)]
        [TestCase("SSS", "SSS", "SXL", false)]
        [TestCase("SSS", "SXS", "SLS", false)]
        public void TryFindPath_LineThroughACorner_IsStraightOnlyWithoutAShelfBesideIt(
            string far, string middle, string near, bool isStraight)
        {
            var rig = new LayoutRig(MapSamples.Room(far, middle, near));
            rig.Tuning.Value = LayoutRig.Numbers(pathClearance: 0f);

            Find(rig, At(0, 0), middle[1] == 'X' ? At(2, 2) : At(1, 1));

            PathProbe.AssertWalkable(rig.Layout, At(0, 0), _path);
            Assert.AreEqual(isStraight, _path.Count == 1);
        }

        // AC-2

        [Test]
        public void TryFindPath_FromTheAlleyPoint_EntersAtTheClosestCell()
        {
            var rig = new LayoutRig();

            Find(rig, rig.Layout.Anchors.AlleyPoint, rig.Layout.Anchors.Door);

            Assert.AreEqual(rig.Layout.CellCenter(new Cell(15, 4)), _path[0]);
            Assert.AreEqual(rig.Layout.Anchors.Door, _path.Last());
            Assert.AreEqual(2, _path.Count);
        }

        [Test]
        public void TryFindPath_ToTheAlleyPoint_LeavesAtTheClosestCell()
        {
            var rig = new LayoutRig();

            Find(rig, rig.Layout.Anchors.Door, rig.Layout.Anchors.AlleyPoint);

            CollectionAssert.AreEqual(
                new[] { rig.Layout.CellCenter(new Cell(15, 4)), rig.Layout.Anchors.AlleyPoint }, _path);
        }

        // (-0.9, 2.9) is on the shelf cell (4, 8), (5.8, 2.1) on the outside cell (13, 7).
        [TestCase(-0.9f, 2.9f, 4, 7)]
        [TestCase(5.8f, 2.1f, 11, 7)]
        public void TryFindPath_PointOnACellNobodyWalksOn_UsesTheClosestWalkableCell(
            float x, float z, int cellX, int cellZ)
        {
            var rig = new LayoutRig();
            var point = new Vector2(x, z);
            Vector2 closest = rig.Layout.CellCenter(new Cell(cellX, cellZ));

            Find(rig, rig.Layout.Anchors.Door, point);
            Assert.AreEqual(closest, _path.Last());

            Find(rig, point, rig.Layout.Anchors.Door);
            Assert.AreEqual(closest, _path[0]);
            Assert.AreEqual(rig.Layout.Anchors.Door, _path.Last());
        }

        [TestCase(0.1f, 0.1f)]
        [TestCase(0f, 0f)]
        public void TryFindPath_InsideOneCell_IsTheEndPoint(float x, float z)
        {
            var rig = new LayoutRig();
            Vector2 from = rig.Layout.CellCenter(new Cell(5, 4));

            Find(rig, from, from + new Vector2(x, z));

            CollectionAssert.AreEqual(new[] { from + new Vector2(x, z) }, _path);
        }

        [Test]
        public void TryFindPath_BothEndsOffTheGridAtOneCell_HasBothPoints()
        {
            var rig = new LayoutRig();
            var to = new Vector2(8.5f, -0.1f);

            Find(rig, rig.Layout.Anchors.AlleyPoint, to);

            CollectionAssert.AreEqual(new[] { rig.Layout.CellCenter(new Cell(15, 4)), to }, _path);
        }

        [Test]
        public void TryFindPath_ListWithOldPoints_IsEmptiedFirst()
        {
            var rig = new LayoutRig(MapSamples.Room(OpenRoom));
            _path.Add(new Vector2(99f, 99f));

            Assert.IsTrue(Create(rig).TryFindPath(At(0, 0), At(3, 0), _path));

            CollectionAssert.AreEqual(new[] { At(3, 0) }, _path);
        }

        [Test]
        public void TryFindPath_NoWay_IsFalseWithAnEmptyListAndOneError()
        {
            var rig = new LayoutRig(MapSamples.Room("SXS", "LXS"));
            _path.Add(new Vector2(99f, 99f));

            Assert.IsFalse(Create(rig).TryFindPath(At(0, 0), At(2, 0), _path));

            Assert.IsEmpty(_path);
            Assert.AreEqual(1, rig.Log.Errors.Count);
        }

        [Test]
        public void TryFindPath_NotLoadedYet_FailsAndWorksAfterLoading()
        {
            var rig = new LayoutRig(isLoaded: false);
            GridPathfinder pathfinder = Create(rig);
            var from = new Vector2(4.6f, -0.2f);
            var to = new Vector2(-1.2f, -0.85f);

            Assert.IsFalse(pathfinder.TryFindPath(from, to, _path));
            Assert.IsEmpty(_path);
            Assert.AreEqual(1, rig.Log.Errors.Count);

            rig.Layout.SetNewGame();
            Assert.IsTrue(pathfinder.TryFindPath(from, to, _path));
            Assert.AreEqual(to, _path.Last());
            Assert.AreEqual(1, rig.Log.Errors.Count);
        }

        [TestCase("layout")]
        [TestCase("tuning")]
        [TestCase("log")]
        public void Constructor_NullParameter_ThrowsWithItsName(string missing)
        {
            var rig = new LayoutRig();

            var exception = Assert.Throws<ArgumentNullException>(() => new GridPathfinder(
                missing == "layout" ? null : rig.Layout,
                missing == "tuning" ? null : rig.Tuning,
                missing == "log" ? null : rig.Log));

            Assert.AreEqual(missing, exception.ParamName);
        }

        // AC-4

        [Test]
        public void TryFindPath_EightWaysWithSeventyPieces_TakeUnderAMillisecondAndAllocateNothing()
        {
            var rig = new LayoutRig();
            ShopLayoutTests.FillWithStools(rig, 70);
            GridPathfinder pathfinder = Create(rig);
            Vector2 alley = rig.Layout.Anchors.AlleyPoint;
            Vector2[] places =
            {
                new Vector2(-2.4f, 1.75f), new Vector2(-0.65f, 1.75f), new Vector2(1.1f, 1.75f),
                new Vector2(2.9f, 1.04f),
            };
            bool isFound = true;
            void FindEight()
            {
                foreach (Vector2 place in places)
                {
                    isFound &= pathfinder.TryFindPath(alley, place, _path);
                    isFound &= pathfinder.TryFindPath(place, rig.Layout.Anchors.CounterSpot, _path);
                }
            }

            FindEight();
            double best = double.MaxValue;
            for (int round = 0; round < 50; round++)
            {
                var stopwatch = Stopwatch.StartNew();
                FindEight();
                best = Math.Min(best, stopwatch.Elapsed.TotalMilliseconds);
            }

            TestContext.WriteLine($"Eight ways: {best:F3} ms");
            Assert.IsTrue(isFound);
            Assert.Less(best, 1.0);
            Assert.That(FindEight, Is.Not.AllocatingGCMemory());
        }

        private void Find(LayoutRig rig, Vector2 from, Vector2 to)
        {
            Assert.IsTrue(Create(rig).TryFindPath(from, to, _path));
            Assert.IsNotEmpty(_path);
            Assert.IsEmpty(rig.Log.Errors);
        }

        private HashSet<Cell> Cells(LayoutRig rig, Vector2 from) => PathProbe.CellsOn(rig.Layout, from, _path);

        private static GridPathfinder Create(LayoutRig rig) => new GridPathfinder(rig.Layout, rig.Tuning, rig.Log);

        // The middle of a cell of a room, whose corner is at (0, 0).
        private static Vector2 At(int x, int z) => new Vector2(x + 0.5f, z + 0.5f) * ShopMap.CellSize;
    }
}
