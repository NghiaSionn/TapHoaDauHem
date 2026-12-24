using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Customers story 003: hearts for new decor, and ways around decor.</summary>
    public class CustomerHeartsTests
    {
        private const float Tolerance = 0.001f;

        // AC-CUS-13. The lamp stands beside the way from the door to the noodles.
        [Test]
        public void Tick_WalksPastNewDecor_StopsAndAHeartRises()
        {
            var rig = new CustomerRig();
            int lamp = rig.Layout.Put(LayoutRig.Lamp, 11, 5);
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);

            rig.Until(() => HeartsOf(rig, lamp) < 10);
            double from = rig.Clock.GameTime;
            Vector2 place = customer.Position;
            Assert.AreEqual(9, HeartsOf(rig, lamp));
            Assert.Less(Vector2.Distance(place, MiddleOf(11, 5)), 1.5f);
            Assert.IsEmpty(rig.Take("heart"));
            Assert.AreEqual(CustomerInfo.Never, customer.HeartShownAt);

            rig.Run(0.55);
            Assert.AreEqual(place, customer.Position);
            Assert.IsFalse(customer.IsMoving);
            Assert.AreEqual(
                FloorMath.ToDegrees(MiddleOf(11, 5) - place), customer.FacingDegrees, 0.1f, "Looks at the lamp");
            rig.Tick();

            Assert.AreEqual(0.6, rig.Clock.GameTime - from, Tolerance);
            StringAssert.StartsWith($"heart {customer.Id} for {lamp} ", rig.Take("heart").Single());
            Assert.AreEqual(rig.Clock.GameTime, customer.HeartShownAt);
            Assert.AreNotEqual(place, customer.Position);

            // AC-CUS-15: only one heart in a visit.
            rig.Layout.Put(LayoutRig.Lamp, 8, 5);
            rig.Until(() => rig.Customers.TryGetReady(out _));
            Assert.IsEmpty(rig.Take("heart"));
        }

        // AC-CUS-14: an old piece gets no heart, and a new one only after a real move.
        [Test]
        public void Tick_OldDecor_GetsNoHeartUntilItMovesTwoCells()
        {
            var rig = new CustomerRig();
            int stool = rig.Layout.Put(LayoutRig.Stool, 11, 5);
            for (int i = 0; i < 10; i++) rig.Layout.Layout.SpendHeart(stool);
            rig.SpawnBuyer();
            Assert.IsEmpty(rig.Take("heart"));

            rig.Decorate(() => rig.Layout.Layout.Move(stool, new Cell(10, 5), Facing.Deg0));
            rig.SpawnBuyer();
            Assert.IsEmpty(rig.Take("heart"));

            rig.Decorate(() => rig.Layout.Layout.Move(stool, new Cell(8, 4), Facing.Deg0));
            rig.SpawnBuyer();
            Assert.AreEqual(1, rig.Take("heart").Length);
            Assert.AreEqual(9, HeartsOf(rig, stool));
        }

        // AC-CUS-25
        [Test]
        public void Tick_TwoNewPieces_TheNearerOneGetsTheHeart([Values] bool isNearFirst)
        {
            var rig = new CustomerRig();
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => customer.Position.X < 3f);
            Cell here = rig.Layout.Layout.WorldToCell(customer.Position);
            int far = 0, near = 0;

            rig.Decorate(() =>
            {
                if (isNearFirst) near = rig.Layout.Put(LayoutRig.Mat, here.X, here.Z);
                far = rig.Layout.Put(LayoutRig.Mat, here.X, here.Z - 1);
                if (!isNearFirst) near = rig.Layout.Put(LayoutRig.Mat, here.X, here.Z);
            });
            rig.Tick();

            Assert.AreEqual((10, 9), (HeartsOf(rig, far), HeartsOf(rig, near)));
        }

        // AC-CUS-26: the customer already stands in the queue when the piece comes.
        [Test]
        public void Tick_StandsInTheQueue_NoHeart()
        {
            var rig = new CustomerRig();
            rig.SpawnBuyer();
            int lamp = 0;

            rig.Decorate(() => lamp = rig.Layout.Put(LayoutRig.Lamp, 3, 4));
            rig.Run(10);

            Assert.AreEqual(10, HeartsOf(rig, lamp));
            Assert.IsEmpty(rig.Take("heart"));
        }

        // Moving up is part of waiting, so nobody stops there and the queue does not get slower.
        [Test]
        public void Tick_MovesUpInTheQueue_NoHeart()
        {
            var rig = new CustomerRig();
            CustomerInfo first = rig.SpawnBuyer();
            CustomerInfo second = rig.SpawnBuyer();
            int lamp = 0;
            rig.Decorate(() => lamp = rig.Layout.Put(LayoutRig.Lamp, 3, 4));
            double from = rig.Clock.GameTime;

            rig.Customers.CompletePayment(first.Id);
            rig.Until(() => rig.Customers.TryGetReady(out ReadyCustomer ready) && ready.CustomerId == second.Id);

            Assert.Less(rig.Clock.GameTime - from, 0.7);
            Assert.AreEqual(CustomerInfo.Never, second.HeartShownAt);
        }

        // With two hearts in a visit the second one is for another piece.
        [Test]
        public void Tick_TwoHeartsInAVisit_NeverTheSamePieceTwice()
        {
            var rig = new CustomerRig();
            int lamp = rig.Layout.Put(LayoutRig.Lamp, 11, 5);
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);
            rig.Tuning.Value = CustomerRig.Numbers(maxCustomers: 0, heartsPerVisit: 2);

            rig.Until(() => customer.Hand.Count == 1);

            Assert.AreEqual(9, HeartsOf(rig, lamp));
            Assert.AreEqual(1, rig.Take("heart").Length);
        }

        // AC-CUS-13b and 29: whatever is done to the piece, the look ends without a heart, and the heart is spent.
        [TestCase("stow")]
        [TestCase("move")]
        [TestCase("rotate")]
        public void Decorate_ThePieceSomeoneLooksAt_EndsTheLook(string change)
        {
            var rig = new CustomerRig();
            int lamp = rig.Layout.Put(LayoutRig.Lamp, 11, 5);
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => HeartsOf(rig, lamp) == 9);
            rig.Run(0.2);
            Vector2 place = customer.Position;

            rig.Decorate(() =>
            {
                ShopLayout layout = rig.Layout.Layout;
                LayoutResult result = change == "stow" ? layout.Stow(lamp)
                    : change == "move" ? layout.Move(lamp, new Cell(10, 5), Facing.Deg0)
                    : layout.Rotate(lamp);
                Assert.IsTrue(result.Ok);
            });
            Assert.AreEqual(place, customer.Position);
            rig.Tick();

            Assert.AreNotEqual(place, customer.Position);
            rig.Run(5);
            Assert.IsEmpty(rig.Take("heart"));
            Assert.AreEqual(CustomerInfo.Never, customer.HeartShownAt);
            if (change != "stow") Assert.AreEqual(9, HeartsOf(rig, lamp));
        }

        // AC-CUS-29, second half: another piece was moved, so the rest of the 0.6 seconds goes on.
        [Test]
        public void Decorate_AnotherPiece_TheLookGoesOn()
        {
            var rig = new CustomerRig();
            int lamp = rig.Layout.Put(LayoutRig.Lamp, 11, 5);
            rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => HeartsOf(rig, lamp) == 9);
            double from = rig.Clock.GameTime;
            rig.Run(0.2);

            rig.Decorate(() => rig.Layout.Put(LayoutRig.Stool, 0, 4));
            rig.Until(() => rig.All[0].HeartShownAt > 0);

            Assert.AreEqual(0.6, rig.Clock.GameTime - from, Tolerance);
            Assert.AreEqual(1, rig.Take("heart").Length);
        }

        // Core rule 10: the rest of the way is found again after decorating.
        [Test]
        public void Decorate_SomethingOnTheWay_TheCustomerGoesAround()
        {
            var rig = new CustomerRig();
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => customer.Position.X < 3f);
            rig.Tuning.Value = CustomerRig.Numbers(maxCustomers: 0, heartsPerVisit: 0);
            Cell ahead = rig.Layout.Layout.WorldToCell(customer.Position + new Vector2(-1.5f, 0.3f));

            rig.Decorate(() => rig.Layout.Put(LayoutRig.Stool, ahead.X, ahead.Z));
            bool wentThrough = false;
            rig.Until(() =>
            {
                wentThrough |= rig.Layout.Layout.WorldToCell(customer.Position).Equals(ahead);
                return customer.Hand.Count == 1;
            });

            Assert.IsFalse(wentThrough);
        }

        // Core rule 7: someone who strolls stands beside a piece of decor.
        [Test]
        public void Stroll_ShopWithDecor_StandsNextToIt()
        {
            var rig = new CustomerRig();
            int lamp = rig.Layout.Put(LayoutRig.Lamp, 7, 1);
            for (int i = 0; i < 10; i++) rig.Layout.Layout.SpendHeart(lamp);
            for (int i = 0; i < 4; i++) rig.SpawnBuyer();

            CustomerInfo stroller = rig.SpawnBuyer();

            Assert.Less(Vector2.Distance(stroller.Position, MiddleOf(7, 1)), 1.5f);
            Assert.IsFalse(
                rig.Layout.Layout.HasStandingDecor(rig.Layout.Layout.WorldToCell(stroller.Position)), "Not on top of it");
            float facing = stroller.FacingDegrees;
            rig.Run(1);
            Assert.AreNotEqual(facing, stroller.FacingDegrees, "Looks around");
        }

        // The middle counts for all cells of a piece, also after turning it.
        [TestCase(Facing.Deg0, 0f, 0.375f)]
        [TestCase(Facing.Deg90, 0.375f, 0f)]
        public void Tick_LargePiece_IsMeasuredFromItsMiddle(Facing facing, float x, float z)
        {
            var rig = new CustomerRig();
            int bench = rig.Layout.Put(LayoutRig.Bench, 7, 5, facing);
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);

            rig.Until(() => HeartsOf(rig, bench) < 10);
            rig.Run(0.55);

            Vector2 middle = MiddleOf(7, 5) + new Vector2(x, z);
            Assert.AreEqual(FloorMath.ToDegrees(middle - customer.Position), customer.FacingDegrees, 0.1f);
        }

        private static int HeartsOf(CustomerRig rig, int id) =>
            rig.Layout.Layout.Placed.Where(piece => piece.Id == id).Select(piece => piece.HeartsLeft).DefaultIfEmpty(-1)
                .Single();

        private static Vector2 MiddleOf(int x, int z) => new Vector2(-4f + (x + 0.5f) * 0.75f, -3.5f + (z + 0.5f) * 0.75f);
    }
}
