using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The kinds of shelves and what they do to the guests: design/gdd/shelf-kinds.md.</summary>
    public class ShelfKindsTests
    {
        private const string IcePack = "pack_ice_box";
        private const string Drink = "good_a";
        private const string Other = "good_b";

        // AC-KIND-03, 04 and 07.
        [Test]
        public void KindOf_BoughtAndLoadedAgain_IsTheBetterShelfForItsGoods()
        {
            ItemCatalog catalog = Catalog(ShelfKind.IceBox);
            var unlocks = new Unlocks(catalog, new JsonUtilityJson(), new FakeLog());
            ShelfKinds kinds = Kinds(catalog, unlocks);
            Assert.AreEqual((ShelfKind.Wood, 0f), (kinds.KindOf(Drink), kinds.MoreChanceOf(Drink)));
            Assert.AreEqual(1, unlocks.ClosedPacks.Count);

            unlocks.OpenOwned(IcePack);

            Assert.AreEqual((ShelfKind.IceBox, 0.5f), (kinds.KindOf(Drink), kinds.MoreChanceOf(Drink)));
            Assert.AreEqual((ShelfKind.Wood, 0f), (kinds.KindOf(Other), kinds.MoreChanceOf(Other)));
            Assert.AreEqual(ShelfKind.Wood, kinds.KindOf(null));
            Assert.AreEqual(0, unlocks.OpenPackCount, "a better shelf is no new pack of goods");

            var again = new Unlocks(catalog, new JsonUtilityJson(), new FakeLog());
            Assert.IsTrue(again.TryRestore(unlocks.Capture(), new LoadReport()));
            Assert.AreEqual(ShelfKind.IceBox, Kinds(catalog, again).KindOf(Drink));
        }

        // AC-KIND-05: each kind does one thing.
        [TestCase(ShelfKind.IceBox, 0.5f, 1f, 0f)]
        [TestCase(ShelfKind.Hanging, 0f, 1.5f, 0f)]
        [TestCase(ShelfKind.CandyJar, 0f, 1f, 0.25f)]
        [TestCase(ShelfKind.Freezer, 0.6f, 1f, 0f)]
        [TestCase(ShelfKind.Bakery, 0f, 1.6f, 0f, 1)]
        [TestCase(ShelfKind.RiceStall, 0.55f, 1f, 0f)]
        [TestCase(ShelfKind.Pantry, 0f, 1f, 0.2f)]
        [TestCase(ShelfKind.Pallet, 0f, 1f, 0f, 0, 1)]
        [TestCase(ShelfKind.Carousel, 0f, 1.4f, 0f, 1)]
        [TestCase(ShelfKind.Market, 0.5f, 1f, 0f, 1)]
        public void Effects_OfEachKind_AreThoseOfTheTable(
            ShelfKind kind, float more, float pull, float counter, int extra = 0, int saving = 0)
        {
            ItemCatalog catalog = Catalog(kind);
            var unlocks = new Unlocks(catalog, new JsonUtilityJson(), new FakeLog());
            unlocks.OpenOwned(IcePack);
            ShelfKinds kinds = Kinds(catalog, unlocks);

            Assert.AreEqual(
                (more, pull, counter), (kinds.MoreChanceOf(Drink), kinds.PullOf(Drink), kinds.CounterChanceOf(Drink)));
            Assert.AreEqual((extra, saving), (kinds.ExtraPriceOf(Drink), kinds.SavingOf(Drink)));
        }

        // AC-KIND-05: a carton of noodles is 6 packs of 3.
        [TestCase(1, 12)]
        [TestCase(9, 6)]
        public void TryOrder_PileOfCartons_CostsLessButNeverNothing(int saving, int cost)
        {
            var rig = new BoxRig(
                money: cost, kinds: new FakeShelfKinds { Saving = saving }.Set(BoxRig.Noodle, ShelfKind.Pallet));

            Assert.AreEqual((cost, 36), (rig.Ordering.BoxCostOf(BoxRig.Noodle), rig.Ordering.BoxCostOf(BoxRig.Soda)));
            Assert.AreEqual(0, rig.Ordering.BoxCostOf("good_nothing"));
            Assert.AreEqual(OrderResult.Ok, rig.Ordering.TryOrder(BoxRig.Noodle));
            Assert.AreEqual(0, rig.Wallet.Balance);
        }

        // AC-KIND-05.
        [TestCase(ShelfKind.Wood, 0)]
        [TestCase(ShelfKind.Bakery, 1)]
        public void Pay_GoodsOfTheShowCase_BringMore(ShelfKind kind, int extra)
        {
            var rig = new CustomerRig(kinds: new FakeShelfKinds().Set(BoxRig.Noodle, kind));
            int total = 0;
            rig.Checkout.Paid += e => total = e.Total;
            int before = rig.Wallet.Balance;

            rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => rig.Customers.TryGetReady(out _));
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Until(() => total > 0);

            Assert.AreEqual(5 + extra, total);
            Assert.AreEqual(before + total, rig.Wallet.Balance);
        }

        // AC-KIND-08.
        [Test]
        public void KindOf_Asked_AllocatesNothing()
        {
            ItemCatalog catalog = Catalog(ShelfKind.IceBox);
            var unlocks = new Unlocks(catalog, new JsonUtilityJson(), new FakeLog());
            unlocks.OpenOwned(IcePack);
            ShelfKinds kinds = Kinds(catalog, unlocks);
            TestDelegate ask = () => kinds.MoreChanceOf(Drink);
            ask();

            Assert.That(ask, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Build_ShelfPackWithoutKnownGoods_IsAnError()
        {
            var problems = new List<DataProblem>();
            Build(ShelfKind.IceBox, problems, "good_nothing");

            Assert.IsTrue(problems.Any(p => p.Message.Contains("good_nothing")));
        }

        // AC-KIND-05: the ice box adds one unit, and only one.
        [TestCase(0.4f, 2)]
        [TestCase(0.6f, 1)]
        public void Take_FromTheIceBox_AddsOneUnitByChance(float roll, int expected)
        {
            var rig = new CustomerRig(kinds: new FakeShelfKinds().Set(BoxRig.Soda, ShelfKind.IceBox));
            rig.Random.Value = roll;

            CustomerInfo guest = rig.Spawn(1, CustomerRig.Soda);
            rig.Until(() => rig.Customers.TryGetReady(out _));

            Assert.AreEqual(expected, guest.Hand.Count);
        }

        // AC-KIND-06.
        [Test]
        public void Take_HandsAreFull_TheIceBoxAddsNothing()
        {
            var rig = new CustomerRig(kinds: new FakeShelfKinds { More = 1f }.Set(BoxRig.Soda, ShelfKind.IceBox));
            rig.Random.Value = 0.1f;

            CustomerInfo guest = rig.Spawn(3, CustomerRig.Soda);
            rig.Until(() => rig.Customers.TryGetReady(out _));

            Assert.AreEqual(3, guest.Hand.Count);
        }

        // AC-KIND-05: with a pull of 3, half of the guests of four shelves come here.
        [TestCase(0.32f, CustomerRig.Soda)]
        [TestCase(0.35f, CustomerRig.Snack)]
        [TestCase(0.82f, CustomerRig.Snack)]
        [TestCase(0.85f, CustomerRig.Candy)]
        public void Spawn_HangingGoods_PullMoreGuests(float roll, int expected)
        {
            var rig = new CustomerRig(kinds: new FakeShelfKinds().Set(BoxRig.Snack, ShelfKind.Hanging));
            rig.Random.Value = roll;

            CustomerInfo guest = rig.Spawn(1);
            rig.Until(() => guest.Hand.Count == 1);

            Assert.AreEqual(rig.Shelves.All[expected].GoodId, guest.Hand[0].GoodId);
        }

        // AC-KIND-05: the jars at the counter sell what is on the shelf of the sweets.
        [TestCase(0.2f, 12, 2)]
        [TestCase(0.3f, 12, 1)]
        [TestCase(0.2f, 0, 1)]
        public void Pay_CandyJarAtTheCounter_AddsASweetByChance(float roll, int sweets, int expected)
        {
            var rig = new CustomerRig(kinds: new FakeShelfKinds().Set(BoxRig.Candy, ShelfKind.CandyJar));
            rig.SetStock(CustomerRig.Candy, sweets);
            rig.Random.Value = roll;
            int shrugs = 0;
            rig.Customers.Shrugged += _ => shrugs++;

            CustomerInfo guest = rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => rig.Customers.TryGetReady(out _));

            Assert.AreEqual((expected, 0), (guest.Hand.Count, shrugs));
            Assert.AreEqual(sweets - (expected - 1), rig.Shelves.All[CustomerRig.Candy].OnShelf);
        }

        private static ShelfKinds Kinds(ItemCatalog catalog, Unlocks unlocks) =>
            new ShelfKinds(catalog, unlocks, new FakeTuned<ShelfTuning>(new ShelfTuning(18, 6, 3, 3)));

        private static ItemCatalog Catalog(ShelfKind kind)
        {
            var problems = new List<DataProblem>();
            ItemCatalog catalog = Build(kind, problems, Drink);
            Assert.IsEmpty(problems.Where(p => p.Source.Contains(IcePack)).Select(p => p.Message));
            return catalog;
        }

        private static ItemCatalog Build(ShelfKind kind, List<DataProblem> problems, string shelfGood)
        {
            GoodSource[] goods = new[] { Drink, Other, "good_c", "good_d" }.Select(CatalogSamples.Good).ToArray();
            var pack = new PackSource
            {
                Id = IcePack, ShortName = "Thùng đá", Price = 250, Level = 4, Kind = kind, ShelfGoods = new[] { shelfGood },
            };
            return CatalogRules.Build(goods, new DecorSource[0], new[] { pack }, problems);
        }
    }
}
