using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>
    /// A bare shelf starts to sell the carried goods: AC-UNL-08 to 13 of design/gdd/unlocks.md. Every shelf of the rig is
    /// bare at the start, and candy has no neighbour.
    /// </summary>
    public class ShelfSwapTests
    {
        // AC-UNL-08
        [Test]
        public void Tick_StandingStillAtABareShelf_ChangesItAndFillsItAtOnce()
        {
            BoxRig rig = HoldingCoffee();
            string changed = null;
            rig.Shelves.GoodChanged += e => changed = $"{e.ShelfId} {e.OldGoodId} {e.NewGoodId}";
            rig.GoToShelf(BoxRig.Candy);
            rig.Run(0.75f);
            Assert.AreEqual(BoxRig.Candy, rig.Shelf(BoxRig.Candy).GoodId);
            Assert.AreEqual("shelf_candy", rig.Swap.TurningShelfId);
            Assert.AreEqual(0.94f, rig.Swap.Progress, 0.01f);
            Assert.IsFalse(rig.Swap.HasSwapped);

            rig.Run(0.05f);

            Assert.AreEqual("shelf_candy good_candy good_coffee", changed);
            Assert.AreEqual(BoxRig.Coffee, rig.Shelf(BoxRig.Candy).GoodId);
            rig.Run(0.1f);
            Assert.IsNotEmpty(rig.Take("flew"));
            Assert.IsNull(rig.Shelves.FindShelfOf(BoxRig.Candy));
            Assert.IsNull(rig.Swap.HomelessGoodId);
            Assert.IsNull(rig.Swap.TurningShelfId);
            Assert.AreEqual(0f, rig.Swap.Progress);
            Assert.IsTrue(rig.Swap.HasSwapped);
        }

        // AC-UNL-09
        [Test]
        public void Tick_LeavingTooEarly_StartsAgainFromZero()
        {
            BoxRig rig = HoldingCoffee();
            for (int visit = 0; visit < 2; visit++)
            {
                rig.GoToShelf(BoxRig.Candy);
                rig.Run(0.7f);
                rig.GoTo(BoxRig.Away);
                Assert.IsNull(rig.Swap.TurningShelfId);
            }

            Assert.AreEqual(BoxRig.Candy, rig.Shelf(BoxRig.Candy).GoodId);
        }

        // AC-UNL-10
        [Test]
        public void Tick_WalkingPastEveryShelf_ChangesNone()
        {
            BoxRig rig = HoldingCoffee();
            rig.Shopkeeper.IsMoving = true;
            foreach (string good in new[] { BoxRig.Noodle, BoxRig.Soda, BoxRig.Snack, BoxRig.Candy })
            {
                rig.GoToShelf(good);
                rig.Run(2f);
            }

            Assert.IsNull(rig.Shelves.FindShelfOf(BoxRig.Coffee));
        }

        // AC-UNL-11
        [Test]
        public void Tick_ACustomerHoldsAUnit_WaitsUntilItIsPaid()
        {
            BoxRig rig = HoldingCoffee();
            rig.SetShelf(BoxRig.Candy, 1);
            Assert.IsTrue(rig.Shelves.TryTake("shelf_candy", out Ticket ticket));
            rig.GoToShelf(BoxRig.Candy);
            rig.Run(5f);
            Assert.AreEqual(BoxRig.Candy, rig.Shelf(BoxRig.Candy).GoodId);

            Assert.IsTrue(rig.Shelves.MarkSold(ticket));
            rig.Tick(0f);
            rig.Run(0.75f);
            Assert.AreEqual(BoxRig.Candy, rig.Shelf(BoxRig.Candy).GoodId);
            rig.Run(0.05f);

            Assert.AreEqual(BoxRig.Coffee, rig.Shelf(BoxRig.Candy).GoodId);
        }

        // AC-UNL-12
        [Test]
        public void Tick_GoodsThatHaveAShelf_ChangeNoOther()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));
            rig.GoToShelf(BoxRig.Candy);
            rig.Run(5f);

            Assert.AreEqual(BoxRig.Candy, rig.Shelf(BoxRig.Candy).GoodId);
            Assert.IsNull(rig.Swap.HomelessGoodId);
        }

        // Edge case: noodles and soda stand so near that the shopkeeper is at both.
        [Test]
        public void Tick_AnotherBoxCanBeStockedHere_WaitsForTheHands()
        {
            BoxRig rig = HoldingCoffee(BoxRig.Box(BoxRig.Noodle, 6));
            rig.SetShelf(BoxRig.Noodle, 1);
            rig.GoTo((BoxRig.ShelfSpot(BoxRig.Noodle) + BoxRig.ShelfSpot(BoxRig.Soda)) / 2f);
            rig.Run(0.5f);
            Assert.IsNull(rig.Swap.TurningShelfId);
            Assert.IsNotEmpty(rig.Take("flew"));

            rig.Run(3f);

            Assert.AreEqual(BoxRig.Coffee, rig.Shelf(BoxRig.Soda).GoodId);
            Assert.AreEqual(BoxRig.Noodle, rig.Shelf(BoxRig.Noodle).GoodId);
        }

        // Two kinds without a shelf: the opened box first, else the highest.
        [TestCase(false, BoxRig.Unsold)]
        [TestCase(true, BoxRig.Coffee)]
        public void HomelessGoodId_TwoBoxes_FollowsTheOrderOfTheHands(bool isLowerOpened, string expected)
        {
            var rig = new BoxRig();
            rig.Unlocks.OpenOwned(BoxRig.CoffeePack);
            rig.Hold(BoxRig.Box(BoxRig.Coffee, 3, opened: isLowerOpened), BoxRig.Box(BoxRig.Unsold, 6));
            rig.Tick();

            Assert.AreEqual(expected, rig.Swap.HomelessGoodId);
        }

        // Edge case: decorating and the background lock the spots.
        [Test]
        public void Tick_SpotsAreLocked_StartsAgainFromZero()
        {
            BoxRig rig = HoldingCoffee();
            rig.GoToShelf(BoxRig.Candy);
            rig.Run(0.7f);
            rig.Clock.AddPause(PauseReason.Decor);
            rig.Run(0.3f);
            Assert.IsNull(rig.Swap.TurningShelfId);
            rig.Clock.RemovePause(PauseReason.Decor);
            rig.Run(0.7f);

            Assert.AreEqual(BoxRig.Candy, rig.Shelf(BoxRig.Candy).GoodId);
        }

        // AC-UNL-13, AC-CAR-35
        [Test]
        public void EnterDelivery_ClosedBoxWithoutAShelf_IsPutDownOnlyWhenNoShelfIsBare()
        {
            BoxRig rig = HoldingCoffee();
            string[] all = { BoxRig.Noodle, BoxRig.Soda, BoxRig.Snack, BoxRig.Candy, BoxRig.Old };
            foreach (string good in all) rig.SetShelf(good, 1);
            rig.SetShelf(BoxRig.Candy, 0);
            rig.GoTo(BoxRig.Door);
            rig.Run(1f);
            Assert.AreEqual("coffee 6@4", rig.HandsText);
            rig.GoTo(BoxRig.Away);
            rig.SetShelf(BoxRig.Candy, 1);

            rig.GoTo(BoxRig.Door);
            rig.Run(1f);

            Assert.AreEqual("", rig.HandsText);
            StringAssert.Contains("coffee 6@4", rig.DoorText);
        }

        // AC-UNL-25, AC-CAR-36
        [Test]
        public void EnterDelivery_TwoClosedBoxesWithoutAShelfAndABareShelf_PutsDownTheTopOne()
        {
            BoxRig rig = HoldingCoffee(BoxRig.Box(BoxRig.Coffee, 5, cost: 4));
            rig.Place((0, BoxRig.Box(BoxRig.Soda, 6)), (4, BoxRig.Box(BoxRig.Noodle, 6)));

            rig.GoTo(BoxRig.Door);
            rig.Run(1f);

            Assert.AreEqual("coffee 5@4, noodle 6@3", rig.HandsText, "The other hand takes the noodles");
            Assert.AreEqual("0:soda 6@3, 1:coffee 6@4", rig.DoorText, "All units, still closed, and not taken back");
        }

        [Test]
        public void EnterDelivery_TwoClosedBoxesWithoutAShelfAndAFullDoor_KeepsBothAndRefusesOnce()
        {
            BoxRig rig = HoldingCoffee(BoxRig.Box(BoxRig.Coffee, 5, cost: 4));
            rig.Place(Enumerable.Range(0, 6).Select(slot => (slot, BoxRig.Box(BoxRig.Noodle, 6))).ToArray());
            int refusals = 0;
            rig.Carry.ReturnRejected += _ => refusals++;

            rig.GoTo(BoxRig.Door);
            rig.Run(1f);

            Assert.AreEqual("coffee 5@4, coffee 6@4", rig.HandsText);
            Assert.AreEqual(1, refusals);
        }

        // One of the two has a shelf, so the hands are not stuck.
        [Test]
        public void EnterDelivery_OnlyOneBoxWithoutAShelf_KeepsBoth()
        {
            BoxRig rig = HoldingCoffee(BoxRig.Box(BoxRig.Noodle, 6));

            rig.GoTo(BoxRig.Door);
            rig.Run(1f);

            Assert.AreEqual("noodle 6@3, coffee 6@4", rig.HandsText);
        }

        // AC-UNL-26
        [Test]
        public void FindHint_CustomerHoldsTheLastUnit_AsksForTheCheckout()
        {
            BoxRig rig = HoldingCoffee();
            string[] all = { BoxRig.Noodle, BoxRig.Soda, BoxRig.Snack, BoxRig.Candy, BoxRig.Old };
            foreach (string good in all) rig.SetShelf(good, 1);
            rig.Run(BoxRig.Frame);
            Assert.AreEqual(HandHint.NeedsBareShelf, Hint(rig));

            Assert.IsTrue(rig.Shelves.TryTake("shelf_candy", out Ticket ticket));
            Assert.AreEqual(HandHint.NeedsCheckout, Hint(rig));

            Assert.IsTrue(rig.Shelves.MarkSold(ticket));
            Assert.AreEqual(HandHint.None, Hint(rig));
            Assert.IsTrue(rig.Swap.IsOffered(rig.Shelf(BoxRig.Candy)));
        }

        // Candy in the other hand fills that shelf after the checkout, so coffee gets nothing from it.
        [Test]
        public void FindHint_ShelfOfTheOtherBoxWaits_AsksForAShelf()
        {
            BoxRig rig = HoldingCoffee(BoxRig.Box(BoxRig.Candy, 6));
            string[] all = { BoxRig.Noodle, BoxRig.Soda, BoxRig.Snack, BoxRig.Candy, BoxRig.Old };
            foreach (string good in all) rig.SetShelf(good, 1);
            Assert.IsTrue(rig.Shelves.TryTake("shelf_candy", out Ticket _));
            rig.Run(BoxRig.Frame);

            Assert.AreEqual(HandHint.NeedsBareShelf, Hint(rig));
        }

        [Test]
        public void FindHint_GoodsWithAShelf_IsNone()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));
            rig.Run(BoxRig.Frame);

            Assert.AreEqual(HandHint.None, Hint(rig));
        }

        // Noodles in the hands fill the bare noodle shelf, so it must not promise coffee.
        [Test]
        public void IsOffered_BareShelfOfHeldGoods_IsNot()
        {
            BoxRig rig = HoldingCoffee(BoxRig.Box(BoxRig.Noodle, 6));
            rig.Run(BoxRig.Frame);

            Assert.IsFalse(rig.Swap.IsOffered(rig.Shelf(BoxRig.Noodle)));
            Assert.IsTrue(rig.Swap.IsOffered(rig.Shelf(BoxRig.Candy)));
            rig.SetShelf(BoxRig.Candy, 1);
            Assert.IsFalse(rig.Swap.IsOffered(rig.Shelf(BoxRig.Candy)));
        }

        [Test]
        public void TrySetGood_WhatBreaksARule_IsRefused()
        {
            var rig = new BoxRig();
            rig.Shelves.GoodChanged += _ => Assert.Fail("Nothing may change");
            Assert.IsFalse(rig.Shelves.TrySetGood("shelf_candy", BoxRig.Noodle), "Has a shelf");
            Assert.IsFalse(rig.Shelves.TrySetGood("shelf_candy", BoxRig.Candy), "Sells it already");
            Assert.IsFalse(rig.Shelves.TrySetGood("shelf_candy", "good_nothing"));
            Assert.IsFalse(rig.Shelves.TrySetGood("shelf_candy", null));
            rig.SetShelf(BoxRig.Candy, 1);
            Assert.IsFalse(rig.Shelves.TrySetGood("shelf_candy", BoxRig.Unsold), "Not bare");
        }

        [Test]
        public void Tick_ManyFrames_AllocateNothing()
        {
            BoxRig rig = HoldingCoffee();
            rig.GoToShelf(BoxRig.Candy);
            rig.Swap.Tick();

            Assert.That(() => { rig.Swap.Tick(); }, Is.Not.AllocatingGCMemory());
        }

        private static HandHint Hint(BoxRig rig) => rig.Swap.FindHint(rig.Shelves, rig.Carry);

        private static BoxRig HoldingCoffee(params BoxData[] others)
        {
            var rig = new BoxRig();
            rig.Unlocks.OpenOwned(BoxRig.CoffeePack);
            rig.Hold(others.Append(BoxRig.Box(BoxRig.Coffee, 6, cost: 4)).ToArray());
            rig.Take();
            return rig;
        }
    }
}
