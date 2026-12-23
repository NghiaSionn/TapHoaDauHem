using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Stock
{
    /// <summary>Shelves story 002: what the shelves tell, and when new units arrive.</summary>
    public class ShelfEventTests
    {
        // AC-1

        [Test]
        public void TryTake_FromFourToNone_ChangesTheLevelTwice()
        {
            var rig = new ShelfRig();
            rig.StockLanded(4);

            for (int i = 0; i < 4; i++) rig.Take();

            CollectionAssert.AreEqual(
                new[] { "level Low on:2 held:2 free:8 Low", "level Empty on:0 held:4 free:8 Empty" },
                rig.Events.Where(text => text.StartsWith("level")));
        }

        [Test]
        public void PutBack_LevelGoesUp_IsAnnounced()
        {
            var rig = new ShelfRig();
            rig.StockLanded(3);
            Ticket[] tickets = { rig.Take(), rig.Take(), rig.Take() };
            rig.Events.Clear();

            foreach (Ticket ticket in tickets) rig.Shelves.PutBack(ticket);

            CollectionAssert.AreEqual(
                new[] { "level Low on:1 held:2 free:9 Low", "level Stocked on:3 held:0 free:9 Stocked" }, rig.Events);
        }

        [Test]
        public void Level_OtherLowStock_UsesTheNumber()
        {
            var rig = new ShelfRig();
            rig.Tuning.Value = new ShelfTuning(12, 6, 4, 3);

            rig.Stock(3);
            Assert.AreEqual(StockLevel.Low, rig.Info().Level);
            rig.Stock(1);
            Assert.AreEqual(StockLevel.Stocked, rig.Info().Level);
        }

        [Test]
        public void Tick_LowStockChangedWhilePlaying_ChangesTheLevel()
        {
            var rig = new ShelfRig();
            rig.StockLanded(3);
            rig.Tuning.Value = new ShelfTuning(12, 6, 4, 3);

            rig.Wait(0);
            rig.Wait(0);

            CollectionAssert.AreEqual(new[] { "level Low on:3 held:0 free:9 Low" }, rig.Events);
        }

        // AC-2

        [Test]
        public void TryStock_EmptyShelf_CountsAtOnceAndLandsLater()
        {
            var rig = new ShelfRig();

            Assert.IsTrue(rig.Shelves.TryStock(ShelfRig.Noodle, ShelfRig.NoodleGood, 3, out int slot));

            Assert.AreEqual(0, slot);
            CollectionAssert.AreEqual(
                new[] { "stocked 0 on:1 held:0 free:11 Low", "level Low on:1 held:0 free:11 Low" }, rig.Events);
            rig.Events.Clear();
            rig.Wait(0.24);
            Assert.IsEmpty(rig.Events);
            rig.Wait(0.01);
            CollectionAssert.AreEqual(new[] { "landed shelf_noodle 0" }, rig.Events);
            rig.Wait(5);
            Assert.AreEqual(1, rig.Events.Count);
        }

        [Test]
        public void Tick_UnitsAddedOneAfterTheOther_LandInTheirOrder()
        {
            var rig = new ShelfRig();
            rig.Stock(1);
            rig.Wait(0.1);
            rig.Stock(1);

            rig.Wait(0.15);
            CollectionAssert.AreEqual(new[] { "landed shelf_noodle 0" }, rig.Events);
            rig.Wait(0.1);
            CollectionAssert.AreEqual(new[] { "landed shelf_noodle 0", "landed shelf_noodle 1" }, rig.Events);
        }

        [Test]
        public void Tick_TwoShelves_EachUnitLandsOnItsOwn()
        {
            var rig = new ShelfRig();
            rig.Shelves.TryStock("shelf_candy", "good_candy", 1, out _);
            for (int i = 0; i < 12; i++) rig.Shelves.TryStock(ShelfRig.Soda, ShelfRig.SodaGood, 6, out _);
            rig.Events.Clear();

            rig.Wait(0.25);

            Assert.AreEqual(14, rig.Events.Count);
            Assert.AreEqual("landed shelf_soda 0", rig.Events.First());
            CollectionAssert.AreEqual(
                new[] { "landed shelf_soda 11", "full shelf_soda", "landed shelf_candy 0" }, rig.Events.Skip(11));
        }

        [Test]
        public void Tick_FlyTimeOfTheTuning_IsUsed()
        {
            var rig = new ShelfRig();
            rig.Shared.Value = Layout.LayoutRig.Numbers(flyTime: 0.4f);
            rig.Stock(1);

            rig.Wait(0.39);
            Assert.IsEmpty(rig.Events);
            rig.Wait(0.01);
            Assert.AreEqual(1, rig.Events.Count);
        }

        // AC-3

        [Test]
        public void Filled_AtOnce_FullLanded_WhenTheUnitArrives()
        {
            var rig = new ShelfRig();
            rig.StockLanded(11);

            rig.Shelves.TryStock(ShelfRig.Noodle, ShelfRig.NoodleGood, 3, out _);
            Assert.AreEqual("filled on:12 held:0 free:0 Stocked", rig.Events.Last());
            rig.Events.Clear();
            rig.Wait(0.24);
            Assert.IsEmpty(rig.Events);
            rig.Wait(0.01);

            CollectionAssert.AreEqual(new[] { "landed shelf_noodle 11", "full shelf_noodle" }, rig.Events);
        }

        [Test]
        public void FullLanded_UnitTakenOnTheWay_NeverComes()
        {
            var rig = new ShelfRig();
            rig.StockLanded(11);
            rig.Stock(1);

            Ticket ticket = rig.Take();
            Assert.AreEqual("taken 11 flying:True on:11 held:1 free:0 Stocked", rig.Events.Single());
            rig.Events.Clear();

            // Back on a full shelf, but nobody filled it, so there is nothing to tell.
            rig.Shelves.PutBack(ticket);
            rig.Wait(1);

            Assert.IsEmpty(rig.Events);
        }

        // The unit in slot 11 stays, but the shelf is not full when it arrives.
        [Test]
        public void FullLanded_AnotherUnitSoldOnTheWay_NeverComes()
        {
            var rig = new ShelfRig();
            rig.StockLanded(12);
            Ticket held = rig.Take();
            rig.Shelves.MarkSold(rig.Take());
            rig.Stock(1);
            rig.Events.Clear();

            rig.Shelves.MarkSold(held);
            rig.Wait(1);

            CollectionAssert.AreEqual(new[] { "landed shelf_noodle 10" }, rig.Events);
        }

        // Sold and filled up again before the first of the two arrives: only the second one makes it full.
        [Test]
        public void FullLanded_FilledTwiceInTheAir_ComesOnce()
        {
            var rig = new ShelfRig();
            rig.StockLanded(12);
            Ticket held = rig.Take();
            rig.Shelves.MarkSold(rig.Take());
            rig.Stock(1);
            rig.Shelves.MarkSold(held);
            rig.Wait(0.1);
            rig.Stock(1);

            rig.Wait(0.15);
            CollectionAssert.AreEqual(new[] { "landed shelf_noodle 10" }, rig.Events);
            rig.Wait(0.1);
            CollectionAssert.AreEqual(new[] { "landed shelf_noodle 10", "landed shelf_noodle 11", "full shelf_noodle" }, rig.Events);
        }

        [Test]
        public void TryTake_LandedUnitWhileAnotherFlies_DropsTheLastSlotOnly()
        {
            var rig = new ShelfRig();
            rig.StockLanded(2);
            rig.Stock(2);

            rig.Take();
            rig.Events.Clear();
            rig.Wait(0.25);

            CollectionAssert.AreEqual(new[] { "landed shelf_noodle 2" }, rig.Events);
        }

        // No listener should do this (IShelves), but it must not break the frame.
        [Test]
        public void Tick_ListenerTakesTheUnitThatLanded_GoesOn()
        {
            var rig = new ShelfRig();
            rig.Shelves.ItemLanded += _ => rig.Take();
            rig.Stock(3);

            rig.Wait(0.25);

            Assert.AreEqual(2, rig.Events.Count(text => text.StartsWith("landed")));
            Assert.AreEqual("on:1 held:2 free:9 Low", rig.State());
        }

        // AC-4

        [TestCase(0, -0.5f, 0.21f)]
        [TestCase(5, 0.5f, 0.21f)]
        [TestCase(6, -0.5f, 0.68f)]
        [TestCase(11, 0.5f, 0.68f)]
        public void Position_CornersOfTheShelf_AreThoseOfTheGdd(int slot, float x, float y)
        {
            System.Numerics.Vector2 place = ShelfSlots.Position(slot, 6, 1.2f, new[] { 0.21f, 0.68f });

            Assert.AreEqual(x, place.X, 0.0001f);
            Assert.AreEqual(y, place.Y, 0.0001f);
        }

        [TestCase(0.9998, false)]
        [TestCase(0.99995, true)]
        [TestCase(1.0, true)]
        [TestCase(2.0, true)]
        public void IsReached_AroundTheMoment_AllowsATinyRoundingError(double now, bool expected) =>
            Assert.AreEqual(expected, Deadline.IsReached(now, 1));
    }
}
