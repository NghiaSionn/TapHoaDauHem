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
    /// <summary>
    /// Why decor and the time of the day matter: tips, design/gdd/checkout.md, and busy goods, design/gdd/customers.md.
    /// </summary>
    public class ShopCharmTests
    {
        private readonly ScriptedRandom _random = new ScriptedRandom();
        private readonly FakeTuned<CheckoutTuning> _tuning =
            new FakeTuned<CheckoutTuning>(new CheckoutTuning(0.2f, 0.15f, 1.5f, 4, 20, 0.3f));

        [SetUp]
        public void SetUp() => _random.Value = 0f;

        // AC-TIP-01.
        [Test]
        public void Count_DecorOnTheFloor_CountsEachKindOnce()
        {
            var rig = new LayoutRig();
            var charm = new ShopCharm(rig.Layout, LayoutRig.Catalog(), _random, _tuning);
            Assert.AreEqual(0, charm.Count());

            rig.Put(LayoutRig.Stool, 5, 5);
            rig.Put(LayoutRig.Stool, 6, 5);
            rig.Put(LayoutRig.Lamp, 7, 5);
            rig.Layout.AddToTray(LayoutRig.Mat, 30);

            Assert.AreEqual(2, charm.Count());
        }

        [Test]
        public void Count_Toys_CountMoreWhenTheyAreRare()
        {
            ItemCatalog toys = GiftMachineTests.Toys(1, 1, 1);
            var layout = new ShopLayout(
                new[] { MapSamples.Build(MapSamples.Tier1()) }, toys, new FakeTuned<SharedTuning>(LayoutRig.Numbers()),
                new Game.App.JsonUtilityJson(), new FakeLog());
            layout.SetNewGame();
            int x = 5;
            foreach (DecorDef toy in toys.Prizes)
            {
                layout.AddToTray(toy.Id, 0);
                Assert.IsTrue(layout.PlaceFromTray(0, new Cell(x++, 5), Facing.Deg0).Ok);
            }

            Assert.AreEqual(1 + 2 + 4, new ShopCharm(layout, toys, _random, _tuning).Count());
        }

        // AC-TIP-02.
        [TestCase(0, 0f)]
        [TestCase(5, 0.2f)]
        [TestCase(20, 0.5f)]
        [TestCase(60, 0.75f)]
        public void ChanceAt_Points_GrowsMoreAndMoreSlowly(int points, float expected) =>
            Assert.AreEqual(expected, Charm(1).ChanceAt(points), 0.0001f);

        // AC-TIP-03.
        [TestCase(0f, 15, 5)]
        [TestCase(0f, 1, 1)]
        [TestCase(0f, 0, 0)]
        [TestCase(0.99f, 15, 0)]
        public void TipFor_Total_IsAThirdOfItOrNothing(float roll, int total, int expected)
        {
            _random.Value = roll;

            Assert.AreEqual(expected, Charm(3).TipFor(total));
        }

        [Test]
        public void TipFor_EmptyShop_IsNothing() => Assert.AreEqual(0, Charm(0).TipFor(100));

        // AC-TIP-04.
        [Test]
        public void Pay_GuestLikesTheShop_AddsTheTipWithItsOwnReason()
        {
            var rig = new CustomerRig(makeCharm: shop =>
            {
                shop.Layout.Put(LayoutRig.Stool, 9, 5);
                return new ShopCharm(shop.Layout.Layout, LayoutRig.Catalog(), _random, _tuning);
            });
            var changes = new List<(int, MoneyReason)>();
            int tip = 0;
            rig.Wallet.BalanceChanged += change => changes.Add((change.Delta, change.Reason));
            rig.Checkout.Paid += paid => tip = paid.Tip;
            rig.SpawnBuyer(CustomerRig.Soda);
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;

            rig.Until(() => changes.Count > 0);

            CollectionAssert.AreEqual(new[] { (10, MoneyReason.Sale), (3, MoneyReason.Tip) }, changes);
            Assert.AreEqual(3, tip);
        }

        // AC-BUSY-01: in the morning noodles pull like three shelves, at noon like one.
        [TestCase(0, 0.49f, CustomerRig.Noodle)]
        [TestCase(0, 0.51f, CustomerRig.Soda)]
        [TestCase(100, 0.26f, CustomerRig.Soda)]
        public void Spawn_BusyGoods_PullMoreGuests(double timeOfDay, float roll, int expected)
        {
            var rig = new CustomerRig(timeOfDay: timeOfDay, wanted: BoxRig.CreateCatalog(BoxRig.Noodle, new DecorSource[0]));
            rig.Random.Value = roll;

            // On a plain day the scripted pick decides.
            CustomerInfo guest = timeOfDay == 0 ? rig.Spawn(1) : rig.Spawn(1, CustomerRig.Soda);
            rig.Until(() => guest.Hand.Count == 1);

            Assert.AreEqual(rig.Shelves.All[expected].GoodId, guest.Hand[0].GoodId);
        }

        // AC-BUSY-02.
        [Test]
        public void Take_BusyGoods_TheGuestFillsTheHands()
        {
            var rig = new CustomerRig(wanted: BoxRig.CreateCatalog(BoxRig.Noodle, new DecorSource[0]));
            rig.Random.Value = 0.1f;

            CustomerInfo guest = rig.Spawn(1);
            rig.Until(() => rig.Customers.TryGetReady(out _));

            Assert.AreEqual(3, guest.Hand.Count);
            Assert.IsTrue(guest.Hand.All(ticket => ticket.GoodId == BoxRig.Noodle));
        }

        // AC-BUSY-02: the extra units never lead a guest to an empty shelf.
        [Test]
        public void Take_LastBusyUnit_TheGuestGoesToPayWithoutAShrug()
        {
            var rig = new CustomerRig(wanted: BoxRig.CreateCatalog(BoxRig.Noodle, new DecorSource[0]));
            rig.SetStock(CustomerRig.Noodle, 1);
            rig.Random.Value = 0.1f;
            int shrugs = 0;
            rig.Customers.Shrugged += _ => shrugs++;

            CustomerInfo guest = rig.Spawn(1);
            rig.Until(() => rig.Customers.TryGetReady(out _));

            Assert.AreEqual(1, guest.Hand.Count);
            Assert.AreEqual(0, shrugs);
        }

        private ShopCharm Charm(int pieces)
        {
            var rig = new LayoutRig();
            string[] kinds = { LayoutRig.Stool, LayoutRig.Lamp, LayoutRig.Mat };
            for (int i = 0; i < pieces; i++) rig.Put(kinds[i], 5 + i, 5);
            return new ShopCharm(rig.Layout, LayoutRig.Catalog(), _random, _tuning);
        }
    }
}
