using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>
    /// Shop-layout story 002. On tier 1 row z 4 is floor up to x 11 and alley from x 12, (4, 3) is aisle, (3, 2) is
    /// the counter, (13, 0) is outside.
    /// </summary>
    public class ShopLayoutTests
    {
        private const string Unknown = "decor_gone";

        // AC-1

        [TestCase(LayoutRig.Stool, 5, 4, true)]
        [TestCase(LayoutRig.Stool, 12, 4, true)]
        [TestCase(LayoutRig.Stool, 4, 3, false)]
        [TestCase(LayoutRig.Stool, 3, 2, false)]
        [TestCase(LayoutRig.Stool, 13, 0, false)]
        [TestCase(LayoutRig.Stool, -1, 4, false)]
        [TestCase(LayoutRig.Stool, 16, 4, false)]
        [TestCase(LayoutRig.Stool, 0, 9, false)]
        [TestCase(LayoutRig.Stool, 7, -1, false)]
        [TestCase(LayoutRig.Stool, int.MaxValue, 4, false)]
        [TestCase(LayoutRig.Stool, 0, int.MaxValue, false)]
        [TestCase(LayoutRig.Lamp, 11, 4, true)]
        [TestCase(LayoutRig.Lamp, 12, 4, false)]
        [TestCase(LayoutRig.Sign, 11, 4, false)]
        [TestCase(LayoutRig.Sign, 12, 4, true)]
        [TestCase(LayoutRig.Rug, 10, 4, true)]
        [TestCase(LayoutRig.Rug, 11, 4, false)]
        [TestCase(LayoutRig.Rug, 0, 5, true)]
        [TestCase(LayoutRig.Rug, 1, 6, false)]
        [TestCase(LayoutRig.Bench, 0, 7, true)]
        [TestCase(LayoutRig.Bench, 0, 8, false)]
        [TestCase(Unknown, 5, 4, false)]
        [TestCase(null, 5, 4, false)]
        public void IsValid_EmptyShop_FollowsTheKindOfEveryCell(string decorId, int x, int z, bool expected) =>
            Assert.AreEqual(expected, new LayoutRig().Layout.IsValid(decorId, new Cell(x, z), Facing.Deg0));

        // The bench at (15, 4) sticks out to the right only when it lies across.
        [TestCase(Facing.Deg0, true)]
        [TestCase(Facing.Deg90, false)]
        [TestCase(Facing.Deg180, true)]
        [TestCase(Facing.Deg270, false)]
        public void IsValid_BenchAtTheRightEdge_SwapsWidthAndDepthWhenTurned(Facing facing, bool expected) =>
            Assert.AreEqual(expected, new LayoutRig().Layout.IsValid(LayoutRig.Bench, new Cell(15, 4), facing));

        // The floor ends at x 11: a bench of 1 x 2 fits there only lengthwise.
        [TestCase(Facing.Deg0, 5, 5, true, 6, 4, false)]
        [TestCase(Facing.Deg90, 5, 5, false, 6, 4, true)]
        public void HasStandingDecor_Bench_CoversTheTurnedCells(
            Facing facing, int x1, int z1, bool first, int x2, int z2, bool second)
        {
            var rig = new LayoutRig();
            rig.Put(LayoutRig.Bench, 5, 4, facing);

            Assert.IsTrue(rig.Layout.HasStandingDecor(new Cell(5, 4)));
            Assert.AreEqual(first, rig.Layout.HasStandingDecor(new Cell(x1, z1)));
            Assert.AreEqual(second, rig.Layout.HasStandingDecor(new Cell(x2, z2)));
            Assert.IsFalse(rig.Layout.HasStandingDecor(new Cell(-1, 4)));
        }

        [Test]
        public void IsValid_TwoLayers_OnlyTheSameLayerIsInTheWay()
        {
            var rig = new LayoutRig();
            int rug = rig.Put(LayoutRig.Rug, 5, 4);
            Assert.IsTrue(rig.Layout.IsValid(LayoutRig.Stool, new Cell(6, 5), Facing.Deg0));
            Assert.IsFalse(rig.Layout.IsValid(LayoutRig.Mat, new Cell(6, 5), Facing.Deg0));
            Assert.IsFalse(rig.Layout.HasStandingDecor(new Cell(6, 5)));

            int stool = rig.Put(LayoutRig.Stool, 6, 5);

            Assert.IsFalse(rig.Layout.IsValid(LayoutRig.Lamp, new Cell(6, 5), Facing.Deg0));
            Assert.IsFalse(rig.Layout.IsValid(LayoutRig.Lamp, new Cell(6, 5), Facing.Deg0, rug));
            Assert.IsTrue(rig.Layout.IsValid(LayoutRig.Lamp, new Cell(6, 5), Facing.Deg0, stool));
            Assert.IsTrue(rig.Layout.IsValid(LayoutRig.Rug, new Cell(6, 5), Facing.Deg0, rug));
        }

        [Test]
        public void Rotate_FourTimes_GoesAroundAndKeepsTheOrigin()
        {
            var rig = new LayoutRig();
            int id = rig.Put(LayoutRig.Bench, 5, 4);
            var seen = new List<Facing>();
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(id, rig.Layout.Rotate(id).PlacedId);
                seen.Add(rig.Piece(id).Facing);
                Assert.AreEqual(new Cell(5, 4), rig.Piece(id).Origin);
            }

            CollectionAssert.AreEqual(
                new[] { Facing.Deg90, Facing.Deg180, Facing.Deg270, Facing.Deg0 }, seen);
        }

        // AC-2

        [Test]
        public void Changes_OneAfterAnother_FollowTheTableOfRuleSeven()
        {
            var rig = new LayoutRig();
            ShopLayout layout = rig.Layout;
            layout.AddToTray(LayoutRig.Stool, 40);
            layout.AddToTray(LayoutRig.Lamp, 90);
            layout.AddToTray(LayoutRig.Rug, 70);

            LayoutResult placed = layout.PlaceFromTray(1, new Cell(5, 4), Facing.Deg90);

            Assert.IsTrue(placed.Ok);
            Assert.AreEqual(1, placed.PlacedId);
            Assert.AreEqual("1 decor_lamp (5, 4) Deg90 paid 90 hearts 10", Describe(rig.Piece(1)));
            Assert.AreEqual("decor_stool 40, decor_rug 70", DescribeTray(layout));

            for (int i = 0; i < 6; i++) layout.SpendHeart(1);
            Assert.AreEqual(4, rig.Piece(1).HeartsLeft);
            layout.Move(1, new Cell(6, 5), Facing.Deg90);
            Assert.AreEqual("1 decor_lamp (6, 5) Deg90 paid 90 hearts 4", Describe(rig.Piece(1)));
            Assert.IsFalse(layout.HasStandingDecor(new Cell(5, 4)));
            layout.Rotate(1);
            Assert.AreEqual("1 decor_lamp (6, 5) Deg180 paid 90 hearts 4", Describe(rig.Piece(1)));
            layout.Move(1, new Cell(6, 5), Facing.Deg0);
            Assert.AreEqual("1 decor_lamp (6, 5) Deg0 paid 90 hearts 4", Describe(rig.Piece(1)));

            Assert.AreEqual(1, layout.Stow(1).PlacedId);
            Assert.IsEmpty(layout.Placed);
            Assert.AreEqual("decor_stool 40, decor_rug 70, decor_lamp 90", DescribeTray(layout));

            Assert.AreEqual(2, layout.PlaceFromTray(2, new Cell(5, 4), Facing.Deg0).PlacedId);
            Assert.AreEqual("2 decor_lamp (5, 4) Deg0 paid 90 hearts 10", Describe(rig.Piece(2)));
        }

        [TestCase(6, 4, 1)]
        [TestCase(6, 5, 1)]
        [TestCase(7, 4, 10)]
        [TestCase(3, 4, 10)]
        [TestCase(5, 6, 10)]
        [TestCase(5, 5, 1)]
        [TestCase(6, 6, 10)]
        [TestCase(5, 4, 1)]
        public void Move_Distance_IsTheLongerOfTheTwoSides(int x, int z, int hearts)
        {
            var rig = new LayoutRig();
            int id = rig.Put(LayoutRig.Stool, 5, 4);
            for (int i = 0; i < 9; i++) rig.Layout.SpendHeart(id);

            Assert.IsTrue(rig.Layout.Move(id, new Cell(x, z), Facing.Deg0).Ok);

            Assert.AreEqual(hearts, rig.Piece(id).HeartsLeft);
        }

        [Test]
        public void Move_TwoCellsNearer_IsNewAgain()
        {
            var rig = new LayoutRig();
            int id = rig.Put(LayoutRig.Stool, 7, 4);
            rig.Layout.SpendHeart(id);

            Assert.IsTrue(rig.Layout.Move(id, new Cell(7, 2), Facing.Deg0).Ok);

            Assert.AreEqual(10, rig.Piece(id).HeartsLeft);
        }

        [Test]
        public void PlacedIdAt_StoolOnARug_TellsTheLayersApart()
        {
            var rig = new LayoutRig();
            int rug = rig.Put(LayoutRig.Rug, 5, 4);
            int stool = rig.Put(LayoutRig.Stool, 6, 5);

            Assert.AreEqual(rug, rig.Layout.PlacedIdAt(new Cell(6, 5), DecorLayer.Floor));
            Assert.AreEqual(stool, rig.Layout.PlacedIdAt(new Cell(6, 5), DecorLayer.Standing));
            Assert.AreEqual(0, rig.Layout.PlacedIdAt(new Cell(5, 4), DecorLayer.Standing));
            Assert.AreEqual(0, rig.Layout.PlacedIdAt(new Cell(16, 4), DecorLayer.Floor));
            Assert.AreEqual(0, new LayoutRig(isLoaded: false).Layout.PlacedIdAt(default, DecorLayer.Floor));
        }

        [Test]
        public void Move_OntoItsOwnCells_LeavesTheRightCellsFull()
        {
            var rig = new LayoutRig();
            int id = rig.Put(LayoutRig.Bench, 5, 4);

            Assert.IsTrue(rig.Layout.Move(id, new Cell(5, 5), Facing.Deg0).Ok);

            Assert.IsFalse(rig.Layout.HasStandingDecor(new Cell(5, 4)));
            Assert.IsTrue(rig.Layout.HasStandingDecor(new Cell(5, 5)));
            Assert.IsTrue(rig.Layout.HasStandingDecor(new Cell(5, 6)));
        }

        [Test]
        public void SpendHeart_MoreThanThereAre_StopsAtZeroWithoutEvents()
        {
            var rig = new LayoutRig();
            int id = rig.Put(LayoutRig.Stool, 5, 4);

            for (int i = 0; i < 12; i++) rig.Layout.SpendHeart(id);

            Assert.AreEqual(0, rig.Piece(id).HeartsLeft);
            Assert.AreEqual(30, rig.Piece(id).PricePaid);
            Assert.IsEmpty(rig.Events);
        }

        [Test]
        public void Tuning_ChangedWhilePlaying_IsReadAtEachUse()
        {
            var rig = new LayoutRig();
            rig.Tuning.Value = LayoutRig.Numbers(newHearts: 3, heartMoveCells: 1, maxOwnedDecor: 1);
            int id = rig.Put(LayoutRig.Stool, 5, 4);
            Assert.AreEqual(3, rig.Piece(id).HeartsLeft);
            rig.Layout.SpendHeart(id);

            rig.Layout.Move(id, new Cell(6, 4), Facing.Deg0);

            Assert.AreEqual(3, rig.Piece(id).HeartsLeft);
            Assert.AreEqual(LayoutFail.TooManyOwned, rig.Layout.AddToTray(LayoutRig.Stool, 1).Fail);
        }

        [Test]
        public void OwnedCount_FloorAndTray_CountsBothOfTheItem()
        {
            var rig = new LayoutRig();
            rig.Put(LayoutRig.Stool, 5, 4);
            rig.Put(LayoutRig.Lamp, 6, 4);
            rig.Layout.AddToTray(LayoutRig.Stool, 1);
            rig.Layout.AddToTray(LayoutRig.Stool, 1);

            Assert.AreEqual(3, rig.Layout.OwnedCount(LayoutRig.Stool));
            Assert.AreEqual(1, rig.Layout.OwnedCount(LayoutRig.Lamp));
            Assert.AreEqual(0, rig.Layout.OwnedCount(Unknown));
        }

        // AC-3

        private static readonly (string Name, Func<ShopLayout, LayoutResult> Change, LayoutFail Fail, int Errors)[]
            Refusals =
            {
                ("place off the grid", l => l.PlaceFromTray(0, new Cell(16, 4), Facing.Deg0),
                    LayoutFail.OutsideGrid, 0),
                ("place on an aisle", l => l.PlaceFromTray(0, new Cell(4, 3), Facing.Deg0),
                    LayoutFail.WrongCellKind, 0),
                ("place on another", l => l.PlaceFromTray(0, new Cell(5, 4), Facing.Deg0), LayoutFail.Occupied, 0),
                ("tray index too high", l => l.PlaceFromTray(1, new Cell(0, 4), Facing.Deg0),
                    LayoutFail.BadTrayIndex, 0),
                ("tray index below 0", l => l.PlaceFromTray(-1, new Cell(0, 4), Facing.Deg0),
                    LayoutFail.BadTrayIndex, 0),
                ("move off the grid", l => l.Move(1, new Cell(5, -1), Facing.Deg0), LayoutFail.OutsideGrid, 0),
                ("move to the counter", l => l.Move(1, new Cell(3, 2), Facing.Deg0), LayoutFail.WrongCellKind, 0),
                ("move onto another", l => l.Move(1, new Cell(6, 4), Facing.Deg0), LayoutFail.Occupied, 0),
                ("move an unknown piece", l => l.Move(99, new Cell(0, 4), Facing.Deg0), LayoutFail.UnknownId, 1),
                ("turn into another", l => l.Rotate(1), LayoutFail.Occupied, 0),
                ("turn an unknown piece", l => l.Rotate(0), LayoutFail.UnknownId, 1),
                ("stow an unknown piece", l => l.Stow(-1), LayoutFail.UnknownId, 1),
                ("buy an unknown item", l => l.AddToTray(Unknown, 5), LayoutFail.UnknownId, 1),
                ("buy nothing", l => l.AddToTray(null, 5), LayoutFail.UnknownId, 1),
            };

        [Test]
        public void Change_Refused_SaysWhyAndChangesNothing([Range(0, 13)] int index)
        {
            (string name, Func<ShopLayout, LayoutResult> change, LayoutFail fail, int errors) = Refusals[index];
            var rig = new LayoutRig();
            rig.Put(LayoutRig.Bench, 5, 4);
            rig.Put(LayoutRig.Stool, 6, 4);
            rig.Layout.AddToTray(LayoutRig.Lamp, 9);
            rig.Events.Clear();
            string before = rig.Snapshot();

            LayoutResult result = change(rig.Layout);

            Assert.AreEqual(fail, result.Fail, name);
            Assert.IsFalse(result.Ok);
            Assert.AreEqual(0, result.PlacedId);
            Assert.AreEqual(before, rig.Snapshot());
            Assert.IsEmpty(rig.Events);
            Assert.AreEqual(errors, rig.Log.Errors.Count);
        }

        [Test]
        public void SpendHeart_UnknownPiece_LogsOneError()
        {
            var rig = new LayoutRig();

            rig.Layout.SpendHeart(4);

            Assert.AreEqual(1, rig.Log.Errors.Count);
            StringAssert.Contains("4", rig.Log.Errors[0]);
        }

        [Test]
        public void AddToTray_AtTheLimit_IsRefusedUntilThereIsRoom()
        {
            var rig = new LayoutRig();
            rig.Tuning.Value = LayoutRig.Numbers(maxOwnedDecor: 3);
            rig.Put(LayoutRig.Stool, 5, 4);
            rig.Layout.AddToTray(LayoutRig.Lamp, 1);
            Assert.IsTrue(rig.Layout.AddToTray(LayoutRig.Lamp, 1).Ok);
            rig.Events.Clear();

            LayoutResult result = rig.Layout.AddToTray(LayoutRig.Lamp, 1);

            Assert.AreEqual(LayoutFail.TooManyOwned, result.Fail);
            Assert.AreEqual(2, rig.Layout.Tray.Count);
            Assert.IsEmpty(rig.Events);
            Assert.IsEmpty(rig.Log.Errors);
        }

        [Test]
        public void AddToTray_NegativePrice_IsKeptAsZeroWithAnError()
        {
            var rig = new LayoutRig();

            Assert.IsTrue(rig.Layout.AddToTray(LayoutRig.Stool, -5).Ok);

            Assert.AreEqual(0, rig.Layout.Tray[0].PricePaid);
            Assert.AreEqual(1, rig.Log.Errors.Count);
        }

        [Test]
        public void Layout_NotLoaded_IsEmptyAndRefusesEveryChange()
        {
            var rig = new LayoutRig(isLoaded: false);
            ShopLayout layout = rig.Layout;

            Assert.AreEqual(0, layout.Width);
            Assert.AreEqual(0, layout.Depth);
            Assert.AreEqual(CellKind.Outside, layout.KindAt(new Cell(5, 4)));
            Assert.IsFalse(layout.HasStandingDecor(new Cell(5, 4)));
            Assert.IsFalse(layout.IsValid(LayoutRig.Stool, new Cell(5, 4), Facing.Deg0));
            Assert.AreEqual(LayoutFail.NotLoaded, layout.AddToTray(LayoutRig.Stool, 1).Fail);
            Assert.AreEqual(LayoutFail.NotLoaded, layout.PlaceFromTray(0, new Cell(5, 4), Facing.Deg0).Fail);
            Assert.AreEqual(LayoutFail.NotLoaded, layout.Move(1, new Cell(5, 4), Facing.Deg0).Fail);
            Assert.AreEqual(LayoutFail.NotLoaded, layout.Rotate(1).Fail);
            Assert.AreEqual(LayoutFail.NotLoaded, layout.Stow(1).Fail);
            layout.SpendHeart(1);
            Assert.Throws<InvalidOperationException>(() => _ = layout.Anchors);
            Assert.Throws<InvalidOperationException>(() => layout.CellCenter(default));
            Assert.Throws<InvalidOperationException>(() => layout.WorldToCell(default));
            Assert.IsEmpty(rig.Events);
            Assert.IsEmpty(rig.Log.Errors);
        }

        [Test]
        public void Coordinates_Loaded_AreTheOnesOfTheMap()
        {
            ShopLayout layout = new LayoutRig().Layout;
            ShopMap map = MapSamples.Build(MapSamples.Tier1());

            Assert.AreEqual(16, layout.Width);
            Assert.AreEqual(9, layout.Depth);
            Assert.AreEqual(map.CellCenter(new Cell(3, 4)), layout.CellCenter(new Cell(3, 4)));
            Assert.AreEqual(new Cell(3, 4), layout.WorldToCell(map.CellCenter(new Cell(3, 4))));
            Assert.AreEqual(map.Anchors.Door, layout.Anchors.Door);
        }

        // AC-4

        [Test]
        public void Events_EachChange_TellThePieceFirstAndTheTraySecond()
        {
            var rig = new LayoutRig();
            rig.Layout.AddToTray(LayoutRig.Bench, 1);
            rig.Layout.AddToTray(LayoutRig.Mat, 1);
            rig.Layout.PlaceFromTray(0, new Cell(5, 4), Facing.Deg90);
            rig.Layout.Move(1, new Cell(6, 5), Facing.Deg0);
            rig.Layout.Rotate(1);
            rig.Layout.Stow(1);

            CollectionAssert.AreEqual(
                new[]
                {
                    "tray 1",
                    "tray 2",
                    "placed 1 decor_bench (5, 4) Deg90 tray:True",
                    "tray 1",
                    "moved 1 (5, 4) Deg90 to (6, 5) Deg0",
                    "moved 1 (6, 5) Deg0 to (6, 5) Deg90",
                    "stowed 1 decor_bench",
                    "tray 2",
                },
                rig.Events);
        }

        [Test]
        public void IsValid_ThousandTimesWithSeventyPieces_IsFastAndAllocatesNothing()
        {
            var rig = new LayoutRig();
            FillWithStools(rig, 70);
            int valid = 0;
            void AskAThousandTimes()
            {
                for (int i = 0; i < 1000; i++)
                {
                    if (rig.Layout.IsValid(LayoutRig.Rug, new Cell(i % 12, i % 7), Facing.Deg0)) valid++;
                }
            }

            AskAThousandTimes();
            double best = double.MaxValue;
            for (int round = 0; round < 20; round++)
            {
                var stopwatch = Stopwatch.StartNew();
                AskAThousandTimes();
                best = Math.Min(best, stopwatch.Elapsed.TotalMilliseconds);
            }

            Assert.Greater(valid, 0);
            Assert.Less(best, 1.0);
            Assert.That(AskAThousandTimes, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Constructor_WrongMaps_Throws()
        {
            ShopMap map = MapSamples.Build(MapSamples.Tier1());
            ShopMapSource otherSource = MapSamples.Tier1();
            otherSource.Id = "map_tier2";
            ShopMap other = MapSamples.Build(otherSource);

            StringAssert.Contains("map_tier1", Assert.Throws<ArgumentException>(() => Create(other)).Message);
            StringAssert.Contains("map_tier1", Assert.Throws<ArgumentException>(() => Create(map, map)).Message);
            Assert.DoesNotThrow(() => Create(other, map));
        }

        [TestCase("maps")]
        [TestCase("catalog")]
        [TestCase("tuning")]
        [TestCase("json")]
        [TestCase("log")]
        public void Constructor_NullParameter_ThrowsWithItsName(string missing)
        {
            var rig = new LayoutRig();
            var maps = new[] { MapSamples.Build(MapSamples.Tier1()) };

            var exception = Assert.Throws<ArgumentNullException>(() => new ShopLayout(
                missing == "maps" ? null : maps,
                missing == "catalog" ? null : LayoutRig.Catalog(),
                missing == "tuning" ? null : rig.Tuning,
                missing == "json" ? null : rig.Json,
                missing == "log" ? null : rig.Log));

            Assert.AreEqual(missing, exception.ParamName);
        }

        /// <summary>Puts stools on the first cells that take one, row by row.</summary>
        internal static void FillWithStools(LayoutRig rig, int count)
        {
            for (int i = 0; count > 0; i++)
            {
                var cell = new Cell(i % rig.Layout.Width, i / rig.Layout.Width);
                if (!rig.Layout.IsValid(LayoutRig.Stool, cell, Facing.Deg0)) continue;
                rig.Put(LayoutRig.Stool, cell.X, cell.Z);
                count--;
            }
        }

        private static ShopLayout Create(params ShopMap[] maps)
        {
            var rig = new LayoutRig();
            return new ShopLayout(maps, LayoutRig.Catalog(), rig.Tuning, rig.Json, rig.Log);
        }

        private static string Describe(PlacedDecor piece) =>
            $"{piece.Id} {piece.DecorId} {piece.Origin} {piece.Facing} paid {piece.PricePaid} hearts {piece.HeartsLeft}";

        private static string DescribeTray(ShopLayout layout) =>
            string.Join(", ", layout.Tray.Select(item => $"{item.DecorId} {item.PricePaid}"));
    }
}
