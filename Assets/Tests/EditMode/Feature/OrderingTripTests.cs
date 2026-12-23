using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Ordering story 002: couriers, falling boxes and orders that found no place.</summary>
    public class OrderingTripTests
    {
        private const float Tolerance = 0.001f;

        private static readonly CourierRoute Route =
            new CourierRoute(new Vector2(12f, 0f), new Vector2(2f, 0f), rideIn: 1.5f, turnTime: 0.3f, rideOut: 1.2f);

        // AC-ORD-10
        [Test]
        public void Tick_TwoOrdersCloseTogether_ShareACourier()
        {
            var rig = new BoxRig(money: 100);
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Run(0.4f);
            rig.Ordering.TryOrder(BoxRig.Soda);

            rig.Run(4f);

            CollectionAssert.AreEqual(
                new[]
                {
                    "ordered 0 noodle for 3.5 @0", "ordered 1 soda for 3.9 @0.4", "courier 3.5 until 4.2 with 2 @2",
                    "arrived 0 noodle @3.5", "landed 0 noodle @3.5", "arrived 1 soda @3.9", "landed 1 soda @3.9",
                },
                rig.Take());
        }

        // AC-ORD-11
        [Test]
        public void Tick_TwoOrdersTwoSecondsApart_BringTwoCouriers()
        {
            var rig = new BoxRig(money: 100);
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Run(2f);
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Run(4f);

            CollectionAssert.AreEqual(
                new[] { "courier 3.5 until 3.8 with 1 @2", "courier 5.5 until 5.8 with 1 @4" }, rig.Take("courier"));

            // The first one rides away while the second one comes.
            Assert.IsTrue(CourierMath.Evaluate(new DeliveryTrip(3.5, 3.8, 1), 4.5, Route).IsVisible);
            Assert.IsTrue(CourierMath.Evaluate(new DeliveryTrip(5.5, 5.8, 1), 4.5, Route).IsVisible);
        }

        // One second after the first box is a new trip, a moment before it is not.
        [TestCase(0.95f, 1)]
        [TestCase(1f, 2)]
        public void Tick_OrderAtTheEndOfTheWindow_GetsItsOwnCourier(float apart, int couriers)
        {
            var rig = new BoxRig(money: 100);
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Run(apart);
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Run(4f);

            Assert.AreEqual(couriers, rig.Take("courier").Length);
        }

        [Test]
        public void Tick_ThreeOrdersAtOnce_FallOneAfterTheOther()
        {
            var rig = new BoxRig(money: 100);
            for (int i = 0; i < 3; i++) rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Run(3.5f);

            // All belong to the door, but two are still in the air.
            Assert.AreEqual(3, rig.Ordering.DoorBoxes.Count);
            CollectionAssert.AreEqual(
                new[] { 1003.5, 1003.65, 1003.8 }, rig.Ordering.DoorBoxes.Select(box => System.Math.Round(box.LandsAt, 3)));
            Assert.IsFalse(rig.Ordering.TryTakeBox(1, out _));

            rig.Run(0.5f);
            CollectionAssert.AreEqual(
                new[] { "landed 0 noodle @3.5", "landed 1 noodle @3.65", "landed 2 noodle @3.8" }, rig.Take("landed"));
            Assert.IsTrue(rig.Ordering.TryTakeBox(1, out _));
        }

        [Test]
        public void Tick_OneLongFrame_LosesNoEvent()
        {
            var rig = new BoxRig(money: 100);
            for (int i = 0; i < 2; i++) rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Take();

            rig.Tick(10f);

            CollectionAssert.AreEqual(
                new[]
                {
                    "courier 3.5 until 3.95 with 2 @10", "arrived 0 noodle @10", "arrived 1 noodle @10",
                    "landed 0 noodle @10", "landed 1 noodle @10",
                },
                rig.Take());
        }

        // AC-ORD-09
        [Test]
        public void Tick_ClockStandsStill_NothingArrives()
        {
            var rig = new BoxRig();
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Run(3f);
            rig.Clock.AddPause(PauseReason.Decor);
            rig.Run(30f);
            Assert.AreEqual("", rig.DoorText);
            rig.Clock.RemovePause(PauseReason.Decor);

            rig.Run(0.45f);
            Assert.AreEqual("", rig.DoorText);
            rig.Run(0.05f);
            Assert.AreEqual("0:noodle 6@3", rig.DoorText);
        }

        // AC-ORD-25
        [Test]
        public void Tick_FullDoor_OldestOrderGetsTheNextPlace()
        {
            var rig = new BoxRig(money: 500, isLoaded: false);
            BoxRig.Restore(rig.Ordering, BoxRig.OrdersJson(
                BoxRig.OrderJson(7, 995, BoxRig.Candy) + "," + BoxRig.OrderJson(9, 990, BoxRig.Soda), SixBoxes()));
            rig.Saves.IsLoaded = true;
            rig.Tick();
            Assert.AreEqual(8, rig.Ordering.UsedDoorSlots);
            Assert.IsEmpty(rig.Take());

            Assert.IsTrue(rig.Ordering.TryTakeBox(2, out _));
            rig.Tick();

            StringAssert.Contains("2:soda 6@3", rig.DoorText);
            Assert.AreEqual(7, rig.Ordering.UsedDoorSlots);
            Assert.AreEqual(OrderResult.DoorFull, rig.Ordering.CanOrder(BoxRig.Noodle));
            CollectionAssert.AreEqual(new[] { "taken 2 @0.05", "arrived 2 soda @0.1" }, rig.Take());
            Assert.IsTrue(rig.Ordering.TryTakeBox(2, out _), "It stands on the ground at once");
        }

        [Test]
        public void Incoming_BoxesOnTheWay_ShowTheFreePlacesInOrder()
        {
            var rig = new BoxRig(money: 100);
            rig.Place((1, BoxRig.Box(BoxRig.Candy, 12)));
            rig.Ordering.TryOrder(BoxRig.Noodle);
            rig.Ordering.TryOrder(BoxRig.Soda);
            rig.Tick();

            CollectionAssert.AreEqual(
                new[] { (0, BoxRig.Noodle), (2, BoxRig.Soda) },
                rig.Ordering.Incoming.Select(box => (box.ExpectedSlot, box.Box.GoodId)));

            rig.Run(4f);
            Assert.IsEmpty(rig.Ordering.Incoming);
            Assert.AreEqual("0:noodle 6@3, 1:candy 12@3, 2:soda 6@6", rig.DoorText);
        }

        // The ride. The courier slows down before the stop and speeds up after turning.

        [TestCase(1.99, false, 0f)]
        [TestCase(2, true, 12f)]
        [TestCase(2.75, true, 4.5f)]
        [TestCase(3.5, true, 2f)]
        [TestCase(3.8, true, 2f)]
        [TestCase(4.1, true, 2f)]
        [TestCase(4.7, true, 4.5f)]
        [TestCase(5.29, true, 11.834f)]
        [TestCase(5.3, false, 0f)]
        public void Evaluate_AnyMoment_IsOnTheWay(double now, bool isVisible, float x)
        {
            CourierPose pose = CourierMath.Evaluate(new DeliveryTrip(3.5, 3.8, 1), now, Route);

            Assert.AreEqual(isVisible, pose.IsVisible);
            Assert.AreEqual(x, pose.Position.X, Tolerance);
        }

        [TestCase(3, -90f)]
        [TestCase(3.8, -90f)]
        [TestCase(4.2, 90f)]
        public void Evaluate_BeforeAndAfterTurning_LooksWhereItRides(double now, float facing)
        {
            float degrees = CourierMath.Evaluate(new DeliveryTrip(3.5, 3.8, 1), now, Route).FacingDegrees;

            Assert.AreEqual(0f, System.Math.Abs(System.Math.IEEERemainder(degrees - facing, 360)), 0.01);
        }

        [Test]
        public void Arc_Middle_IsHigherThanTheLine()
        {
            var from = new Vector3(0f, 1f, 0f);
            var to = new Vector3(2f, 3f, 4f);

            Assert.AreEqual(from, FlightMath.Arc(from, to, 0.3f, 0f));
            Assert.AreEqual(to, FlightMath.Arc(from, to, 0.3f, 1f));
            Assert.Less(Vector3.Distance(new Vector3(1f, 2.3f, 2f), FlightMath.Arc(from, to, 0.3f, 0.5f)), Tolerance);
        }

        private static string SixBoxes() => BoxRig.DoorJson(
            Enumerable.Range(0, 6).Select(slot => (slot, BoxRig.Box(BoxRig.Snack, 6, cost: 4))).ToArray());
    }
}
