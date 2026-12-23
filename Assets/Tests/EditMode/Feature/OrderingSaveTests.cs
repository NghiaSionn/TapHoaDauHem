using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Ordering story 003: a new shop, saving and loading.</summary>
    public class OrderingSaveTests
    {
        // AC-ORD-01 and 22
        [Test]
        public void SetNewGame_Door_HasOneBoxOfNoodlesOnTheGround()
        {
            var rig = new BoxRig(isNewGame: true);

            Assert.AreEqual("0:noodle 6@3", rig.DoorText);
            Assert.AreEqual(1, rig.Ordering.UsedDoorSlots);
            rig.Tick();
            Assert.IsEmpty(rig.Take());
            Assert.IsTrue(rig.Ordering.TryTakeBox(0, out _));
        }

        [Test]
        public void SetNewGame_FirstGoodsAreGone_LeavesTheDoorEmpty()
        {
            var rig = new BoxRig(isLoaded: false);
            rig.OrderTuning.Value = BoxRig.OrderNumbers(firstBox: "good_nothing");

            rig.Ordering.SetNewGame();

            Assert.AreEqual("", rig.DoorText);
            Assert.AreEqual(1, rig.Log.Warnings.Count);
        }

        // AC-ORD-12 and 28: one of goods that are gone, one that no shelf sells.
        [TestCase("good_nothing")]
        [TestCase(BoxRig.Unsold)]
        public void TryRestore_GoodsThatNobodyCanSell_ArePaidBack(string goodId)
        {
            var rig = new BoxRig(isLoaded: false);

            int refund = BoxRig.Restore(rig.Ordering, BoxRig.OrdersJson(
                BoxRig.OrderJson(3, 1002),
                BoxRig.DoorJson((0, BoxRig.Box(goodId, 6, cost: 4)), (4, BoxRig.Box(BoxRig.Candy, 5, 1, true)))));

            Assert.AreEqual(24, refund);
            Assert.AreEqual("4:candy 5@1*", rig.DoorText);
            Assert.AreEqual(2, rig.Ordering.UsedDoorSlots);
            Assert.AreEqual(1, rig.Log.Warnings.Count);
        }

        // More units than fit in a box: the rest never existed, so nothing is paid back.
        [Test]
        public void TryRestore_TooManyUnits_AreCutToAFullBox()
        {
            var rig = new BoxRig(isLoaded: false);

            Assert.AreEqual(0, BoxRig.Restore(rig.Ordering, BoxRig.OrdersJson(
                BoxRig.OrderJson(3, 1002, BoxRig.Noodle, 999), BoxRig.DoorJson((4, BoxRig.Box(BoxRig.Candy, 13))))));

            Assert.AreEqual("4:candy 12@3", rig.DoorText);
            StringAssert.Contains("\"count\":6", rig.Ordering.Capture());
            StringAssert.DoesNotContain("999", rig.Ordering.Capture());
        }

        [Test]
        public void TryRestore_OrderOfGoodsThatNobodySells_IsPaidBack()
        {
            var rig = new BoxRig(isLoaded: false);

            Assert.AreEqual(24, BoxRig.Restore(
                rig.Ordering, BoxRig.OrdersJson(BoxRig.OrderJson(3, 1002, BoxRig.Unsold, 6, 4), "")));

            Assert.AreEqual(0, rig.Ordering.UsedDoorSlots);
        }

        // AC-ORD-13, and times that are no time.
        [TestCase("50000")]
        [TestCase("NaN")]
        public void TryRestore_OrderFarAway_ComesAsSoonAsANewOne(string arriveAt)
        {
            var rig = new BoxRig(isLoaded: false);
            string json = BoxRig.OrdersJson(BoxRig.OrderJson(3, 12345), "").Replace("12345", arriveAt);
            if (!rig.Ordering.TryRestore(json, new LoadReport())) Assert.Ignore("Not JSON for Unity: " + arriveAt);
            rig.Saves.IsLoaded = true;

            rig.Tick(3.45f);
            Assert.AreEqual("", rig.DoorText);
            rig.Tick(0.05f);

            Assert.AreEqual("0:noodle 6@3", rig.DoorText);
        }

        // AC-ORD-14
        [Test]
        public void TryRestore_EightBoxes_LosesNone()
        {
            var rig = new BoxRig(isLoaded: false);
            BoxRig.Restore(rig.Ordering, BoxRig.OrdersJson("", BoxRig.DoorJson(
                Enumerable.Range(0, 8).Select(i => (i, BoxRig.Box(BoxRig.Candy, i + 1, 1, opened: true))).ToArray())));
            rig.Saves.IsLoaded = true;
            rig.Tick();
            Assert.AreEqual(6, rig.Ordering.DoorBoxes.Count);
            Assert.AreEqual(8, rig.Ordering.UsedDoorSlots);

            int units = 0;
            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(rig.Ordering.TryTakeBox(rig.Ordering.DoorBoxes[0].Slot, out BoxData box));
                Assert.IsTrue(box.Opened);
                units += box.Count;
                rig.Tick();
            }

            Assert.AreEqual(36, units);
            Assert.AreEqual(0, rig.Ordering.UsedDoorSlots);
        }

        [Test]
        public void TryRestore_WrongAndDoubleSlots_GoToFreeOnes()
        {
            var rig = new BoxRig(isLoaded: false);

            BoxRig.Restore(rig.Ordering, BoxRig.OrdersJson("", BoxRig.DoorJson(
                (-3, BoxRig.Box(BoxRig.Candy, 1)), (0, BoxRig.Box(BoxRig.Candy, 2)), (0, BoxRig.Box(BoxRig.Candy, 3)),
                (99, BoxRig.Box(BoxRig.Candy, 4)))));

            Assert.AreEqual("0:candy 2@3, 1:candy 1@3, 2:candy 3@3, 3:candy 4@3", rig.DoorText);
        }

        // AC-ORD-23
        [Test]
        public void TryRestore_OrderThatIsOver_StandsAtTheDoorWithoutACourier()
        {
            var rig = new BoxRig(isLoaded: false);
            BoxRig.Restore(rig.Ordering, BoxRig.OrdersJson(
                BoxRig.OrderJson(3, 990), BoxRig.DoorJson((0, BoxRig.Box(BoxRig.Soda, 6)))));
            rig.Saves.IsLoaded = true;

            rig.Tick(0f);

            CollectionAssert.AreEqual(new[] { "arrived 1 noodle @0" }, rig.Take());
            Assert.AreEqual(DoorBox.NoTrip, rig.Ordering.DoorBoxes[1].TripAt);
            Assert.IsTrue(rig.Ordering.TryTakeBox(1, out _));
        }

        // AC-ORD-24
        [Test]
        public void TryRestore_OrderNearTheDoor_HasItsCourierHalfWay()
        {
            var rig = new BoxRig(isLoaded: false);
            BoxRig.Restore(rig.Ordering, BoxRig.OrdersJson(BoxRig.OrderJson(3, 1000.6), ""));
            rig.Saves.IsLoaded = true;

            rig.Tick(0f);
            CollectionAssert.AreEqual(new[] { "courier 0.6 until 0.9 with 1 @0" }, rig.Take());
            Assert.AreEqual(0.6f, CourierMath.RideInProgress(1000.6, rig.Clock.GameTime, 1.5f), 0.001f);

            rig.Run(0.6f);
            CollectionAssert.AreEqual(new[] { "arrived 0 noodle @0.6", "landed 0 noodle @0.6" }, rig.Take());
        }

        // AC-ORD-26
        [TestCase(12, 12)]
        [TestCase(0, 6)]
        [TestCase(-5, 6)]
        public void TryRestore_NextNumber_IsNeverUsedTwice(int saved, int expected)
        {
            var rig = new BoxRig(isLoaded: false);
            BoxRig.Restore(rig.Ordering, BoxRig.OrdersJson(BoxRig.OrderJson(5, 1002), "", saved));
            rig.Saves.IsLoaded = true;
            BoxRig loaded = rig.Reload();

            loaded.Ordering.TryOrder(BoxRig.Noodle);

            CollectionAssert.AreEqual(new[] { $"ordered {expected} noodle for 3.5 @0" }, loaded.Take());
        }

        // AC-ORD-27
        [Test]
        public void Reload_OpenedBoxAtTheDoor_StaysOpened()
        {
            var rig = new BoxRig();
            Assert.IsTrue(rig.Ordering.TryReturnBox(BoxRig.Box(BoxRig.Noodle, 3, opened: true), out int slot));

            BoxRig loaded = rig.Reload();

            Assert.AreEqual("0:noodle 3@3*", loaded.DoorText);
            Assert.IsTrue(loaded.Ordering.TryTakeBox(slot, out BoxData box));
            Assert.AreEqual((3, true), (box.Count, box.Opened));
        }

        [Test]
        public void Reload_OrdersOnTheWay_ComeAtTheSameTime()
        {
            var rig = new BoxRig(money: 100);
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Run(0.4f);
            rig.Ordering.TryOrder(BoxRig.Soda);
            rig.Run(1f);

            BoxRig loaded = rig.Reload();
            loaded.Run(3f);

            Assert.AreEqual(rig.Wallet.Balance, loaded.Wallet.Balance);
            CollectionAssert.AreEqual(
                new[]
                {
                    "courier 3.5 until 4.2 with 2 @2", "arrived 0 noodle @3.5", "landed 0 noodle @3.5",
                    "arrived 1 soda @3.9", "landed 1 soda @3.9",
                },
                loaded.Take());
        }

        [TestCase("\"count\":6", "\"count\":0")]
        [TestCase("\"count\":6", "\"count\":-6")]
        [TestCase("\"count\":6,", "")]
        [TestCase("\"cost\":3", "\"cost\":-1")]
        [TestCase("\"cost\":3,", "")]
        public void TryRestore_UnreadableNumber_DropsTheBoxWithoutMoney(string from, string to)
        {
            var rig = new BoxRig(isLoaded: false);
            string json = BoxRig.OrdersJson("", BoxRig.DoorJson((0, BoxRig.Box(BoxRig.Noodle, 6)))).Replace(from, to);

            Assert.AreEqual(0, BoxRig.Restore(rig.Ordering, json));

            Assert.AreEqual("", rig.DoorText);
            Assert.AreEqual(1, rig.Log.Warnings.Count);
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"v\":2,\"next_order\":1,\"orders\":[],\"boxes\":[]}")]
        public void TryRestore_DamagedSection_ChangesNothing(string json)
        {
            var rig = new BoxRig(isNewGame: true, isLoaded: false);

            Assert.IsFalse(rig.Ordering.TryRestore(json, new LoadReport()));
            Assert.AreEqual("0:noodle 6@3", rig.DoorText);

            rig.Ordering.SetDamaged();
            Assert.AreEqual(0, rig.Ordering.UsedDoorSlots);
        }

        [Test]
        public void Section_OfTheFile_LoadsAfterTheShelvesAndNeverFromTheBackup()
        {
            var rig = new BoxRig();

            Assert.AreEqual(("orders", false), (rig.Ordering.Key, rig.Ordering.CanRestoreFromBackup));
            Assert.Greater(rig.Ordering.LoadOrder, rig.Shelves.LoadOrder);
            Assert.Greater(rig.Ordering.LoadOrder, rig.Clock.LoadOrder);
            Assert.AreEqual(("carry", false), (rig.Carry.Key, rig.Carry.CanRestoreFromBackup));
            Assert.Greater(rig.Carry.LoadOrder, rig.Ordering.LoadOrder);
        }
    }
}
