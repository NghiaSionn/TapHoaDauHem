using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Vector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.EditMode.Stock
{
    /// <summary>Shelves story 001: goods go onto a shelf, into a hand and out of the shop.</summary>
    public class ShelvesTests
    {
        // AC-1: adding

        [Test]
        public void TryStock_ElevenUnits_FillsTheLastPlaceAndRefusesTheNext()
        {
            var rig = new ShelfRig();
            rig.Stock(11);

            Assert.IsTrue(rig.Shelves.TryStock(ShelfRig.Noodle, ShelfRig.NoodleGood, 3, out int slot));
            Assert.AreEqual(11, slot);
            CollectionAssert.Contains(rig.Events, "filled on:12 held:0 free:0 Stocked");
            rig.Events.Clear();

            Assert.IsFalse(rig.Shelves.TryStock(ShelfRig.Noodle, ShelfRig.NoodleGood, 3, out slot));
            Assert.AreEqual(-1, slot);
            Assert.IsEmpty(rig.Events);
            Assert.AreEqual("12x3", rig.Lots());
            Assert.IsEmpty(rig.Log.Warnings);
        }

        [TestCase(ShelfRig.SodaGood)]
        [TestCase("good_unknown")]
        [TestCase(null)]
        public void TryStock_OtherGoods_IsRefused(string goodId)
        {
            var rig = new ShelfRig();
            rig.Stock(2);

            Assert.IsFalse(rig.Shelves.TryStock(ShelfRig.Noodle, goodId, 3, out _));

            Assert.AreEqual("on:2 held:0 free:10 Low", rig.State());
            Assert.IsEmpty(rig.Events);
        }

        [TestCase(null, 3)]
        [TestCase("shelf_tea", 3)]
        [TestCase(ShelfRig.Noodle, -1)]
        public void TryStock_WrongCall_IsRefusedAndLogged(string shelfId, int cost)
        {
            var rig = new ShelfRig();

            Assert.IsFalse(rig.Shelves.TryStock(shelfId, ShelfRig.NoodleGood, cost, out _));

            Assert.AreEqual(1, rig.Log.Warnings.Count);
            Assert.AreEqual("on:0 held:0 free:12 Empty", rig.State());
        }

        [Test]
        public void TryStock_SameCostAsTheNewest_StaysOneLot()
        {
            var rig = new ShelfRig();
            rig.Stock(5);
            rig.Stock(1);
            Assert.AreEqual("6x3", rig.Lots());

            rig.Stock(1, cost: 4);
            rig.Stock(1);
            Assert.AreEqual("6x3, 1x4, 1x3", rig.Lots());
        }

        // AC-2: taking, the oldest first

        [Test]
        public void TryTake_TwoLots_TakesTheOldestFirst()
        {
            var rig = new ShelfRig();
            rig.Stock(2);
            rig.Stock(2, cost: 4);

            int[] costs = { rig.Take().UnitCost, rig.Take().UnitCost, rig.Take().UnitCost };

            CollectionAssert.AreEqual(new[] { 3, 3, 4 }, costs);
        }

        [Test]
        public void TryTake_Ticket_SaysWhatItIs()
        {
            var rig = new ShelfRig();
            rig.Stock(2);

            Ticket first = rig.Take();
            Ticket second = rig.Take();

            Assert.AreEqual(ShelfRig.Noodle, first.ShelfId);
            Assert.AreEqual(ShelfRig.NoodleGood, first.GoodId);
            Assert.AreEqual(3, first.UnitCost);
            Assert.Greater(first.Id, 0);
            Assert.Greater(second.Id, first.Id);
        }

        [Test]
        public void TryTake_EmptyShelf_IsRefusedWithoutATicket()
        {
            var rig = new ShelfRig();

            Assert.IsFalse(rig.Shelves.TryTake(ShelfRig.Noodle, out Ticket ticket));

            Assert.AreEqual(0, ticket.Id);
            Assert.IsEmpty(rig.Events);
            Assert.IsEmpty(rig.Log.Warnings);
        }

        [Test]
        public void TryTake_AnyLot_EmptiesTheLastSlot()
        {
            var rig = new ShelfRig();
            rig.StockLanded(6);

            rig.Take();
            rig.Take();

            CollectionAssert.AreEqual(
                new[]
                {
                    "taken 5 flying:False on:5 held:1 free:6 Stocked", "taken 4 flying:False on:4 held:2 free:6 Stocked",
                },
                rig.Events);
        }

        // AC-3: a held unit keeps its place until it is sold

        [Test]
        public void FreeSpace_WithHeldUnits_LeavesTheirPlaces()
        {
            var rig = new ShelfRig();
            rig.Stock(9);
            rig.Take();
            rig.Take();

            Assert.AreEqual("on:7 held:2 free:3 Stocked", rig.State());
        }

        [Test]
        public void TryStock_PlaceOfAHeldUnit_IsKeptUntilItIsBackOrSold()
        {
            var rig = new ShelfRig();
            rig.Stock(12);
            Ticket ticket = rig.Take();
            Assert.IsFalse(rig.Shelves.TryStock(ShelfRig.Noodle, ShelfRig.NoodleGood, 3, out _));

            Assert.IsTrue(rig.Shelves.PutBack(ticket));
            Assert.AreEqual("on:12 held:0 free:0 Stocked", rig.State());

            Assert.IsTrue(rig.Shelves.MarkSold(rig.Take()));
            Assert.IsTrue(rig.Shelves.TryStock(ShelfRig.Noodle, ShelfRig.NoodleGood, 3, out int slot));
            Assert.AreEqual(11, slot);
        }

        // AC-4: a ticket works once

        [Test]
        public void MarkSold_SameTicketTwice_WorksOnce()
        {
            var rig = new ShelfRig();
            rig.Stock(4);
            Ticket ticket = rig.Take();

            Assert.IsTrue(rig.Shelves.MarkSold(ticket));
            Assert.AreEqual("on:3 held:0 free:9 Stocked", rig.State());

            Assert.IsFalse(rig.Shelves.MarkSold(ticket));
            Assert.IsFalse(rig.Shelves.PutBack(ticket));
            Assert.AreEqual("on:3 held:0 free:9 Stocked", rig.State());
            Assert.AreEqual(2, rig.Log.Warnings.Count);
        }

        [Test]
        public void MarkSold_OneOfTwoTickets_LeavesTheOther()
        {
            var rig = new ShelfRig();
            rig.Stock(1);
            rig.Stock(1, cost: 4);
            Ticket first = rig.Take();
            Ticket second = rig.Take();

            Assert.IsTrue(rig.Shelves.MarkSold(second));
            Assert.IsTrue(rig.Shelves.PutBack(first));

            Assert.AreEqual("1x3", rig.Lots());
        }

        [Test]
        public void Ticket_ThatWasNeverGiven_IsRefused()
        {
            var rig = new ShelfRig();

            Assert.IsFalse(rig.Shelves.MarkSold(default));
            Assert.IsFalse(rig.Shelves.PutBack(default));
        }

        [Test]
        public void PutBack_Unit_JoinsTheOldestLotWithItsCost()
        {
            var rig = new ShelfRig();
            rig.Stock(2);
            rig.Stock(2, cost: 4);
            rig.Stock(1);
            Ticket ticket = rig.Take();
            Assert.AreEqual("on:4 held:1 free:7 Stocked", rig.State());

            Assert.IsTrue(rig.Shelves.PutBack(ticket));

            Assert.AreEqual("2x3, 2x4, 1x3", rig.Lots());
            Assert.AreEqual("on:5 held:0 free:7 Stocked", rig.State());
        }

        [Test]
        public void PutBack_LotIsGone_IsTheNextToBeSold()
        {
            var rig = new ShelfRig();
            rig.Stock(1);
            rig.Stock(2, cost: 4);
            Ticket ticket = rig.Take();

            rig.Shelves.PutBack(ticket);

            Assert.AreEqual("1x3, 2x4", rig.Lots());
            Assert.AreEqual(3, rig.Take().UnitCost);
        }

        [Test]
        public void Commands_BeforeTheGameIsLoaded_AreRefused()
        {
            var rig = new ShelfRig();
            rig.Stock(4);
            Ticket ticket = rig.Take();
            rig.Events.Clear();
            rig.Saves.IsLoaded = false;

            Assert.IsFalse(rig.Shelves.TryStock(ShelfRig.Noodle, ShelfRig.NoodleGood, 3, out _));
            Assert.IsFalse(rig.Shelves.TryTake(ShelfRig.Noodle, out _));
            Assert.IsFalse(rig.Shelves.MarkSold(ticket));
            Assert.IsFalse(rig.Shelves.PutBack(ticket));

            Assert.AreEqual("on:3 held:1 free:8 Stocked", rig.State());
            Assert.IsEmpty(rig.Events);
            Assert.AreEqual(4, rig.Log.Warnings.Count);
        }

        // The money rules must not think that goods in a hand are gone.
        [Test]
        public void AddStockTo_ShelfAndHand_CountsBoth()
        {
            var rig = new ShelfRig();
            rig.Stock(3);
            rig.Take();
            var total = new StockCount();

            rig.Shelves.AddStockTo(total);

            // 3 noodles at 5.
            var problems = new List<DataProblem>();
            ItemCatalog catalog = CatalogRules.Build(
                new[] { CatalogSamples.Good(ShelfRig.NoodleGood) }, new DecorSource[0], problems);
            Assert.AreEqual(15, total.ValueAt(catalog));
        }

        [Test]
        public void Constructor_TwoShelvesWithOneId_Throws()
        {
            var rig = new ShelfRig();
            var def = new ShelfDef(ShelfRig.Noodle, ShelfRig.NoodleGood, Vector2.Zero, Vector2.Zero);

            Assert.Throws<ArgumentException>(() => new Shelves(
                new[] { def, def }, CatalogRules.Build(new GoodSource[0], new DecorSource[0], new List<DataProblem>()),
                rig.Clock, rig.Saves, rig.Tuning, rig.Shared, rig.Json, rig.Log));
        }

        [TestCase("", "good_noodle")]
        [TestCase("shelf_noodle", null)]
        public void ShelfDef_WithoutAnId_Throws(string id, string goodId) =>
            Assert.Throws<ArgumentException>(() => new ShelfDef(id, goodId, Vector2.Zero, Vector2.Zero));

        [Test]
        public void All_EveryShelf_KeepsItsOrderAndPlaces()
        {
            var rig = new ShelfRig();

            CollectionAssert.AreEqual(
                ShelfRig.Names.Select(name => "shelf_" + name), rig.Shelves.All.Select(shelf => shelf.Id));
            Assert.AreEqual(new Vector2(1f, 1f), rig.Shelves.All[1].StockSpot);
            Assert.AreEqual(new Vector2(1f, 2f), rig.Shelves.All[1].PickSpot);
        }

        [Test]
        public void Commands_AfterTheFirstTime_AllocateNothing()
        {
            var rig = new ShelfRig();
            rig.StockLanded(6);
            Shelves shelves = NewWithoutListeners(rig);
            void Round()
            {
                shelves.TryStock(ShelfRig.Noodle, ShelfRig.NoodleGood, 3, out _);
                shelves.TryTake(ShelfRig.Noodle, out Ticket ticket);
                shelves.PutBack(ticket);
                shelves.TryTake(ShelfRig.Noodle, out ticket);
                shelves.MarkSold(ticket);
                shelves.Tick();
            }

            Round();
            Assert.That(Round, Is.Not.AllocatingGCMemory());
        }

        private static Shelves NewWithoutListeners(ShelfRig rig) => new Shelves(
            new[] { new ShelfDef(ShelfRig.Noodle, ShelfRig.NoodleGood, Vector2.Zero, Vector2.Zero) },
            CatalogRules.Build(
                new[] { CatalogSamples.Good(ShelfRig.NoodleGood) }, new DecorSource[0],
                new List<DataProblem>()),
            rig.Clock, rig.Saves, rig.Tuning, rig.Shared, rig.Json, rig.Log);
    }
}
