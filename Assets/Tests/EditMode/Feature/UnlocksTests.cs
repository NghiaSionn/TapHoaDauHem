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
    /// <summary>Opening packs, and what is open after loading: AC-UNL-02 to 07, 14 and 15 of design/gdd/unlocks.md.</summary>
    public class UnlocksTests
    {
        // AC-UNL-01, 02 and 07
        [Test]
        public void TryOpen_EnoughMoney_TakesThePriceAndOpensTheGoodsOnce()
        {
            var rig = new BoxRig(money: 200);
            rig.SetShelf(BoxRig.Candy, 6);
            var opened = new List<string>();
            var expenses = new List<string>();
            rig.Unlocks.PackOpened += id =>
            {
                Assert.IsTrue(rig.Unlocks.IsOpen(id));
                opened.Add(id);
            };
            rig.Wallet.BalanceChanged += e => expenses.Add($"{e.Reason} {rig.Wallet.Balance}");
            CollectionAssert.DoesNotContain(rig.Unlocks.OpenGoods.Select(good => good.Id), BoxRig.Coffee);
            Assert.AreEqual(OrderResult.Locked, rig.Ordering.TryOrder(BoxRig.Coffee));
            Assert.AreEqual(200, rig.Wallet.Balance);

            Assert.AreEqual(PackResult.Ok, rig.Packs.TryOpen(BoxRig.CoffeePack));

            CollectionAssert.AreEqual(new[] { BoxRig.CoffeePack }, opened);
            CollectionAssert.AreEqual(new[] { "Unlock 50" }, expenses);
            CollectionAssert.Contains(rig.Unlocks.OpenGoods.Select(good => good.Id), BoxRig.Coffee);
            Assert.IsEmpty(rig.Unlocks.ClosedPacks);
            Assert.AreEqual(OrderResult.Ok, rig.Ordering.TryOrder(BoxRig.Coffee));
        }

        // AC-UNL-03 and 04
        [TestCase(149, 6, PackResult.NotEnoughMoney)]
        [TestCase(149, 0, PackResult.NotEnoughMoney)]
        [TestCase(150, 0, PackResult.WouldStrand)]
        [TestCase(150, 5, PackResult.WouldStrand)]
        [TestCase(150, 6, PackResult.Ok)]
        [TestCase(162, 0, PackResult.Ok)]
        public void TryOpen_NearTheLimits_SaysTheFirstReason(int money, int candies, PackResult expected)
        {
            var rig = new BoxRig(money);
            rig.SetShelf(BoxRig.Candy, candies);

            Assert.AreEqual(expected, rig.Packs.CanOpen(BoxRig.CoffeePack));
            Assert.AreEqual(expected, rig.Packs.TryOpen(BoxRig.CoffeePack));

            bool isOpen = expected == PackResult.Ok;
            Assert.AreEqual(isOpen, rig.Unlocks.IsOpen(BoxRig.CoffeePack));
            Assert.AreEqual(isOpen ? money - 150 : money, rig.Wallet.Balance);
        }

        // AC-UNL-06
        [Test]
        public void TryOpen_OpenUnknownOrNotLoaded_TakesNothing()
        {
            var rig = new BoxRig(money: 1000);
            Assert.AreEqual(PackResult.Discontinued, rig.Packs.TryOpen("pack_nothing"));
            Assert.AreEqual(PackResult.Discontinued, rig.Packs.TryOpen(null));
            rig.Saves.IsLoaded = false;
            Assert.AreEqual(PackResult.NotLoaded, rig.Packs.TryOpen(BoxRig.CoffeePack));
            rig.Saves.IsLoaded = true;
            Assert.AreEqual(PackResult.Ok, rig.Packs.TryOpen(BoxRig.CoffeePack));

            Assert.AreEqual(PackResult.AlreadyOpen, rig.Packs.TryOpen(BoxRig.CoffeePack));

            Assert.AreEqual(850, rig.Wallet.Balance);
        }

        // AC-UNL-05
        [Test]
        public void TryOpen_TheLastPackFirst_Works()
        {
            ItemCatalog catalog = Catalog();
            var log = new FakeLog();
            var json = new Game.App.JsonUtilityJson();
            var unlocks = new Unlocks(catalog, json, log);
            var wallet = new Wallet(log, new FakeTuned<MoneyTuning>(new MoneyTuning(500)), json);
            wallet.SetNewGame();
            var recovery = new MoneyRecovery(
                wallet, catalog, unlocks, new IStockSource[0], new FakeGiftBoxSink(), log);
            var packs = new PackShop(catalog, unlocks, wallet, recovery, new FakeSaveService { IsLoaded = true });
            CollectionAssert.AreEqual(new[] { "pack_a", "pack_b" }, unlocks.ClosedPacks.Select(pack => pack.Id));

            Assert.AreEqual(PackResult.Ok, packs.TryOpen("pack_b"));

            CollectionAssert.AreEqual(new[] { "pack_a" }, unlocks.ClosedPacks.Select(pack => pack.Id));
            CollectionAssert.AreEqual(new[] { "decor_b" }, unlocks.OpenDecor.Select(decor => decor.Id));
        }

        // Edge case: a pack stays while one of its items is sold.
        [TestCase(true, false, "pack_a, pack_b")]
        [TestCase(true, true, "pack_b")]
        public void ClosedPacks_DiscontinuedItems_HideOnlyAPackWithNothingOnSale(
            bool isGoodOld, bool isDecorOld, string expected)
        {
            var unlocks = new Unlocks(Catalog(isGoodOld, isDecorOld), new Game.App.JsonUtilityJson(), new FakeLog());

            Assert.AreEqual(expected, string.Join(", ", unlocks.ClosedPacks.Select(pack => pack.Id)));
        }

        // AC-UNL-14 and AC-30 of save-load.md
        [Test]
        public void Reload_OpenPackAndChangedShelf_KeepsEverything()
        {
            var rig = new BoxRig(money: 300);
            rig.SetShelf(BoxRig.Snack, 6);
            rig.Packs.TryOpen(BoxRig.CoffeePack);
            Assert.IsTrue(rig.Shelves.TrySetGood("shelf_candy", BoxRig.Coffee));
            Assert.IsTrue(rig.Shelves.TryStock("shelf_candy", BoxRig.Coffee, 4, out _));
            rig.Place((2, BoxRig.Box(BoxRig.Candy, 12, 1)));
            rig.Hold(BoxRig.Box(BoxRig.Candy, 5, 1, opened: true));

            BoxRig loaded = rig.Reload();

            Assert.AreEqual(150, loaded.Wallet.Balance);
            Assert.IsTrue(loaded.Unlocks.IsOpen(BoxRig.CoffeePack));
            Assert.AreEqual(BoxRig.Coffee, loaded.Shelf(BoxRig.Candy).GoodId);
            Assert.AreEqual(1, loaded.Shelf(BoxRig.Candy).OnShelf);
            Assert.AreEqual("2:candy 12@1", loaded.DoorText);
            Assert.AreEqual("candy 5@1*", loaded.HandsText);
        }

        [Test]
        public void TryRestore_UnknownAndRepeatedPacks_AreDropped()
        {
            var rig = new BoxRig(isLoaded: false);

            Assert.AreEqual(0, BoxRig.Restore(rig.Unlocks,
                "{\"v\":1,\"packs\":[\"pack_nothing\",\"pack_coffee\",\"pack_coffee\"],\"swapped_once\":true}"));

            StringAssert.Contains("\"packs\":[\"pack_coffee\"]", rig.Unlocks.Capture());
            Assert.IsTrue(rig.Unlocks.HasSwapped);
            Assert.AreEqual(1, rig.Log.Warnings.Count);
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"v\":2,\"packs\":[]}")]
        public void TryRestore_Damaged_IsRefused(string json)
        {
            var rig = new BoxRig(isLoaded: false);

            Assert.IsFalse(rig.Unlocks.TryRestore(json, new LoadReport()));
            Assert.IsTrue(rig.Unlocks.CanRestoreFromBackup);
            Assert.AreEqual(15, rig.Unlocks.LoadOrder);
        }

        // Edge case: the list lacks a pack of which the shop has something.
        [TestCase("nothing", false)]
        [TestCase("shelf", true)]
        [TestCase("door", true)]
        [TestCase("order", true)]
        [TestCase("hands", true)]
        public void OwnedPacks_SomethingOfAClosedPack_OpensIt(string place, bool isOpen)
        {
            var rig = new BoxRig(isLoaded: false);
            if (place == "shelf") BoxRig.Restore(rig.Shelves,
                "{\"v\":1,\"lots\":[],\"types\":[{\"shelf\":\"shelf_candy\",\"good\":\"good_coffee\"}]}");
            if (place == "door") rig.Place((0, BoxRig.Box(BoxRig.Coffee, 6)));
            if (place == "order") BoxRig.Restore(
                rig.Ordering, BoxRig.OrdersJson(BoxRig.OrderJson(3, 1002, BoxRig.Coffee), ""));
            if (place == "hands") rig.Hold(BoxRig.Box(BoxRig.Coffee, 6));
            rig.Unlocks.PackOpened += _ => Assert.Fail("Loading is no opening");

            OwnedPacks.Open(rig.Unlocks, rig.Catalog, rig.Shelves, rig.Stock, EmptyLayout(rig.Catalog), new string[0]);

            Assert.AreEqual(isOpen, rig.Unlocks.IsOpen(BoxRig.CoffeePack));
        }

        // The unlocks part of the file is lost, and nothing of the pack was bought yet: the price must not be lost with it.
        [Test]
        public void OwnedPacks_PaidPackThatTheListLost_OpensIt()
        {
            var bought = new BoxRig(money: 1000);
            Assert.AreEqual(PackResult.Ok, bought.Packs.TryOpen(BoxRig.CoffeePack));
            var rig = new BoxRig(isLoaded: false);
            BoxRig.Restore(rig.Wallet, bought.Wallet.Capture());
            rig.Unlocks.SetDamaged();
            Assert.IsFalse(rig.Unlocks.IsOpen(BoxRig.CoffeePack));

            OwnedPacks.Open(
                rig.Unlocks, rig.Catalog, rig.Shelves, rig.Stock, EmptyLayout(rig.Catalog), rig.Wallet.PaidPacks);

            Assert.IsTrue(rig.Unlocks.IsOpen(BoxRig.CoffeePack));
            Assert.AreEqual(850, rig.Wallet.Balance);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OwnedPacks_DecorOfAClosedPack_OpensIt(bool isPlaced)
        {
            ItemCatalog catalog = Catalog();
            ShopLayout layout = EmptyLayout(catalog);
            layout.AddToTray("decor_b", 10);
            if (isPlaced) PlaceFirst(layout, "decor_b");
            var unlocks = new Unlocks(catalog, new Game.App.JsonUtilityJson(), new FakeLog());

            OwnedPacks.Open(unlocks, catalog, new BoxRig().Shelves, new IStockSource[0], layout, new string[0]);

            Assert.IsTrue(unlocks.IsOpen("pack_b"));
            Assert.IsFalse(unlocks.IsOpen("pack_a"));
        }

        private static void PlaceFirst(ShopLayout layout, string decorId)
        {
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Depth; y++)
                {
                    if (layout.PlaceFromTray(0, new Cell(x, y), default).Ok) return;
                }
            }

            Assert.Fail("No place for " + decorId);
        }

        private static ShopLayout EmptyLayout(ItemCatalog catalog)
        {
            var layout = new ShopLayout(
                new[] { MapSamples.Build(MapSamples.Tier1()) }, catalog,
                new FakeTuned<SharedTuning>(LayoutRig.Numbers()), new Game.App.JsonUtilityJson(), new FakeLog());
            layout.SetNewGame();
            return layout;
        }

        // Four open goods, and two packs that are listed in the wrong order.
        private static ItemCatalog Catalog(bool isGoodOld = false, bool isDecorOld = false)
        {
            List<GoodSource> goods = new[] { "good_u", "good_v", "good_w", "good_x", "good_a" }
                .Select(CatalogSamples.Good).ToList();
            (goods[4].PackId, goods[4].Discontinued) = ("pack_a", isGoodOld);
            List<DecorSource> decors = new[] { "decor_a", "decor_b" }.Select(CatalogSamples.Decor).ToList();
            (decors[0].PackId, decors[0].Discontinued) = ("pack_a", isDecorOld);
            decors[1].PackId = "pack_b";
            var packs = new List<PackSource>
            {
                new PackSource { Id = "pack_b", ShortName = "B", Price = 400, SortOrder = 2 },
                new PackSource { Id = "pack_a", ShortName = "A", Price = 150, SortOrder = 1 },
            };
            var problems = new List<DataProblem>();
            ItemCatalog catalog = CatalogRules.Build(goods, decors, packs, problems);
            Assert.IsEmpty(problems);
            return catalog;
        }
    }
}
