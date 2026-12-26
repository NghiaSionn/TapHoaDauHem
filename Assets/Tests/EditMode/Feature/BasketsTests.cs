using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Guests with a shopping basket. AC-BAS-01 to 05.</summary>
    public class BasketsTests
    {
        private const float Chance = 0.6f, TakeTime = 0.5f;
        private const int ExtraWants = 3, Room = 6, BareHands = 3;

        private readonly ScriptedRandom _luck = new ScriptedRandom();
        private CustomerRig _rig;
        private Baskets _baskets;

        [SetUp]
        public void SetUp()
        {
            _luck.Value = 0f;
            _luck.Picks.Clear();
            Begin(4);
        }

        // AC-BAS-02
        [Test]
        public void Enter_FreeBasket_TakesItFirstAndBuysMore()
        {
            _rig.Layout.Put(LayoutRig.Stool, 9, 5);
            _luck.Picks.Enqueue(ExtraWants);
            CustomerInfo guest = Spawn(2);

            _rig.Until(() => guest.HasBasket);
            Assert.AreEqual((0, 1), (guest.Hand.Count, _baskets.UsedCount));
            int most = MostInHand(guest);

            Assert.AreEqual(2 + ExtraWants, most);
        }

        // AC-BAS-03
        [Test]
        public void Shop_WantsTheMost_NeverMoreThanTheBasketHolds()
        {
            _rig.Layout.Put(LayoutRig.Stool, 9, 5);
            _luck.Picks.Enqueue(ExtraWants);

            Assert.AreEqual(Room, MostInHand(Spawn(BareHands)));
        }

        // AC-BAS-01
        [TestCase(0f, false)]
        [TestCase(Chance, true)]
        public void Enter_NoStackOrNoLuck_BuysWithBareHands(float luck, bool hasStack)
        {
            _luck.Value = luck;
            if (hasStack) _rig.Layout.Put(LayoutRig.Stool, 9, 5);
            CustomerInfo guest = Spawn(BareHands);
            bool hadBasket = false;

            int most = MostInHand(guest, () => hadBasket |= guest.HasBasket);

            Assert.AreEqual((BareHands, false, 0), (most, hadBasket, _baskets.UsedCount));
        }

        // AC-BAS-04
        [Test]
        public void Enter_OneBasket_TheNextGuestGetsItAfterThePayment()
        {
            Begin(1);
            _rig.Shopkeeper.Position = CustomerRig.Away;
            _rig.Layout.Put(LayoutRig.Stool, 9, 5);
            _luck.Picks.Enqueue(1);
            _luck.Picks.Enqueue(1);
            CustomerInfo first = _rig.Spawn(1, CustomerRig.Noodle, CustomerRig.Noodle);
            _rig.Until(() => first.Hand.Count == 2);
            CustomerInfo second = _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => second.Hand.Count > 0);
            Assert.AreEqual((false, 1), (second.HasBasket, _baskets.UsedCount));

            _rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            _rig.Until(() => first.BagCount > 0 && !first.HasBasket);
            Assert.AreEqual(0, _baskets.UsedCount);
            CustomerInfo third = _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => third.HasBasket);
        }

        // AC-BAS-05
        [TestCase(false)]
        [TestCase(true)]
        public void Decorate_StackIsPutAway_TheGuestGoesOnWithoutABasket(bool isAtTheStack)
        {
            int id = _rig.Layout.Put(LayoutRig.Stool, 9, 5);
            CustomerInfo guest = Spawn(1);
            _rig.Until(() => _baskets.UsedCount == 1 && guest.IsMoving != isAtTheStack);

            _rig.Decorate(() => _rig.Layout.Layout.Stow(id));

            Assert.AreEqual(0, _baskets.UsedCount);
            Assert.AreEqual(1, MostInHand(guest));
            Assert.IsFalse(guest.HasBasket);
        }

        [Test]
        public void Shop_EveryShelfIsEmpty_TheBasketStaysInTheShop()
        {
            _rig.Layout.Put(LayoutRig.Stool, 9, 5);
            for (int i = 0; i < _rig.Shelves.All.Count; i++) _rig.SetStock(i, 0);
            CustomerInfo guest = _rig.Spawn(1, 0, 0);

            _rig.Until(() => guest.HasBasket);
            _rig.Until(() => guest.Act == CustomerAct.Wave);

            Assert.AreEqual((false, 0), (guest.HasBasket, _baskets.UsedCount));
        }

        [Test]
        public void Check_WrongNumbers_AreReported()
        {
            var problems = new List<DataProblem>();

            BasketTuning.Check(new BasketTuning("", 0, 2f, -1f, 0, 9), "baskets", problems);

            Assert.AreEqual(6, problems.Count);
        }

        private void Begin(int perStack)
        {
            _rig = new CustomerRig(isAtCounter: true);
            _baskets = new Baskets(
                _rig.Layout.Layout, LayoutRig.Catalog(),
                new GridPathfinder(_rig.Layout.Layout, _rig.Layout.Tuning, _rig.Log), _luck,
                new FakeTuned<BasketTuning>(
                    new BasketTuning(LayoutRig.Stool, perStack, Chance, TakeTime, ExtraWants, Room)));
            _rig.Customers.LetCarry(_baskets);
        }

        private CustomerInfo Spawn(int wants) =>
            _rig.Spawn(wants, Enumerable.Repeat(CustomerRig.Noodle, Room).ToArray());

        // Until the guest is gone.
        private int MostInHand(CustomerInfo guest, System.Action look = null)
        {
            int id = guest.Id, most = 0;
            _rig.Until(() =>
            {
                _rig.Restock();
                look?.Invoke();
                most = System.Math.Max(most, guest.Hand.Count);
                return _rig.All.All(one => one.Id != id);
            });
            return most;
        }
    }
}
