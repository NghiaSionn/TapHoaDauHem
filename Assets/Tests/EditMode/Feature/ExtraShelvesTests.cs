using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The shelves that the player buys and places: design/gdd/extra-shelves.md.</summary>
    public sealed class ExtraShelvesTests
    {
        private const string ShelfDecor = "decor_shelf";
        private const string Tree = "decor_tree";
        private const string Rug = "decor_rug";
        private static readonly string[] Goods = { "good_noodle", "good_soda", "good_tea", "good_egg" };

        [Test]
        public void Load_PlacedShelf_SellsGoodsThatNoOtherShelfSells()
        {
            var rig = new Rig();
            rig.Place(ShelfDecor, 0, 5);
            Assert.AreEqual(1, rig.Shelves.All.Count, "Only from the next start on");
            Assert.IsTrue(rig.Extras.IsStale);

            Rig next = rig.Restart();

            Assert.AreEqual(2, next.Shelves.All.Count);
            ShelfInfo shelf = next.Shelves.All[1];
            Assert.AreEqual("shelf_extra_1", shelf.Id);
            Assert.AreEqual("good_soda", shelf.GoodId);
            Assert.AreEqual(0, shelf.OnShelf);
            Assert.That(Vector2.Distance(new Vector2(-3.25f, -0.375f), shelf.PickSpot), Is.LessThan(0.001f));
            Assert.AreEqual(shelf.PickSpot, shelf.StockSpot);
            Assert.IsTrue(next.Extras.HasMoved, "The cover opens over the new shelf");
            Assert.IsFalse(next.Extras.IsStale);
            Assert.AreEqual(1, next.Extras.WorkingCount);
        }

        [Test]
        public void Load_NothingMoved_KeepsShelfAndGoodsWithoutCover()
        {
            var rig = new Rig();
            rig.Place(ShelfDecor, 0, 5);
            rig = rig.Restart();
            rig.Stock("shelf_extra_1", 5);

            Rig next = rig.Restart();

            Assert.IsFalse(next.Extras.HasMoved);
            Assert.AreEqual(5, next.Shelves.All[1].OnShelf);
            Assert.AreEqual(0, next.Refund);
        }

        [Test]
        public void Load_MovedShelf_TakesItsGoodsAlong()
        {
            var rig = new Rig();
            int id = rig.Place(ShelfDecor, 0, 5);
            rig = rig.Restart();
            rig.Stock("shelf_extra_1", 5);
            Assert.IsTrue(rig.Layout.Move(id, new Cell(5, 5), Facing.Deg0).Ok);
            Assert.IsTrue(rig.Extras.IsStale);
            Assert.IsTrue(rig.Layout.Move(id, new Cell(0, 5), Facing.Deg0).Ok);
            Assert.IsFalse(rig.Extras.IsStale, "Back where it was: nothing to build");
            Assert.IsTrue(rig.Layout.Move(id, new Cell(5, 5), Facing.Deg0).Ok);

            Rig next = rig.Restart();

            Assert.IsTrue(next.Extras.HasMoved);
            Assert.AreEqual(5, next.Shelves.All[1].OnShelf);
            Assert.That(next.Shelves.All[1].PickSpot.X, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void Load_StowedShelf_PaysItsGoodsBack()
        {
            var rig = new Rig();
            int id = rig.Place(ShelfDecor, 0, 5);
            rig = rig.Restart();
            rig.Stock("shelf_extra_1", 5, cost: 6);
            Assert.IsTrue(rig.Layout.Stow(id).Ok);
            Assert.IsTrue(rig.Extras.IsStale);

            Rig next = rig.Restart();

            Assert.AreEqual(1, next.Shelves.All.Count);
            Assert.AreEqual(30, next.Refund);
            Assert.AreEqual(1, next.Extras.OwnedCount);
        }

        [Test]
        public void Load_OneOfTwoStowed_OtherKeepsItsPlaceAndGoods()
        {
            var rig = new Rig();
            int first = rig.Place(ShelfDecor, 0, 5);
            rig.Place(ShelfDecor, 5, 5);
            rig = rig.Restart();
            rig.Stock("shelf_extra_2", 4);
            Assert.IsTrue(rig.Layout.Stow(first).Ok);

            Rig next = rig.Restart();

            Assert.AreEqual("shelf_extra_2", next.Shelves.All[1].Id);
            Assert.AreEqual("good_tea", next.Shelves.All[1].GoodId);
            Assert.AreEqual(4, next.Shelves.All[1].OnShelf);
        }

        [Test]
        public void Load_StowedAndPlacedAgain_KeepsItsGoods()
        {
            var rig = new Rig();
            int id = rig.Place(ShelfDecor, 0, 5);
            rig = rig.Restart();
            rig.Stock("shelf_extra_1", 5);
            rig.Layout.Stow(id);
            Assert.IsTrue(rig.Layout.PlaceFromTray(0, new Cell(5, 5), Facing.Deg0).Ok);

            Rig next = rig.Restart();

            Assert.AreEqual(5, next.Shelves.All[1].OnShelf);
            Assert.AreEqual(0, next.Refund);
        }

        [Test]
        public void Place_NothingInFront_IsRefused()
        {
            var rig = new Rig();

            // The bottom row of the map, a turned shelf, and the cells before the counter.
            Assert.IsFalse(rig.Layout.IsValid(ShelfDecor, new Cell(6, 0), Facing.Deg0));
            Assert.IsFalse(rig.Layout.IsValid(ShelfDecor, new Cell(0, 5), Facing.Deg180));
            Assert.IsFalse(rig.Layout.IsValid(ShelfDecor, new Cell(2, 3), Facing.Deg0));
            Assert.IsTrue(rig.Layout.IsValid(ShelfDecor, new Cell(0, 5), Facing.Deg0));
        }

        [Test]
        public void Place_InFrontOfShelf_OnlyWhatPeopleWalkOn()
        {
            var rig = new Rig();
            int id = rig.Place(ShelfDecor, 0, 5);

            Assert.IsFalse(rig.Layout.IsValid(Tree, new Cell(0, 4), Facing.Deg0));
            Assert.IsFalse(rig.Layout.IsValid(Tree, new Cell(1, 4), Facing.Deg0));
            Assert.IsTrue(rig.Layout.IsValid(Tree, new Cell(2, 4), Facing.Deg0));
            Assert.IsTrue(rig.Layout.IsValid(Rug, new Cell(0, 4), Facing.Deg0));

            rig.Layout.Stow(id);
            rig.Place(Tree, 0, 4);
            Assert.IsFalse(rig.Layout.IsValid(ShelfDecor, new Cell(0, 5), Facing.Deg0));
        }

        [Test]
        public void Buy_FourthShelf_IsRefused()
        {
            var rig = new Rig();
            var size = new ShopSize(rig.Wallet, rig.Layout, rig.Unlocks, 1, 1, rig.Tier, rig.Extras);
            Assert.IsTrue(size.HasGoodsForShelf(rig.Catalog));
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(size.HasPlaceForShelf);
                rig.Layout.AddToTray(ShelfDecor, 500);
            }

            Assert.IsFalse(size.HasPlaceForShelf);
            Assert.IsFalse(size.HasGoodsForShelf(rig.Catalog), "Four kinds of goods, four shelves");
        }

        [Test]
        public void GuestFactor_EveryWorkingShelf_AddsALittle()
        {
            var rig = new Rig();
            rig.Place(ShelfDecor, 0, 5);
            rig.Place(ShelfDecor, 5, 5);
            rig = rig.Restart();
            var size = new ShopSize(rig.Wallet, rig.Layout, rig.Unlocks, 1, 1, rig.Tier, rig.Extras);

            Assert.That(size.GuestFactor, Is.EqualTo(1.1f).Within(0.0001f));
        }

        [Test]
        public void ShelfMovers_ShelfMoved_CoverThenBuildThenUncover()
        {
            var rig = new Rig();
            var time = new FakeRealTime();
            var session = new DecorSession();
            var movers = new ShelfMovers(rig.Extras, session, time, rig.Tier);
            int covered = 0;
            movers.Covered += () => covered++;
            session.Enter();
            rig.Place(ShelfDecor, 0, 5);
            session.Exit();

            Assert.AreEqual(0f, movers.CoverAmount);
            time.RealTime += 0.3f;
            movers.Tick();
            Assert.That(movers.CoverAmount, Is.EqualTo(0.5f).Within(0.001f));
            Assert.AreEqual(0, covered);
            time.RealTime += 1f;
            movers.Tick();
            movers.Tick();
            Assert.AreEqual(1, covered);

            var next = new ShelfMovers(rig.Restart().Extras, new DecorSession(), time, rig.Tier);
            Assert.AreEqual(1f, next.CoverAmount);
            next.Tick();
            time.RealTime += 1f;
            Assert.AreEqual(0f, next.CoverAmount);
        }

        [Test]
        public void ShelfMovers_OnlyOtherDecorMoved_NoCover()
        {
            var rig = new Rig();
            var time = new FakeRealTime();
            var session = new DecorSession();
            var movers = new ShelfMovers(rig.Extras, session, time, rig.Tier);
            session.Enter();
            rig.Place(Tree, 0, 4);
            session.Exit();
            time.RealTime += 1f;
            movers.Tick();

            Assert.AreEqual(0f, movers.CoverAmount);
        }

        private sealed class Rig
        {
            private readonly JsonUtilityJson _json = new JsonUtilityJson();
            private readonly FakeLog _log = new FakeLog();
            private readonly FakeSaveService _saves = new FakeSaveService();

            public Rig(string layout = null, string shelves = null)
            {
                Catalog = CreateCatalog();
                Unlocks = new Unlocks(Catalog, _json, _log);
                Wallet = new Wallet(_log, new FakeTuned<MoneyTuning>(new MoneyTuning(60)), _json);
                Wallet.SetNewGame();
                var shared = new FakeTuned<SharedTuning>(LayoutRig.Numbers());
                Layout = new ShopLayout(new[] { MapSamples.Build(MapSamples.Tier1()) }, Catalog, shared, _json, _log);
                Extras = new ExtraShelves(Layout, Catalog, 3);
                var defs = new List<ShelfDef> { new ShelfDef("shelf_noodle", "good_noodle", default, default) };
                for (int i = 1; i <= 3; i++) defs.Add(new ShelfDef("shelf_extra_" + i, "good_noodle", default, default));
                Shelves = new Shelves(
                    defs, Catalog, new FakeGameClock(), _saves, new FakeTuned<ShelfTuning>(new ShelfTuning(12, 6, 3, 3)),
                    shared, _json, _log, extras: Extras);

                var report = new LoadReport();
                if (layout == null) Layout.SetNewGame();
                else Assert.IsTrue(Layout.TryRestore(layout, report));
                if (shelves == null) Shelves.SetNewGame();
                else Assert.IsTrue(Shelves.TryRestore(shelves, report));
                Refund = report.Refund;
                _saves.IsLoaded = true;
            }

            public ItemCatalog Catalog { get; }

            public Unlocks Unlocks { get; }

            public Wallet Wallet { get; }

            public ShopLayout Layout { get; }

            public ExtraShelves Extras { get; }

            public Shelves Shelves { get; }

            public FakeTuned<TierTuning> Tier { get; } = new FakeTuned<TierTuning>(new TierTuning(600, 2, 1.25f, 0.6f));

            public int Refund { get; }

            public Rig Restart() => new Rig(Layout.Capture(), Shelves.Capture());

            public int Place(string decorId, int x, int z)
            {
                Assert.IsTrue(Layout.AddToTray(decorId, 500).Ok);
                LayoutResult result = Layout.PlaceFromTray(Layout.Tray.Count - 1, new Cell(x, z), Facing.Deg0);
                Assert.AreEqual(LayoutFail.None, result.Fail);
                return result.PlacedId;
            }

            public void Stock(string shelfId, int units, int cost = 3)
            {
                string good = Shelves.All.Single(shelf => shelf.Id == shelfId).GoodId;
                for (int i = 0; i < units; i++) Assert.IsTrue(Shelves.TryStock(shelfId, good, cost, out _));
            }

            private static ItemCatalog CreateCatalog()
            {
                DecorSource shelf = CatalogSamples.Decor(ShelfDecor);
                shelf.Width = 2;
                shelf.AllowedCells = PlaceableCells.Floor;
                shelf.BlocksPath = shelf.IsShelf = true;
                DecorSource tree = CatalogSamples.Decor(Tree);
                tree.BlocksPath = true;
                DecorSource rug = CatalogSamples.Decor(Rug);
                rug.Layer = DecorLayer.Floor;
                var problems = new List<DataProblem>();
                ItemCatalog catalog = CatalogRules.Build(
                    Goods.Select(CatalogSamples.Good).ToList(), new List<DecorSource> { shelf, tree, rug }, problems);
                Assert.IsFalse(problems.Any(problem => problem.Severity == Severity.Error));
                return catalog;
            }
        }
    }
}
