using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>
    /// Solid decor on the map of tier 1: nobody walks through it, and it never closes a way. The shop and the alley meet
    /// at x 11 and 12, in the rows 3 to 5. design/gdd/clear-paths.md, AC-WAY-01 to 06.
    /// </summary>
    public class OpenWaysTests
    {
        private const float Radius = 0.3f;

        private static readonly Cell[] DoorRow = { new Cell(12, 3), new Cell(12, 4), new Cell(12, 5) };

        private LayoutRig _rig;

        [SetUp]
        public void SetUp() => _rig = new LayoutRig();

        // AC-WAY-01
        [Test]
        public void Move_AgainstATree_StopsAndSlidesAlong()
        {
            _rig.Put(LayoutRig.Tree, 6, 4);
            _rig.Put(LayoutRig.Rug, 8, 4);
            var log = new FakeLog();
            var body = new GridBody(_rig.Layout, log);
            Vector2 tree = _rig.Layout.CellCenter(new Cell(6, 4));

            Vector2 straight = body.Move(tree - new Vector2(1.5f, 0f), new Vector2(3f, 0f), Radius);
            Vector2 beside = body.Move(tree + new Vector2(-1.5f, 0.75f), new Vector2(4f, 0f), Radius);

            Assert.AreEqual(tree.X - ShopMap.CellSize / 2f - Radius, straight.X, 0.001f);
            Assert.AreEqual(tree.X + 2.5f, beside.X, 0.001f);
            Assert.IsEmpty(log.Warnings);
        }

        // AC-WAY-01: a gap of one cell is wide enough, also from the side.
        [Test]
        public void Move_BetweenTwoTrees_FitsThrough()
        {
            _rig.Put(LayoutRig.Tree, 6, 4);
            _rig.Put(LayoutRig.Tree, 6, 6);
            var body = new GridBody(_rig.Layout, new FakeLog());
            Vector2 gap = _rig.Layout.CellCenter(new Cell(6, 5));

            Vector2 position = gap + new Vector2(-1f, 0.3f);
            for (int i = 0; i < 120; i++) position = body.Move(position, new Vector2(0.06f, -0.01f), Radius);

            Assert.Greater(position.X, gap.X + 1f);
        }

        // AC-WAY-02
        [Test]
        public void FindPath_TreesInTheWay_GoesAroundEveryOne()
        {
            foreach (int z in new[] { 4, 5 }) _rig.Put(LayoutRig.Tree, 8, z);
            var path = new List<Vector2>();
            var finder = new GridPathfinder(_rig.Layout, _rig.Tuning, _rig.Log);

            Assert.IsTrue(finder.TryFindPath(
                _rig.Layout.CellCenter(new Cell(11, 4)), _rig.Layout.CellCenter(new Cell(4, 4)), path));

            Vector2 from = _rig.Layout.CellCenter(new Cell(11, 4));
            foreach (Vector2 to in path)
            {
                for (int step = 0; step <= 50; step++)
                {
                    Cell cell = _rig.Layout.WorldToCell(Vector2.Lerp(from, to, step / 50f));
                    Assert.IsTrue(_rig.Layout.IsOpen(cell), cell.ToString());
                }

                from = to;
            }
        }

        // AC-WAY-03
        [Test]
        public void Place_LastGapOfTheDoor_IsRefusedAndNothingChanges()
        {
            _rig.Put(LayoutRig.Tree, DoorRow[0].X, DoorRow[0].Z);
            int second = _rig.Put(LayoutRig.Tree, DoorRow[1].X, DoorRow[1].Z);
            Assert.IsTrue(_rig.Layout.AddToTray(LayoutRig.Tree, 30).Ok);
            string before = _rig.Layout.Capture();

            Assert.IsFalse(_rig.Layout.IsValid(LayoutRig.Tree, DoorRow[2], Facing.Deg0));
            Assert.AreEqual(LayoutFail.ClosesWay, _rig.Layout.PlaceFromTray(0, DoorRow[2], Facing.Deg0).Fail);
            Assert.AreEqual(before, _rig.Layout.Capture());

            // What one walks over, or through, may lie there. A tree may also move into the gap that it leaves behind.
            Assert.IsTrue(_rig.Layout.IsValid(LayoutRig.Mat, DoorRow[2], Facing.Deg0));
            Assert.IsTrue(_rig.Layout.IsValid(LayoutRig.Stool, DoorRow[2], Facing.Deg0));
            Assert.IsTrue(_rig.Layout.Move(second, DoorRow[2], Facing.Deg0).Ok);
            Assert.IsTrue(_rig.Layout.IsOpen(DoorRow[1]));
        }

        // AC-WAY-04
        [Test]
        public void Place_AroundAnEmptyCorner_IsAllowedAndMovesWhoStandsThere()
        {
            var corner = new Cell(0, 8);
            var log = new FakeLog();
            var body = new GridBody(_rig.Layout, log);
            Assert.IsTrue(_rig.Layout.IsOpen(corner));

            _rig.Put(LayoutRig.Tree, 0, 7);

            Assert.IsFalse(_rig.Layout.IsOpen(corner));
            Vector2 position = body.Move(_rig.Layout.CellCenter(corner), Vector2.Zero, Radius);
            Assert.IsTrue(_rig.Layout.IsOpen(_rig.Layout.WorldToCell(position)));
            Assert.IsEmpty(log.Warnings);
        }

        // AC-WAY-05
        [Test]
        public void Restore_DecorOfAnOldFileClosesTheDoor_StopsNobodyUntilOnePieceIsAway()
        {
            _rig.Put(LayoutRig.Tree, DoorRow[0].X, DoorRow[0].Z);
            _rig.Put(LayoutRig.Tree, DoorRow[1].X, DoorRow[1].Z);
            _rig.Put(LayoutRig.Tree, 5, 4);
            string closed = _rig.Layout.Capture().Replace("\"x\":5,\"z\":4", "\"x\":12,\"z\":5");
            var old = new LayoutRig(isLoaded: false);

            Assert.IsTrue(old.Layout.TryRestore(closed, new LoadReport()));

            Assert.AreEqual(3, old.Layout.Placed.Count);
            Assert.IsTrue(DoorRow.All(old.Layout.IsOpen));
            Assert.IsTrue(old.Layout.IsValid(LayoutRig.Tree, new Cell(6, 4), Facing.Deg0));

            Assert.IsTrue(old.Layout.Stow(old.Layout.Placed[0].Id).Ok);
            Assert.IsTrue(old.Layout.IsOpen(DoorRow[0]));
            Assert.IsFalse(old.Layout.IsOpen(DoorRow[1]));
        }

        // AC-WAY-06
        [Test]
        public void IsOpen_EmptyShop_IsEveryWalkableCell()
        {
            for (int z = -1; z <= _rig.Layout.Depth; z++)
            {
                for (int x = -1; x <= _rig.Layout.Width; x++)
                {
                    var cell = new Cell(x, z);
                    Assert.AreEqual(_rig.Layout.KindAt(cell).IsWalkable(), _rig.Layout.IsOpen(cell), cell.ToString());
                }
            }

            Assert.IsFalse(new LayoutRig(isLoaded: false).Layout.IsOpen(new Cell(5, 4)));
        }
    }
}
