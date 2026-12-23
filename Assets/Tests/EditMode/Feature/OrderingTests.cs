using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Ordering stories 001 and 002: paying, waiting and the places at the door.</summary>
    public class OrderingTests
    {
        // AC-ORD-02
        [Test]
        public void TryOrder_EnoughMoney_PaysAndWaitsForTheBox()
        {
            var rig = new BoxRig(money: 60);

            Assert.AreEqual(OrderResult.Ok, rig.Ordering.CanOrder(BoxRig.Noodle));
            Assert.AreEqual(60, rig.Wallet.Balance);
            Assert.AreEqual(OrderResult.Ok, rig.Ordering.TryOrder(BoxRig.Noodle));

            Assert.AreEqual(42, rig.Wallet.Balance);
            Assert.AreEqual(1, rig.Ordering.UsedDoorSlots);
            Assert.AreEqual("", rig.DoorText);
            CollectionAssert.AreEqual(new[] { "ordered 0 noodle for 3.5 @0" }, rig.Take());
            rig.Run(3.5f);
            Assert.AreEqual("0:noodle 6@3", rig.DoorText);
            Assert.AreEqual(1, rig.Ordering.UsedDoorSlots);
        }

        // AC-ORD-03, 05, 20 and 21: the first reason that fits is the one that is told.
        [TestCase(10, 0, BoxRig.Soda, true, OrderResult.NotEnoughMoney)]
        [TestCase(36, 0, BoxRig.Soda, true, OrderResult.Ok)]
        [TestCase(35, 0, BoxRig.Soda, true, OrderResult.NotEnoughMoney)]
        [TestCase(100, 0, BoxRig.Old, true, OrderResult.Discontinued)]
        [TestCase(100, 0, "good_nothing", true, OrderResult.Discontinued)]
        [TestCase(100, 0, null, true, OrderResult.Discontinued)]
        [TestCase(0, 6, BoxRig.Old, true, OrderResult.Discontinued)]
        [TestCase(0, 6, BoxRig.Noodle, true, OrderResult.DoorFull)]
        [TestCase(100, 0, BoxRig.Noodle, false, OrderResult.NotLoaded)]
        [TestCase(0, 6, BoxRig.Old, false, OrderResult.NotLoaded)]
        public void TryOrder_AnyState_TellsTheFirstReason(
            int money, int boxes, string goodId, bool isLoaded, OrderResult expected)
        {
            var rig = new BoxRig(money, isLoaded);
            rig.Place(Boxes(boxes));

            Assert.AreEqual(expected, rig.Ordering.CanOrder(goodId));
            Assert.AreEqual(expected, rig.Ordering.TryOrder(goodId));

            if (expected == OrderResult.Ok) return;
            Assert.AreEqual(money, rig.Wallet.Balance);
            Assert.AreEqual(boxes, rig.Ordering.UsedDoorSlots);
            Assert.IsEmpty(rig.Take());
        }

        // AC-ORD-04
        [Test]
        public void TryOrder_TwoOnTheWayAndFourAtTheDoor_IsFull()
        {
            var rig = new BoxRig(money: 200);
            rig.Place(Boxes(4));
            rig.Ordering.TryOrder(BoxRig.Noodle);
            Assert.AreEqual(OrderResult.Ok, rig.Ordering.TryOrder(BoxRig.Noodle));

            Assert.AreEqual(OrderResult.DoorFull, rig.Ordering.TryOrder(BoxRig.Noodle));

            Assert.AreEqual(164, rig.Wallet.Balance);
        }

        // AC-ORD-16
        [Test]
        public void TryOrder_TenTapsInASecond_OrdersSix()
        {
            var rig = new BoxRig(money: 200);
            for (int i = 0; i < 10; i++)
            {
                rig.Ordering.TryOrder(BoxRig.Noodle);
                rig.Tick(0.1f);
            }

            Assert.AreEqual(200 - 6 * 18, rig.Wallet.Balance);
            Assert.AreEqual(6, rig.Take("ordered").Length);
            rig.Run(5f);
            Assert.AreEqual(6, rig.Ordering.DoorBoxes.Count);
        }

        // AC-ORD-06
        [Test]
        public void Tick_JustBeforeAndAtTheMoment_BringsTheBoxOnlyThen()
        {
            var rig = new BoxRig();
            rig.Ordering.TryOrder(BoxRig.Noodle);

            rig.Tick(3.49f);
            Assert.AreEqual("", rig.DoorText);

            rig.Tick(0.01f);
            Assert.AreEqual("0:noodle 6@3", rig.DoorText);
        }

        // AC-ORD-07
        [Test]
        public void Tick_HoleBetweenTwoBoxes_IsFilledFirst()
        {
            var rig = new BoxRig();
            rig.Place((0, BoxRig.Box(BoxRig.Soda, 6)), (2, BoxRig.Box(BoxRig.Soda, 6)));
            rig.Ordering.TryOrder(BoxRig.Noodle);

            rig.Run(3.5f);

            Assert.AreEqual("0:soda 6@3, 1:noodle 6@3, 2:soda 6@3", rig.DoorText);
        }

        // AC-ORD-08
        [Test]
        public void TryTakeBox_BoxOnTheGround_GivesItWithEverything()
        {
            var rig = new BoxRig();
            rig.Place((3, BoxRig.Box(BoxRig.Candy, 7, cost: 1, opened: true)));

            Assert.IsTrue(rig.Ordering.TryTakeBox(3, out BoxData box));

            Assert.AreEqual((BoxRig.Candy, 7, 1, true), (box.GoodId, box.Count, box.UnitCost, box.Opened));
            Assert.AreEqual(0, rig.Ordering.UsedDoorSlots);
            CollectionAssert.AreEqual(new[] { "taken 3 @0" }, rig.Take());
        }

        [TestCase(-1)]
        [TestCase(2)]
        [TestCase(6)]
        public void TryTakeBox_NoBoxThere_IsRefused(int slot)
        {
            var rig = new BoxRig();
            rig.Place((3, BoxRig.Box(BoxRig.Candy, 7)));

            Assert.IsFalse(rig.Ordering.TryTakeBox(slot, out _));

            Assert.AreEqual(1, rig.Ordering.UsedDoorSlots);
            Assert.AreEqual(1, rig.Log.Warnings.Count);
        }

        [Test]
        public void Commands_BeforeLoading_AreRefused()
        {
            var rig = new BoxRig(isLoaded: false);
            rig.Place((3, BoxRig.Box(BoxRig.Candy, 7)));

            Assert.IsFalse(rig.Ordering.TryTakeBox(3, out _));
            Assert.IsFalse(rig.Ordering.TryReturnBox(BoxRig.Box(BoxRig.Candy, 7), out int slot));

            Assert.AreEqual(-1, slot);
            Assert.AreEqual("3:candy 7@3", rig.DoorText);
            Assert.IsEmpty(rig.Take());
        }

        // AC-ORD-19
        [Test]
        public void TryReturnBox_EveryPlaceIsNeeded_IsRefused()
        {
            var rig = new BoxRig(money: 200);
            rig.Place(Boxes(4));
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Ordering.TryOrder(BoxRig.Noodle);
            string before = rig.DoorText;
            rig.Take();

            Assert.IsFalse(rig.Ordering.TryReturnBox(BoxRig.Box(BoxRig.Soda, 2, opened: true), out int slot));

            Assert.AreEqual(-1, slot);
            Assert.AreEqual(before, rig.DoorText);
            Assert.IsEmpty(rig.Take());
        }

        [Test]
        public void TryReturnBox_FreePlace_StandsThereAtOnce()
        {
            var rig = new BoxRig();
            rig.Place(Boxes(2));

            Assert.IsTrue(rig.Ordering.TryReturnBox(BoxRig.Box(BoxRig.Soda, 2, opened: true), out int slot));

            Assert.AreEqual(2, slot);
            CollectionAssert.AreEqual(new[] { "returned 2 soda @0" }, rig.Take());
            Assert.IsTrue(rig.Ordering.TryTakeBox(2, out BoxData box));
            Assert.IsTrue(box.Opened);
        }

        // AC-ORD-15 and 22
        [Test]
        public void GiveBox_FreeDoor_IsFullFreeAndOnTheGround()
        {
            var rig = new BoxRig(money: 0);
            var recovery = new MoneyRecovery(
                rig.Wallet, rig.Catalog, new IStockSource[] { rig.Shelves, rig.Ordering, rig.Carry }, rig.Ordering,
                rig.Log);

            recovery.ApplySafetyNet();
            recovery.ApplySafetyNet();

            // The second time the shop already has enough goods.
            Assert.AreEqual("0:candy 12@0", rig.DoorText);
            Assert.AreEqual(24, recovery.RecoveryValueAfter(0));
            rig.Tick();
            Assert.IsEmpty(rig.Take());
            Assert.IsTrue(rig.Ordering.TryTakeBox(0, out _));
        }

        [Test]
        public void GiveBox_FullDoorOrUnknownGoods_IsLogged()
        {
            var rig = new BoxRig();
            rig.Ordering.GiveBox("good_nothing");
            rig.Place(Boxes(6));
            rig.Ordering.GiveBox(BoxRig.Candy);

            Assert.AreEqual(2, rig.Log.Warnings.Count);
            Assert.AreEqual(6, rig.Ordering.DoorBoxes.Count);
        }

        // What is paid and still on the way counts, or the safety net would give a box for nothing.
        [Test]
        public void AddStockTo_OrdersDoorAndHands_CountsAll()
        {
            var rig = new BoxRig(money: 18);
            rig.Ordering.TryOrder(BoxRig.Noodle);
            Assert.AreEqual(6 * 5, Value(rig));

            rig.Run(3.5f);
            Assert.AreEqual(6 * 5, Value(rig));

            rig.GoTo(BoxRig.BoxSpots[0]);
            Assert.AreEqual("noodle 6@3", rig.HandsText);
            Assert.AreEqual(6 * 5, Value(rig));
        }

        // The rest of the game may only see it on the next frame.
        [Test]
        public void Events_ListenerReadsTheDoor_SeesTheChange()
        {
            var rig = new BoxRig();
            rig.Ordering.TryOrder(BoxRig.Noodle);
            int atArrival = -1, atTaking = -1;
            rig.Ordering.BoxArrived += _ => atArrival = rig.Ordering.DoorBoxes.Count;
            rig.Ordering.DoorBoxTaken += _ => atTaking = rig.Ordering.DoorBoxes.Count;

            rig.Run(3.5f);
            rig.Ordering.TryTakeBox(0, out _);

            Assert.AreEqual((1, 0), (atArrival, atTaking));
        }

        private static long Value(BoxRig rig)
        {
            var stock = new StockCount();
            rig.Ordering.AddStockTo(stock);
            rig.Carry.AddStockTo(stock);
            return stock.ValueAt(rig.Catalog);
        }

        private static (int, BoxData)[] Boxes(int count) =>
            Enumerable.Range(0, count).Select(slot => (slot, BoxRig.Box(BoxRig.Snack, 6, cost: 4))).ToArray();
    }
}
