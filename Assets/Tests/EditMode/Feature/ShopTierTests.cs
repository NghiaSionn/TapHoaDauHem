using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Presentation;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The bigger shop: design/gdd/shop-tier.md.</summary>
    public class ShopTierTests
    {
        private const int Price = 600;

        // AC-TIER-01
        [TestCase(1, 5000, 100, "PacksMissing", TierResult.PacksMissing)]
        [TestCase(2, 599, 100, "NotEnoughMoney", TierResult.NotEnoughMoney)]
        [TestCase(2, 600, 0, "WouldStrand", TierResult.WouldStrand)]
        public void Tap_TierCellThatCannotBeBought_SaysWhyAndTakesNothing(
            int packs, int money, int stock, string reason, TierResult result)
        {
            PanelRig rig = CreateRig(packs, money, stock);

            rig.Tap(PanelTab.Goods, ComputerPanel.TierCellId);

            Assert.AreEqual("rejected shop_tier " + reason, rig.TakeEvents());
            Assert.AreEqual(result, rig.Panel.GetTier().Result);
            Assert.AreEqual(packs, rig.Panel.GetTier().PacksOpen);
            Assert.AreEqual(money, rig.Wallet.Balance);
            Assert.IsTrue(rig.Panel.HasTier);
            Assert.AreEqual(0f, rig.Tiers.CoverAmount);
        }

        // AC-TIER-02
        [Test]
        public void Tap_TierCellTwice_PaysOnceClosesThePanelAndCoversTheScreen()
        {
            PanelRig rig = CreateRig(packs: 2, money: 1500, stock: 100);
            int covered = 0;
            rig.Tiers.Covered += () => covered++;

            rig.Tap(PanelTab.Goods, ComputerPanel.TierCellId);
            rig.Tap(PanelTab.Goods, ComputerPanel.TierCellId);

            Assert.AreEqual(1500 - Price, rig.Wallet.Balance);
            Assert.AreEqual(TierResult.AlreadyBig, rig.Tiers.TryRaise());
            StringAssert.StartsWith("pressed shop_tier, closed Goods", rig.TakeEvents());
            Assert.IsFalse(rig.Panel.HasTier);

            rig.Time.RealTime += 0.3;
            rig.Tiers.Tick();
            Assert.AreEqual(0.5f, rig.Tiers.CoverAmount, 0.001f);
            Assert.AreEqual(0, covered);
            for (int i = 0; i < 3; i++)
            {
                rig.Time.RealTime += 0.31;
                rig.Tiers.Tick();
            }

            Assert.AreEqual(1f, rig.Tiers.CoverAmount);
            Assert.AreEqual(1, covered);
        }

        // AC-TIER-03 and AC-TIER-05: the next start, with the old layout and the paid shop.
        [Test]
        public void MoveIn_PaidAndStillSmall_KeepsEveryPieceInItsPlaceAndUncovers()
        {
            PanelRig rig = CreateRig(packs: 2, money: 1500, stock: 100);
            Place(rig, PanelRig.Stool, new Cell(1, 5));
            Place(rig, PanelRig.Rug, new Cell(4, 4));
            rig.Layout.AddToTray(PanelRig.Lantern, 150);
            Vector2[] before = rig.Layout.Placed.Select(piece => rig.Layout.CellCenter(piece.Origin)).ToArray();
            int[] ids = rig.Layout.Placed.Select(piece => piece.Id).ToArray();
            Assert.AreEqual(TierResult.Ok, rig.Tiers.TryRaise());
            TierShop next = Restart(rig);

            next.MoveIn();

            Assert.AreEqual("map_tier2", rig.Layout.MapId);
            Assert.AreEqual(22, rig.Layout.Width);
            CollectionAssert.AreEqual(ids, rig.Layout.Placed.Select(piece => piece.Id));
            CollectionAssert.AreEqual(before, rig.Layout.Placed.Select(piece => rig.Layout.CellCenter(piece.Origin)));
            Assert.AreEqual(PanelRig.Lantern, rig.Layout.Tray.Single().DecorId);
            Assert.IsTrue(next.HasMovedIn);
            Assert.AreEqual(0, next.StowedCount);

            Assert.AreEqual(1f, next.CoverAmount);
            next.Tick();
            Assert.AreEqual(1f, next.CoverAmount);
            rig.Time.RealTime += 0.7;
            next.Tick();
            Assert.AreEqual(0f, next.CoverAmount);

            // The start after that one has nothing to do.
            TierShop later = Restart(rig);
            later.MoveIn();
            Assert.IsFalse(later.HasMovedIn);
            Assert.AreEqual(0f, later.CoverAmount);
        }

        [Test]
        public void MoveIn_NothingPaid_StaysSmall()
        {
            PanelRig rig = CreateRig(packs: 2, money: 1500, stock: 100);

            rig.Tiers.MoveIn();

            Assert.AreEqual("map_tier1", rig.Layout.MapId);
            Assert.IsFalse(rig.Tiers.HasMovedIn);
        }

        // Shop layout, core rule 9: what has no place any more goes to the tray with its price.
        [Test]
        public void TryChangeMap_PlaceIsGone_PutsThePieceIntoTheTray()
        {
            ShopMapSource big = MapSamples.Tier2();
            big.Rows[3] = big.Rows[3].Remove(7, 1).Insert(7, "X");
            var log = new FakeLog();
            ShopLayout layout = Make();
            layout.SetNewGame();
            layout.AddToTray(Layout.LayoutRig.Stool, 60);
            layout.PlaceFromTray(0, new Cell(1, 5), Facing.Deg0);
            layout.AddToTray(Layout.LayoutRig.Stool, 61);
            layout.PlaceFromTray(0, new Cell(2, 5), Facing.Deg90);
            var changes = new List<MapChangedInfo>();
            layout.MapChanged += changes.Add;

            Assert.IsFalse(layout.TryChangeMap("map_tier1"));
            Assert.IsTrue(layout.TryChangeMap("map_tier2"));

            Assert.AreEqual((Layout.LayoutRig.Stool, 60), (layout.Tray.Single().DecorId, layout.Tray.Single().PricePaid));
            PlacedDecor kept = layout.Placed.Single();
            Assert.AreEqual((new Cell(8, 5), Facing.Deg90, 61), (kept.Origin, kept.Facing, kept.PricePaid));
            Assert.AreEqual(("map_tier2", 1, 1), (changes.Single().MapId, changes[0].Stowed.Count, changes[0].TrayCount));

            ShopLayout loaded = Make();
            Assert.IsTrue(loaded.TryRestore(layout.Capture(), new LoadReport()));
            Assert.AreEqual("map_tier2", loaded.MapId);
            Assert.AreEqual(new Cell(8, 5), loaded.Placed.Single().Origin);

            ShopLayout Make() => new ShopLayout(
                new[] { MapSamples.Build(MapSamples.Tier1()), MapSamples.Build(big) }, Layout.LayoutRig.Catalog(),
                new FakeTuned<SharedTuning>(Layout.LayoutRig.Numbers()), new TapHoa.Game.App.JsonUtilityJson(), log);
        }

        // AC-TIER-04
        [Test]
        public void Shelves_BigShop_AreSixWithSixOpenGoods()
        {
            PanelRig rig = CreateRig(packs: 2, money: 1500, stock: 100);
            var size = new ShopSize(rig.Wallet, rig.Layout, rig.Unlocks, 4, 6, rig.TierNumbers);
            Shelves small = CreateShelves(rig, size);
            small.SetNewGame();
            Assert.AreEqual(4, small.All.Count);
            string saved = small.Capture();
            Assert.AreEqual(TierResult.Ok, rig.Tiers.TryRaise());

            Shelves big = CreateShelves(rig, size);
            Assert.IsTrue(big.TryRestore(saved, new LoadReport()));

            Assert.AreEqual(6, big.All.Count);
            CollectionAssert.AllItemsAreUnique(big.All.Select(shelf => shelf.GoodId));
            Assert.IsTrue(big.All.All(shelf => rig.Unlocks.OpenGoods.Any(good => good.Id == shelf.GoodId)));
            CollectionAssert.AreEqual(new[] { 3, 3, 3, 3, 0, 0 }, big.All.Select(shelf => shelf.OnShelf));
            Assert.IsTrue(big.TryRestore(big.Capture(), new LoadReport()));
            Assert.AreEqual(6, big.All.Count);
        }

        // The usual goods of the new shelves are in packs that this player never opened.
        [Test]
        public void Shelves_UsualGoodsAreClosed_SellSomethingThatIsOpen()
        {
            PanelRig rig = CreateRig(packs: 2, money: 1500, stock: 100);
            Assert.AreEqual(TierResult.Ok, rig.Tiers.TryRaise());
            var size = new ShopSize(rig.Wallet, rig.Layout, rig.Unlocks, 4, 6, rig.TierNumbers);
            string[] goods = { PanelRig.Noodle, PanelRig.Candy, "good_soda", "good_snack", "good_gone", PanelRig.Noodle };

            Shelves shelves = CreateShelves(rig, size, goods);
            shelves.TryRestore("{\"v\":1,\"lots\":[]}", new LoadReport());

            CollectionAssert.AreEquivalent(
                new[] { PanelRig.Noodle, PanelRig.Candy, "good_soda", "good_snack", PanelRig.Coffee, "good_seed" },
                shelves.All.Select(shelf => shelf.GoodId));
        }

        // AC-TIER-07
        [TestCase(1f, 10)]
        [TestCase(2f, 20)]
        public void Customers_BigShop_ComeMoreOften(float factor, int expected)
        {
            var rig = new CustomerRig(
                tuning: CustomerRig.Numbers(gapMin: 10f, gapMax: 10f, maxCustomers: 1000, firstSpawn: 1f, nightFactor: 1f),
                arrivals: new ScriptedRandom(), size: new FixedSize(factor));
            int lastId = 0;
            for (int i = 0; i < 1000; i++)
            {
                rig.Tick(0.1f);
                foreach (CustomerInfo customer in rig.Customers.All) lastId = Math.Max(lastId, customer.Id);
            }

            Assert.AreEqual(expected, lastId, 1);
        }

        [TestCase(0, 2, 1.25f, 0.6f, 1, 0)]
        [TestCase(600, 2, 0.5f, 0.6f, 1, 0)]
        [TestCase(600, 2, 1.25f, 0f, 1, 0)]
        [TestCase(600, 1, 1.25f, 0.6f, 0, 1)]
        [TestCase(600, 2, 1.25f, 0.6f, 0, 0)]
        public void Check_TierNumbers_FindsTheWrongOnes(
            int price, int packs, float factor, float time, int errors, int warnings)
        {
            var problems = new List<DataProblem>();

            TierTuning.Check(new TierTuning(price, packs, factor, time), "test", problems);

            Assert.AreEqual(errors, problems.Count(problem => problem.Severity == Severity.Error));
            Assert.AreEqual(warnings, problems.Count(problem => problem.Severity == Severity.Warning));
        }

        // Money first pays for the packs, so the balance of the test is what is left.
        private static PanelRig CreateRig(int packs, int money, int stock)
        {
            int packMoney = packs == 2 ? 550 : 150;
            var rig = new PanelRig(money + packMoney, stock: stock, hasPacks: true);
            Assert.IsTrue(rig.Wallet.TryBuyPack(PanelRig.CoffeePack, 150));
            rig.Unlocks.OpenOwned(PanelRig.CoffeePack);
            if (packs == 2)
            {
                Assert.IsTrue(rig.Wallet.TryBuyPack(PanelRig.TetPack, 400));
                rig.Unlocks.OpenOwned(PanelRig.TetPack);
            }

            rig.Open();
            rig.TakeEvents();
            return rig;
        }

        private static void Place(PanelRig rig, string decorId, Cell cell)
        {
            Assert.IsTrue(rig.Layout.AddToTray(decorId, 60).Ok);
            Assert.AreEqual(LayoutFail.None, rig.Layout.PlaceFromTray(rig.Layout.Tray.Count - 1, cell, Facing.Deg0).Fail);
        }

        // The wallet and the layout keep what they saved, the rest is made again.
        private static TierShop Restart(PanelRig rig)
        {
            var recovery = new MoneyRecovery(
                rig.Wallet, rig.Catalog, rig.Unlocks, new IStockSource[] { new FakeStockSource() },
                new FakeGiftBoxSink(), rig.Log);
            return new TierShop(
                new ShopSize(rig.Wallet, rig.Layout, rig.Unlocks, 4, 6, rig.TierNumbers), rig.Layout, rig.Unlocks,
                rig.Wallet, recovery, rig.Ring.Saves, rig.Time, rig.TierNumbers);
        }

        private static Shelves CreateShelves(PanelRig rig, IShopSize size, string[] goods = null)
        {
            goods ??= new[]
            {
                PanelRig.Noodle, PanelRig.Candy, "good_soda", "good_snack", PanelRig.Coffee, "good_seed",
            };
            return new Shelves(
                goods.Select((good, i) => new ShelfDef("shelf_" + i, good, default, default)).ToList(), rig.Catalog,
                new FakeGameClock(), rig.Ring.Saves, new FakeTuned<ShelfTuning>(new ShelfTuning(12, 6, 3, 3)), rig.Shared,
                new TapHoa.Game.App.JsonUtilityJson(), rig.Log, size);
        }

        private sealed class FixedSize : IShopSize
        {
            public FixedSize(float guestFactor) => GuestFactor = guestFactor;

            public int ShelfCount => 4;

            public float GuestFactor { get; }

            public bool CanSell(GoodDef good) => true;
        }
    }
}
