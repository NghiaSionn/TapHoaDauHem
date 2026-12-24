using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Feature;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>The seven steps, what the arrow points at, and the hint for a player who stands still.</summary>
    public class GuideProgressTests
    {
        private static readonly Vector2 Counter = BoxRig.CounterSpot;

        // AC-GDE-01 to 05 in one go: a player who does everything in order.
        [Test]
        public void Tick_NewGame_LeadsThroughTheFirstSteps()
        {
            var rig = new GuideRig(isNewGame: true);
            rig.Run();
            Assert.AreEqual("DoorBox 0", rig.Shown);

            rig.Box.GoTo(BoxRig.BoxSpots[0]);
            rig.Run(1f);
            Assert.IsTrue(rig.Guide.IsDone(1));
            Assert.AreEqual("Shelf shelf_noodle", rig.Shown);

            rig.Box.GoToShelf(BoxRig.Noodle);
            Assert.IsTrue(rig.Guide.IsDone(2), "At the first unit");
            Assert.IsNotEmpty(rig.Box.Carry.Boxes);
            rig.Run(4f);
            Assert.AreEqual("Computer", rig.Shown);

            rig.WaitingCount = 1;
            rig.Run();
            Assert.AreEqual("Counter", rig.Shown);
            rig.Pay();
            rig.WaitingCount = 0;
            rig.Run();
            Assert.AreEqual("Computer", rig.Shown);
            Assert.AreEqual(OrderResult.Ok, rig.Box.Ordering.TryOrder(BoxRig.Candy));
            rig.Run();
            Assert.AreEqual("", rig.Shown);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, rig.Done);
        }

        // AC-GDE-05: out of order.
        [Test]
        public void OrderPlaced_BeforeTheFirstSale_EndsStepFourForGood()
        {
            var rig = new GuideRig();
            rig.Finish(1, 2);
            rig.Box.Ordering.TryOrder(BoxRig.Candy);
            for (int i = 0; i < 100; i++)
            {
                rig.Run();
                Assert.AreEqual("", rig.Shown);
            }

            rig.WaitingCount = 1;
            rig.Run();
            Assert.AreEqual("Counter", rig.Shown);
        }

        [Test]
        public void Tick_DecorCanBeBought_PointsAtTheComputerAfterTheShopSteps()
        {
            var rig = new GuideRig();
            rig.Finish(1, 2, 3, 4);
            rig.Run();
            Assert.AreEqual("", rig.Shown);
            rig.Allow(GuideRig.Stool);
            rig.Run();
            Assert.AreEqual("Computer", rig.Shown);

            // Step 5 waits for step 3.
            rig.Finish(1, 2, 4);
            rig.Run();
            Assert.AreEqual("", rig.Shown);
        }

        [Test]
        public void Tick_PanelOpen_PointsAtTheTabAndThenAtTheCheapestDecor()
        {
            var rig = new GuideRig { IsOpen = true, Tab = PanelTab.Goods };
            rig.Finish(1, 2, 3, 4);
            rig.Allow(GuideRig.Lantern, GuideRig.Stool);
            rig.Run();
            Assert.AreEqual("PanelTab Decor", rig.Shown);
            rig.Tab = PanelTab.Decor;
            rig.Run();
            Assert.AreEqual("DecorCell decor_stool", rig.Shown);
            rig.Allow(GuideRig.Lantern);
            rig.Run();
            Assert.AreEqual("DecorCell decor_lantern", rig.Shown);
        }

        // AC-GDE-08, 09, 23 and 25.
        [Test]
        public void Tick_PieceInTheTray_LeadsToTheButtonAndTheTray()
        {
            var rig = new GuideRig { TrayCount = 1 };
            rig.Finish(1, 2, 3, 4, 5);
            rig.Run();
            Assert.AreEqual("DecorateButton", rig.Shown);

            rig.Session.Enter();
            rig.Run();
            Assert.IsTrue(rig.Guide.IsDone(6));
            Assert.AreEqual("FirstTrayCell", rig.Shown);
            rig.Session.Exit();
            rig.Run();
            Assert.AreEqual("DecorateButton", rig.Shown);

            rig.TrayCount = 0;
            rig.Run();
            Assert.AreEqual("", rig.Shown, "Nothing to put down");
            rig.TrayCount = 1;
            rig.Session.Enter();
            rig.Drop(fromTray: false);
            Assert.IsFalse(rig.Guide.IsDone(7), "A piece that was moved");
            rig.Drop(fromTray: true);
            rig.Run();
            Assert.AreEqual("", rig.Shown);
            Assert.IsTrue(Enumerable.Range(1, 7).All(rig.Guide.IsDone));
            CollectionAssert.AreEqual(new[] { 6, 7 }, rig.Done);
        }

        // Rule 1 and rule 8: a box for a full shelf has no place to go.
        [Test]
        public void Tick_ShelfOfTheBoxIsFull_IsNoTarget()
        {
            var rig = new GuideRig();
            rig.Finish(1, 3, 4, 5, 6, 7);
            rig.Box.SetShelf(BoxRig.Noodle, 12);
            rig.Box.Hold(BoxRig.Box(BoxRig.Noodle, 6));
            rig.Run(25f);
            Assert.AreEqual("", rig.Shown);
            rig.FinishAll();
            rig.Run(25f);
            Assert.AreEqual("", rig.Shown);
        }

        // Rule 8: the shelf takes a lower box when the box on top has no place.
        [Test]
        public void Tick_OnlyTheLowerBoxHasAPlace_HintsAtItsShelf()
        {
            var rig = new GuideRig();
            rig.FinishAll();
            rig.Box.SetShelf(BoxRig.Noodle, 12);
            rig.Box.Hold(BoxRig.Box(BoxRig.Candy, 12), BoxRig.Box(BoxRig.Noodle, 6));
            rig.Run(20.1f);
            Assert.AreEqual("Shelf shelf_candy", rig.Shown);
        }

        // AC-GDE-20: customers, then the hands, then the door.
        [Test]
        public void Tick_SeveralThingsToDo_HintsAtTheMostUrgent()
        {
            var rig = new GuideRig { WaitingCount = 1 };
            rig.FinishAll();
            rig.Box.Hold(BoxRig.Box(BoxRig.Soda, 4));
            rig.Box.Place((3, BoxRig.Box(BoxRig.Candy, 12)));
            rig.Run(20.1f);
            Assert.AreEqual("Counter", rig.Shown);
            rig.WaitingCount = 0;
            rig.Run();
            Assert.AreEqual("Shelf shelf_soda", rig.Shown);
            rig.Box.Hold();
            rig.Run();
            Assert.AreEqual("DoorBox 3", rig.Shown);
        }

        // GDD, Formulas: a stop of the clock keeps the time that has passed.
        [Test]
        public void Tick_ClockStopsWhileStandingStill_GoesOnCountingAfterwards()
        {
            var rig = new GuideRig { WaitingCount = 1 };
            rig.FinishAll();
            rig.Run(15f);
            rig.Box.Clock.AddPause(PauseReason.Decor);
            rig.Run(30f);
            rig.Box.Clock.RemovePause(PauseReason.Decor);
            rig.Run(4.8f);
            Assert.AreEqual("", rig.Shown);
            rig.Run(0.4f);
            Assert.AreEqual("Counter", rig.Shown);
        }

        [Test]
        public void Capture_ThenRestore_KeepsTheFlags()
        {
            var rig = new GuideRig(isNewGame: true);
            rig.Finish(1, 2, 6);
            var next = new GuideRig(isNewGame: true);
            Assert.IsTrue(next.Guide.TryRestore(rig.Guide.Capture(), new LoadReport()));

            CollectionAssert.AreEqual(new[] { 1, 2, 6 }, Enumerable.Range(1, 7).Where(next.Guide.IsDone));
            Assert.IsEmpty(next.Done, "Loading ends no step");
            next.Run();
            Assert.AreEqual("Computer", next.Shown, "The box at the door has its step done");
        }

        // AC-GDE-18, and what a later version of the game may write.
        [TestCase("{\"v\":1}", false, 0)]
        [TestCase("{\"v\":2,\"done\":[true]}", false, 0)]
        [TestCase("{\"v\":1,\"done\":[true]}", true, 1)]
        [TestCase("{\"v\":1,\"done\":[true,true,true,true,true,true,true,true,true]}", true, 7)]
        public void TryRestore_OtherLengths_TakesWhatItKnows(string json, bool isRead, int done)
        {
            var rig = new GuideRig();
            Assert.AreEqual(isRead, rig.Guide.TryRestore(json, new LoadReport()));
            Assert.AreEqual(done, Enumerable.Range(1, 7).Count(rig.Guide.IsDone));
            rig.Guide.SetDamaged();
            Assert.AreEqual(0, Enumerable.Range(1, 7).Count(rig.Guide.IsDone));
            rig.Finish(1);
            rig.Guide.SetNewGame();
            Assert.IsFalse(rig.Guide.IsDone(1));
        }

        [Test]
        public void Section_Always_LoadsLastAndFromABackup()
        {
            GuideProgress guide = new GuideRig().Guide;
            Assert.AreEqual("guide", guide.Key);
            Assert.AreEqual(70, guide.LoadOrder);
            Assert.IsTrue(guide.CanRestoreFromBackup);
        }

        // AC-GDE-11.
        [Test]
        public void Tick_StandsStillWithACustomerWaiting_HintsAfterTwentySeconds()
        {
            var rig = new GuideRig { WaitingCount = 1 };
            rig.FinishAll();
            rig.Run(19.9f);
            Assert.AreEqual("", rig.Shown);
            rig.Run(0.2f);
            Assert.AreEqual("Counter", rig.Shown);
            rig.Box.Shopkeeper.IsMoving = true;
            rig.Run();
            Assert.AreEqual("", rig.Shown);
            rig.Box.Shopkeeper.IsMoving = false;
            rig.Run(19.9f);
            Assert.AreEqual("", rig.Shown, "The time starts again");
        }

        // AC-GDE-12, AC-GDE-21 and the ring of the counter.
        [Test]
        public void Tick_NoTimeForAHint_ShowsNone()
        {
            var serving = new GuideRig { WaitingCount = 1, IsServing = true };
            var reading = new GuideRig { WaitingCount = 1, IsOpen = true };
            var decorating = new GuideRig { WaitingCount = 1 };
            decorating.Session.Enter();
            var paused = new GuideRig { WaitingCount = 1 };
            paused.Box.Clock.AddPause(PauseReason.Decor);
            var atCounter = new GuideRig { WaitingCount = 1 };
            atCounter.Box.GoTo(Counter);
            var beginner = new GuideRig { WaitingCount = 1 };
            foreach (GuideRig rig in new[] { serving, reading, decorating, paused, atCounter, beginner })
            {
                if (rig == beginner) rig.Finish(1, 3, 4);
                else rig.FinishAll();
                rig.Box.SetShelf(BoxRig.Noodle, 1);
                rig.Run(30f);
                Assert.AreEqual("", rig.Shown);
            }
        }

        // AC-GDE-20.
        [Test]
        public void Tick_StandsStillWithNoCustomer_HintsAtTheGoods()
        {
            var holding = new GuideRig();
            holding.FinishAll();
            holding.Box.Hold(BoxRig.Box(BoxRig.Soda, 4), BoxRig.Box(BoxRig.Noodle, 2));
            holding.Run(20.1f);
            Assert.AreEqual("Shelf shelf_noodle", holding.Shown, "The box on top is emptied first");

            var full = new GuideRig();
            full.FinishAll();
            full.Box.SetShelf(BoxRig.Noodle, 1);
            full.Box.Place((0, BoxRig.Box(BoxRig.Noodle, 6)), (3, BoxRig.Box(BoxRig.Soda, 6)));
            full.Run(20.1f);
            Assert.AreEqual("DoorBox 3", full.Shown, "Only soda has run out");

            var empty = new GuideRig();
            empty.FinishAll();
            empty.Run(20.1f);
            Assert.AreEqual("Computer", empty.Shown);
            empty.Box.Ordering.TryOrder(BoxRig.Noodle);
            empty.Run();
            Assert.AreEqual("", empty.Shown, "Goods are on their way");

            var poor = new GuideRig(money: 11);
            poor.FinishAll();
            poor.Run(20.1f);
            Assert.AreEqual("", poor.Shown);

            var stocked = new GuideRig();
            stocked.FinishAll();
            stocked.Box.SetShelf(BoxRig.Candy, 1);
            stocked.Run(20.1f);
            Assert.AreEqual("", stocked.Shown);
        }

        // AC-GDE-13.
        [Test]
        public void Tick_PanelOpenAndACustomerComes_StaysAtTheGoods()
        {
            var rig = new GuideRig { IsOpen = true, Tab = PanelTab.Goods };
            rig.Finish(1, 2);
            rig.Run();
            Assert.AreEqual("GoodCell good_candy", rig.Shown);
            rig.WaitingCount = 1;
            rig.Run();
            Assert.AreEqual("GoodCell good_candy", rig.Shown);
            rig.Tab = PanelTab.Decor;
            rig.Run();
            Assert.AreEqual("PanelTab Goods", rig.Shown);
            rig.Tab = PanelTab.Goods;
            Assert.IsTrue(rig.Box.Wallet.TrySpend(49, MoneyReason.DecorPurchase));
            rig.Run(3.1f);
            Assert.AreEqual("", rig.Shown);
            rig.IsOpen = false;
            rig.Run();
            Assert.AreEqual("Counter", rig.Shown);
        }

        // AC-GDE-14.
        [Test]
        public void Tick_DecorTooDearAgain_KeepsTheArrowForThreeSeconds()
        {
            var rig = new GuideRig { IsOpen = true, Tab = PanelTab.Decor };
            rig.Finish(1, 2, 3, 4);
            rig.Allow(GuideRig.Stool);
            rig.Run();
            rig.Allow();
            for (int i = 0; i < 58; i++)
            {
                rig.Run();
                Assert.AreEqual("DecorCell decor_stool", rig.Shown);
            }

            rig.Allow(GuideRig.Stool);
            rig.Run();
            rig.Allow();
            rig.Run(2.9f);
            Assert.AreEqual("DecorCell decor_stool", rig.Shown, "The three seconds start again");
            rig.Run(0.2f);
            Assert.AreEqual("", rig.Shown);

            // The same for a customer who has gone.
            var shop = new GuideRig { WaitingCount = 1 };
            shop.Finish(1, 2, 4);
            shop.Run();
            shop.WaitingCount = 0;
            shop.Run(2.9f);
            Assert.AreEqual("Counter", shop.Shown);
            shop.Run(0.2f);
            Assert.AreEqual("", shop.Shown);
        }

        // Closed and opened again: the cell from before is no longer known, so the arrow does not point at it.
        [Test]
        public void Tick_PanelClosedWhileTheTargetIsKept_ForgetsTheCell()
        {
            var rig = new GuideRig { IsOpen = true, Tab = PanelTab.Decor };
            rig.Finish(1, 2, 3, 4);
            rig.Allow(GuideRig.Stool);
            rig.Run();
            rig.Allow();
            rig.IsOpen = false;
            rig.Run();
            Assert.AreEqual("Computer", rig.Shown);
            rig.IsOpen = true;
            rig.Run();
            Assert.AreEqual("", rig.Shown);
        }

        // AC-GDE-19.
        [Test]
        public void Tick_AnotherBoxIsALittleNearer_StaysAtTheFirst()
        {
            var rig = new GuideRig();
            rig.Box.Place((0, BoxRig.Box(BoxRig.Noodle, 6)), (2, BoxRig.Box(BoxRig.Soda, 6)));
            Vector2 middle = (BoxRig.BoxSpots[0] + BoxRig.BoxSpots[2]) / 2f;
            Go(-2f);
            Assert.AreEqual("DoorBox 0", rig.Shown);
            Assert.AreEqual(0.4f, Go(1.95f), 0.01f);
            Assert.AreEqual("DoorBox 0", rig.Shown);
            Assert.AreEqual(0.52f, Go(2.7f), 0.02f);
            Assert.AreEqual("DoorBox 2", rig.Shown);
            Go(-1.95f);
            Assert.AreEqual("DoorBox 2", rig.Shown);

            // How much nearer the second box is.
            float Go(float side)
            {
                Vector2 place = middle + new Vector2(side, 5f);
                rig.Box.GoTo(place);
                rig.Run();
                return Vector2.Distance(place, BoxRig.BoxSpots[0]) - Vector2.Distance(place, BoxRig.BoxSpots[2]);
            }
        }

        // The arrow would send the player to a box that does not come up.
        [Test]
        public void Tick_BoxWasPutDownInThisVisit_IsNoTarget()
        {
            var rig = new GuideRig();
            rig.Box.Hold(BoxRig.Box(BoxRig.Noodle, 5, opened: true));
            rig.Box.GoTo(BoxRig.Door);
            for (int i = 0; i < 40 && rig.Box.Ordering.DoorBoxes.Count == 0; i++) rig.Run();
            Assert.AreEqual(1, rig.Box.Ordering.DoorBoxes.Count);
            int slot = rig.Box.Ordering.DoorBoxes[0].Slot;
            Assert.IsTrue(rig.Box.Carry.IsBoxLocked(slot));
            rig.Run(1f);
            Assert.AreNotEqual($"DoorBox {slot}", rig.Shown);

            rig.Box.GoTo(BoxRig.Away);
            rig.Run(1f);
            Assert.IsFalse(rig.Box.Carry.IsBoxLocked(slot));
            Assert.AreEqual($"DoorBox {slot}", rig.Shown);
        }

        // AC-GDE-22.
        [Test]
        public void StepDone_TheSameThingTwice_ComesOnce()
        {
            var rig = new GuideRig { WaitingCount = 1 };
            rig.Pay();
            rig.Pay();
            rig.Buy();
            rig.Buy();
            rig.Run();
            rig.WaitingCount = 0;
            rig.Run(4f);
            CollectionAssert.AreEqual(new[] { 3, 5 }, rig.Done);
        }

        // AC-GDE-24.
        [Test]
        public void Tick_LoadingOrPanelOpen_HidesTheArrowInTheShop()
        {
            var loading = new GuideRig(isLoaded: false);
            loading.Run();
            Assert.AreEqual("", loading.Shown);

            var rig = new GuideRig(isNewGame: true);
            rig.Finish(4, 5);
            rig.Run();
            Assert.AreEqual("DoorBox 0", rig.Shown);
            rig.IsOpen = true;
            rig.Run();
            Assert.AreEqual("", rig.Shown);
            rig.TrayCount = 1;
            rig.Run();
            Assert.AreEqual("DecorateButton", rig.Shown);
            rig.IsOpen = false;
            rig.Session.Enter();
            rig.Run();
            Assert.AreEqual("FirstTrayCell", rig.Shown);
        }

        // Somebody who saves for a pack may not buy decor for a long time. The shelf comes before that hint.
        [Test]
        public void Tick_GoodsWithoutAShelfAndDecorToBuy_PointsAtTheShelfFirst()
        {
            var rig = new GuideRig();
            rig.Finish(1, 2, 3, 4);
            rig.Allow(GuideRig.Stool);
            rig.Run();
            Assert.AreEqual("Computer", rig.Shown);

            rig.Box.Unlocks.OpenOwned(BoxRig.CoffeePack);
            rig.Box.Hold(BoxRig.Box(BoxRig.Coffee, 6, cost: 4), BoxRig.Box(BoxRig.Noodle, 6));
            foreach (string good in new[] { BoxRig.Soda, BoxRig.Snack }) rig.Box.SetShelf(good, 3);
            rig.Run();
            Assert.AreEqual("Shelf shelf_candy", rig.Shown, "The noodle shelf gets noodles");
        }

        // AC-GDE-26
        [Test]
        public void Tick_FirstGoodsWithoutAShelf_PointsAtTheBareShelfAtOnceButOnlyOnce()
        {
            var rig = new GuideRig();
            rig.FinishAll();
            rig.Box.Unlocks.OpenOwned(BoxRig.CoffeePack);
            foreach (string good in new[] { BoxRig.Noodle, BoxRig.Soda, BoxRig.Snack }) rig.Box.SetShelf(good, 3);
            rig.Box.Hold(BoxRig.Box(BoxRig.Coffee, 6, cost: 4));
            rig.Run();
            Assert.AreEqual("Shelf shelf_candy", rig.Shown);

            rig.Box.GoToShelf(BoxRig.Candy);
            rig.Run(4f);
            Assert.IsTrue(rig.Box.Swap.HasSwapped);
            Assert.AreEqual("", rig.Shown);

            // Now candy has no shelf, and noodles have just sold out.
            rig.Box.GoTo(BoxRig.Away);
            rig.Box.SetShelf(BoxRig.Noodle, 0);
            rig.Box.Hold(BoxRig.Box(BoxRig.Candy, 12, cost: 1));
            rig.Run(10f);
            Assert.AreEqual("", rig.Shown);
        }
    }
}
