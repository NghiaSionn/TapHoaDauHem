using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Carry-stock stories 001 to 003: picking up, filling shelves and putting back.</summary>
    public class CarryStackTests
    {
        // Picking up.

        // AC-CAR-01 and 02. The distance itself is too far.
        [TestCase(0.44f, true)]
        [TestCase(0.45f, false)]
        [TestCase(0.46f, false)]
        public void Tick_NearABox_PicksItUpInsideTheRadius(float distance, bool isPicked)
        {
            var rig = new BoxRig();
            rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)));

            rig.GoTo(BoxRig.BoxSpots[0] + new Vector2(0f, distance));

            Assert.AreEqual(isPicked ? "noodle 6@3" : "", rig.HandsText);
            Assert.AreEqual(isPicked ? "" : "0:noodle 6@3", rig.DoorText);
            CollectionAssert.AreEqual(
                isPicked ? new[] { "taken 0 @0", "picked noodle from 0 hand 0 @0" } : new string[0], rig.Take());
        }

        // AC-CAR-05. A box is a frame of its own.
        [Test]
        public void Tick_TwoBoxesInReach_TakesTheNearerOneFirst()
        {
            var rig = new BoxRig();
            rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)), (1, BoxRig.Box(BoxRig.Soda, 6)));

            rig.GoTo(BoxRig.BoxSpots[1] - new Vector2(0.2f, 0f));
            Assert.AreEqual("soda 6@3", rig.HandsText);

            rig.Tick();
            Assert.AreEqual("soda 6@3, noodle 6@3", rig.HandsText);
        }

        [Test]
        public void Tick_SameDistance_TakesTheLowerSlot()
        {
            var rig = new BoxRig();
            rig.Place((1, BoxRig.Box(BoxRig.Soda, 6)), (4, BoxRig.Box(BoxRig.Noodle, 6)));

            rig.GoTo(BoxRig.Door);

            Assert.AreEqual("soda 6@3", rig.HandsText);
        }

        // AC-CAR-03
        [Test]
        public void Tick_FullHands_LeaveTheThirdBox()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6), BoxRig.Box(BoxRig.Soda, 6));
            rig.Place((0, BoxRig.Box(BoxRig.Candy, 12)));

            rig.GoTo(BoxRig.BoxSpots[0]);
            rig.Run(1f);

            Assert.AreEqual("0:candy 12@3", rig.DoorText);
            Assert.IsEmpty(rig.Take());
        }

        // AC-CAR-04
        [Test]
        public void Tick_BoxStillInTheAir_IsPickedUpWhenItLands()
        {
            var rig = new BoxRig(money: 100);
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Ordering.TryOrder(BoxRig.Soda);
            rig.GoTo(BoxRig.BoxSpots[1] + new Vector2(0.2f, 0f));
            rig.Take();

            rig.Run(4f);

            CollectionAssert.AreEqual(new[] { "picked soda from 1 hand 0 @3.65" }, rig.Take("picked"));
        }

        // Filling shelves.

        // AC-CAR-06, and the rhythm of ADR-0009: at any frame rate no unit is more than one frame late.
        [TestCase(0.05f)]
        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        [TestCase(0.25f)]
        public void Tick_TwoFullBoxes_KeepTheRhythm(float frame)
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6), BoxRig.Box(BoxRig.Noodle, 6));
            var times = new System.Collections.Generic.List<double>();
            rig.Carry.ItemFlew += _ => times.Add(rig.Clock.GameTime - BoxRig.Start);

            rig.GoToShelf(BoxRig.Noodle);
            for (int i = 0; i < 80 && times.Count < 12; i++) rig.Tick(frame);
            for (int i = 0; i < 150 && times.Count < 12; i++) rig.Tick(frame);

            Assert.AreEqual(12, times.Count);
            for (int i = 0; i < times.Count; i++)
            {
                Assert.GreaterOrEqual(times[i], i * 0.15 - 0.001, $"unit {i}");
                Assert.Less(times[i], i * 0.15 + frame + 0.001, $"unit {i}");
            }

            Assert.AreEqual("", rig.HandsText);
            Assert.AreEqual(12, rig.Shelf().OnShelf);
        }

        // AC-CAR-06
        [Test]
        public void Tick_FullBoxAtItsShelf_EmptiesInSixSteps()
        {
            var rig = new BoxRig();
            rig.SetShelf(BoxRig.Noodle, 3);
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));

            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(2f);

            CollectionAssert.AreEqual(
                new[]
                {
                    "flew noodle to shelf_noodle 3 hand 0 @0", "flew noodle to shelf_noodle 4 hand 0 @0.15",
                    "flew noodle to shelf_noodle 5 hand 0 @0.3", "flew noodle to shelf_noodle 6 hand 0 @0.45",
                    "flew noodle to shelf_noodle 7 hand 0 @0.6", "flew noodle to shelf_noodle 8 hand 0 @0.75",
                    "emptied noodle hand 0 @0.75",
                },
                rig.Take());
        }

        // AC-CAR-28: the last unit of two boxes is on the shelf 1.9 s after the first one left.
        [Test]
        public void Tick_TwoFullBoxes_AreOnTheShelfAfter1Point9Seconds()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6), BoxRig.Box(BoxRig.Noodle, 6));
            double lastLanded = 0;
            rig.Shelves.ItemLanded += _ => lastLanded = rig.Clock.GameTime - BoxRig.Start;

            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(3f);

            Assert.AreEqual(1.9, lastLanded, 0.001);
            CollectionAssert.AreEqual(
                new[] { "emptied noodle hand 1 @0.75", "emptied noodle hand 0 @1.65" }, rig.Take("emptied"));
        }

        // AC-CAR-07
        [Test]
        public void Tick_ShelfGetsFull_KeepsTheRestInAnOpenedBox()
        {
            var rig = new BoxRig();
            rig.SetShelf(BoxRig.Noodle, 10);
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));

            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(2f);

            Assert.AreEqual("noodle 4@3*", rig.HandsText);
            Assert.AreEqual(12, rig.Shelf().OnShelf);
        }

        // AC-CAR-08
        [Test]
        public void Tick_OpenedBoxBelowAFullOne_IsEmptiedFirst()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 2, opened: true), BoxRig.Box(BoxRig.Noodle, 6));
            Assert.IsTrue(rig.Carry.TryGetNextBox(out BoxData next));
            Assert.AreEqual(2, next.Count);

            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(0.15f);

            Assert.AreEqual("noodle 6@3", rig.HandsText);
            CollectionAssert.AreEqual(new[] { "emptied noodle hand 0 @0.15" }, rig.Take("emptied"));
        }

        [Test]
        public void TryGetNextBox_ClosedBoxes_IsTheHighest()
        {
            var rig = new BoxRig();
            Assert.IsFalse(rig.Carry.TryGetNextBox(out _));

            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6), BoxRig.Box(BoxRig.Soda, 6));

            Assert.IsTrue(rig.Carry.TryGetNextBox(out BoxData next));
            Assert.AreEqual(BoxRig.Soda, next.GoodId);
        }

        // AC-CAR-09
        [Test]
        public void Tick_ShelfOfOtherGoods_GetsNothing()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Snack, 6));

            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(1f);

            Assert.AreEqual("snack 6@3", rig.HandsText);
            Assert.IsEmpty(rig.Take());
        }

        // AC-CAR-10, and coming back starts at once.
        [Test]
        public void Tick_LeavingTheShelf_StopsAndStartsAgain()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));
            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(0.3f);
            Assert.AreEqual(3, rig.Shelf().OnShelf);

            rig.GoTo(BoxRig.Away);
            rig.Run(0.05f);
            Assert.AreEqual(3, rig.Shelf().OnShelf);
            Assert.AreEqual("noodle 3@3*", rig.HandsText);

            rig.GoToShelf(BoxRig.Noodle);
            Assert.AreEqual(4, rig.Shelf().OnShelf);
        }

        // AC-CAR-26
        [Test]
        public void Tick_CustomerTakesOneFromAFullShelf_IsFilledInTheRhythm()
        {
            var rig = new BoxRig();
            rig.SetShelf(BoxRig.Noodle, 12);
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));
            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(1f);
            Assert.IsEmpty(rig.Take());
            rig.SetShelf(BoxRig.Noodle, 11);

            rig.Run(0.15f);

            CollectionAssert.AreEqual(new[] { "flew noodle to shelf_noodle 11 hand 0 @1.05" }, rig.Take());
        }

        // AC-CAR-27
        [Test]
        public void Tick_BetweenTwoShelves_FillsTheNearerOneFirst()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 2), BoxRig.Box(BoxRig.Soda, 2));

            rig.GoTo(BoxRig.ShelfSpot(BoxRig.Noodle) + new Vector2(0.4f, 0f));
            rig.Run(1f);

            CollectionAssert.AreEqual(
                new[]
                {
                    "flew noodle to shelf_noodle 0 hand 0 @0", "flew noodle to shelf_noodle 1 hand 0 @0.15",
                    "flew soda to shelf_soda 0 hand 0 @0.3", "flew soda to shelf_soda 1 hand 0 @0.45",
                },
                rig.Take("flew"));
        }

        // The other shelf is the nearer one now, so its place in the list does not decide.
        [Test]
        public void Tick_BetweenTwoShelvesOnTheOtherSide_FillsThatOneFirst()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 2), BoxRig.Box(BoxRig.Soda, 2));

            rig.GoTo(BoxRig.ShelfSpot(BoxRig.Soda) - new Vector2(0.4f, 0f));
            rig.Run(1f);

            CollectionAssert.AreEqual(
                new[]
                {
                    "flew soda to shelf_soda 0 hand 1 @0", "flew soda to shelf_soda 1 hand 1 @0.15",
                    "flew noodle to shelf_noodle 0 hand 0 @0.3", "flew noodle to shelf_noodle 1 hand 0 @0.45",
                },
                rig.Take("flew"));
        }

        // Each unit keeps what its box cost.
        [Test]
        public void Tick_BoxesOfDifferentCost_KeepThePriceOfEachUnit()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 2, cost: 0), BoxRig.Box(BoxRig.Noodle, 3, cost: 4));

            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(1f);

            StringAssert.Contains("\"count\":3,\"cost\":4},{\"count\":2,\"cost\":0}", Lots(rig));
        }

        // Putting back.

        // AC-CAR-11 and 12
        [Test]
        public void Tick_OpenedBoxAtTheDoor_GoesBackAndStaysUntilTheNextVisit()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 3, opened: true));
            rig.Place((0, BoxRig.Box(BoxRig.Candy, 12)), (2, BoxRig.Box(BoxRig.Candy, 12)));

            rig.GoTo(BoxRig.Door - new Vector2(0f, 0.5f));
            Assert.AreEqual("0:candy 12@3, 1:noodle 3@3*, 2:candy 12@3", rig.DoorText);
            CollectionAssert.AreEqual(
                new[] { "returned 1 noodle @0", "dropped noodle to 1 hand 0 @0" }, rig.Take());

            rig.GoTo(BoxRig.BoxSpots[1]);
            rig.Run(2f);
            Assert.AreEqual("", rig.HandsText);

            rig.GoTo(BoxRig.Away);
            rig.GoTo(BoxRig.BoxSpots[1]);
            Assert.AreEqual("noodle 3@3*", rig.HandsText);
        }

        // AC-CAR-13
        [Test]
        public void Tick_ClosedBoxAtTheDoor_StaysInTheHands()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));

            rig.GoTo(BoxRig.Door);
            rig.Run(1f);

            Assert.AreEqual("noodle 6@3", rig.HandsText);
            Assert.IsEmpty(rig.Take());
        }

        [Test]
        public void Tick_OpenedAndClosedBox_OnlyTheOpenedOneGoesBack()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 3, opened: true), BoxRig.Box(BoxRig.Soda, 6));

            rig.GoTo(BoxRig.Door);
            rig.Run(1f);

            Assert.AreEqual("soda 6@3", rig.HandsText);
            Assert.AreEqual("0:noodle 3@3*", rig.DoorText);
        }

        // AC-CAR-14: one place, two boxes.
        [Test]
        public void Tick_OnePlaceForTwoOpenedBoxes_KeepsTheLowerOne()
        {
            var rig = new BoxRig();
            HoldTwoOpened(rig);
            rig.Place(Fill(5));

            // In the ring, but no box is in reach.
            rig.GoTo(BoxRig.Door + new Vector2(0f, 0.78f));
            rig.Run(2f);

            Assert.AreEqual("noodle 2@3*", rig.HandsText);
            CollectionAssert.AreEqual(
                new[] { "returned 5 soda @0", "dropped soda to 5 hand 1 @0", "rejected noodle @0.15" }, rig.Take());
        }

        // AC-CAR-21 and 22: free floor does not help when boxes on order need it.
        [TestCase(1)]
        [TestCase(2)]
        public void Tick_EveryPlaceIsNeeded_IsRefusedOnce(int boxes)
        {
            var rig = new BoxRig(money: 500);
            if (boxes == 2) HoldTwoOpened(rig);
            else rig.Hold(BoxRig.Box(BoxRig.Noodle, 3, opened: true));
            string before = rig.HandsText;
            for (int i = 0; i < 6; i++) rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Take();

            rig.GoTo(BoxRig.Door);
            rig.Run(1f);

            Assert.AreEqual(before, rig.HandsText);
            Assert.AreEqual("", rig.DoorText);
            CollectionAssert.AreEqual(new[] { boxes == 2 ? "rejected soda @0" : "rejected noodle @0" }, rig.Take());

            rig.GoTo(BoxRig.Away);
            rig.GoTo(BoxRig.Door);
            Assert.AreEqual(1, rig.Take("rejected").Length, "A new visit asks again");
        }

        [Test]
        public void Tick_TwoOpenedBoxes_GoBackOneAfterTheOther()
        {
            var rig = new BoxRig();
            HoldTwoOpened(rig);

            rig.GoTo(BoxRig.Door);
            rig.Run(1f);

            CollectionAssert.AreEqual(
                new[] { "dropped soda to 0 hand 1 @0", "dropped noodle to 1 hand 0 @0.15" }, rig.Take("dropped"));
            Assert.AreEqual("", rig.HandsText);
        }

        // AC-CAR-30
        [Test]
        public void Tick_LeavingBeforeTheSecondBox_KeepsIt()
        {
            var rig = new BoxRig();
            HoldTwoOpened(rig);
            rig.GoTo(BoxRig.Door);
            rig.Run(0.1f);

            rig.GoTo(BoxRig.Away);
            rig.Run(1f);

            Assert.AreEqual("noodle 2@3*", rig.HandsText);
            Assert.AreEqual(1, rig.Take("dropped").Length);
        }

        // AC-CAR-33: the lock ends where the ring ends, and there the box is out of reach.
        [Test]
        public void Tick_WalkingOutOverTheBox_DoesNotPickItUp()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 3, opened: true));
            rig.GoTo(BoxRig.Door);
            Assert.AreEqual("0:noodle 3@3*", rig.DoorText);

            Vector2 outward = Vector2.Normalize(BoxRig.BoxSpots[0] - BoxRig.Door);
            for (float distance = 0f; distance < 1.3f; distance += 0.02f) rig.GoTo(BoxRig.Door + outward * distance);

            Assert.AreEqual("", rig.HandsText);
        }

        // AC-CAR-34
        [Test]
        public void Tick_OpenedBoxPickedUpInTheRing_StaysInTheHands()
        {
            var rig = new BoxRig();
            rig.Place((1, BoxRig.Box(BoxRig.Noodle, 3, opened: true)));

            rig.GoTo(BoxRig.BoxSpots[1]);
            rig.Run(2f);

            Assert.AreEqual("noodle 3@3*", rig.HandsText);
            Assert.IsEmpty(rig.Take("dropped"));
        }

        // AC-CAR-12: another box is not locked.
        [Test]
        public void Tick_AfterPuttingABoxBack_OthersCanBePickedUp()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 3, opened: true));
            rig.Place((1, BoxRig.Box(BoxRig.Candy, 12)));

            rig.GoTo(BoxRig.Door + new Vector2(0f, 0.7f));
            Assert.AreEqual("0:noodle 3@3*, 1:candy 12@3", rig.DoorText);
            rig.GoTo(BoxRig.BoxSpots[1]);

            Assert.AreEqual("candy 12@3", rig.HandsText);
        }

        // The clock stands still.

        // AC-CAR-23
        [Test]
        public void Tick_DecorateAndComeBack_KeepsTheBoxLocked()
        {
            var rig = new BoxRig();
            HoldTwoOpened(rig);
            rig.GoTo(BoxRig.BoxSpots[1]);
            Assert.AreEqual("0:soda 2@3*", rig.DoorText);
            rig.Shopkeeper.Position = BoxRig.BoxSpots[0];

            rig.Clock.AddPause(PauseReason.Decor);
            rig.Run(1f);
            rig.Clock.RemovePause(PauseReason.Decor);
            rig.Run(1f);

            // The second box waited for its turn. The stop ended the visit.
            Assert.AreEqual("noodle 2@3*", rig.HandsText);
            Assert.AreEqual("0:soda 2@3*", rig.DoorText);

            rig.GoTo(BoxRig.Away);
            rig.GoTo(BoxRig.BoxSpots[0]);
            Assert.AreEqual("soda 2@3*", rig.HandsText);
            Assert.AreEqual("1:noodle 2@3*", rig.DoorText);
        }

        // AC-CAR-24
        [Test]
        public void Tick_ClockStandsStill_DoesNothing()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 3, opened: true));
            rig.Place((0, BoxRig.Box(BoxRig.Candy, 12)));
            rig.Clock.AddPause(PauseReason.Decor);

            rig.GoTo(BoxRig.BoxSpots[0]);
            rig.Run(1f);
            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(1f);

            Assert.AreEqual("noodle 3@3*", rig.HandsText);
            Assert.AreEqual("0:candy 12@3", rig.DoorText);
            Assert.IsEmpty(rig.Take());
        }

        // AC-CAR-15
        [Test]
        public void Tick_DecorateAtTheShelf_GoesOnAfterwards()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));
            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(0.15f);

            rig.Clock.AddPause(PauseReason.Decor);
            rig.Run(5f);
            Assert.AreEqual(2, rig.Shelf().OnShelf);
            rig.Clock.RemovePause(PauseReason.Decor);
            rig.Run(0.15f);
            Assert.AreEqual(3, rig.Shelf().OnShelf);
            rig.Run(1f);

            Assert.AreEqual(6, rig.Shelf().OnShelf);
        }

        [Test]
        public void Tick_NotLoaded_DoesNothing()
        {
            var rig = new BoxRig(isLoaded: false);
            rig.Place((0, BoxRig.Box(BoxRig.Candy, 12)));

            rig.GoTo(BoxRig.BoxSpots[0]);
            rig.Run(1f);

            Assert.AreEqual("", rig.HandsText);
        }

        private static void HoldTwoOpened(BoxRig rig) =>
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 2, opened: true), BoxRig.Box(BoxRig.Soda, 2, opened: true));

        private static (int, BoxData)[] Fill(int count) =>
            Enumerable.Range(0, count).Select(slot => (slot, BoxRig.Box(BoxRig.Candy, 12))).ToArray();

        private static string Lots(BoxRig rig)
        {
            string json = rig.Shelves.Capture();
            return System.Text.RegularExpressions.Regex.Replace(json, "\"shelf\":\"[a-z_]+\",\"good\":\"[a-z_]+\",", "");
        }
    }
}
