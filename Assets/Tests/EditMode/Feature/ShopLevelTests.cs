using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The level of the shop, the packs that wait for it, and the old boxes. design/gdd/shop-level.md.</summary>
    public class ShopLevelTests
    {
        internal const int HelperLevel = 3, KnockLevel = 4, LastLevel = 6, ShelvesLevel = 5, OrdersLevel = 5, CleanerLevel = 6;

        private const int Step = 10, Cap = 25, PerErrand = 7, PerTicket = 30;

        private FakeSaveService _saves;
        private ShopLevel _level;
        private List<int> _reached;
        private int _tickets;

        [SetUp]
        public void SetUp()
        {
            _saves = new FakeSaveService { IsLoaded = true };
            _level = Create();
            _reached = new List<int>();
            _tickets = 0;
            _level.LevelUp += _reached.Add;
            _level.TicketEarned += () => _tickets++;
        }

        [Test]
        public void AddUnit_ToTheEnd_TakesTheNumbersOfTheFormula()
        {
            var needed = new List<int>();
            for (int level = 1; level < LastLevel; level++)
            {
                needed.Add(_level.PointsNeeded);
                Units(_level.PointsNeeded - 1);
                Assert.AreEqual(level, _level.Level);
                Units(1);
            }

            CollectionAssert.AreEqual(new[] { Step, 2 * Step, Cap, Cap, Cap }, needed);
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6 }, _reached);
            Assert.AreEqual((LastLevel, 0, PerTicket), (_level.Level, _level.Points, _level.PointsNeeded));
        }

        [Test]
        public void AddErrand_OverTheBorder_KeepsTheRest()
        {
            _level.AddErrand(true);
            _level.AddErrand(false);

            Assert.AreEqual((2, 2 * PerErrand - Step), (_level.Level, _level.Points));
            Assert.AreEqual(1, _saves.Requests.Count);
        }

        [Test]
        public void AddUnit_AtTheLastLevel_EarnsTicketsForever()
        {
            _level.RaiseTo(LastLevel);

            Units(2 * PerTicket);

            Assert.AreEqual((LastLevel, 0, 2), (_level.Level, _level.Points, _tickets));
            Assert.IsEmpty(_reached);
        }

        [Test]
        public void RaiseTo_LowerSameAndTooHigh_NeverGoesDown()
        {
            _level.RaiseTo(3);
            _level.RaiseTo(2);
            Units(4);
            _level.RaiseTo(3);
            Assert.AreEqual((3, 4), (_level.Level, _level.Points));

            _level.RaiseTo(99);
            Assert.AreEqual((LastLevel, 0), (_level.Level, _level.Points));
        }

        [Test]
        public void Save_AndLoad_KeepsLevelAndPoints()
        {
            Units(Step + 3);
            ShopLevel loaded = Create();

            Assert.IsTrue(loaded.TryRestore(_level.Capture(), new LoadReport()));

            Assert.AreEqual((2, 3), (loaded.Level, loaded.Points));
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"v\":2,\"level\":3}")]
        public void TryRestore_StrangeText_SaysNo(string json) =>
            Assert.IsFalse(_level.TryRestore(json, new LoadReport()));

        [TestCase(-4, 3, 1, 3)]
        [TestCase(2, 9999, 2, 2 * Step - 1)]
        [TestCase(77, -1, LastLevel, 0)]
        public void TryRestore_StrangeNumbers_KeepsThemInRange(int level, int points, int wanted, int wantedPoints)
        {
            Assert.IsTrue(_level.TryRestore($"{{\"v\":1,\"level\":{level},\"points\":{points}}}", new LoadReport()));

            Assert.AreEqual((wanted, wantedPoints), (_level.Level, _level.Points));
        }

        [Test]
        public void TryOpen_PackOfALaterLevel_WaitsForTheLevelAndCostsNothing()
        {
            Unlocks unlocks = CreateUnlocks(out ItemCatalog catalog, out Wallet wallet);
            var recovery = new MoneyRecovery(
                wallet, catalog, unlocks, new IStockSource[0], new FakeGiftBoxSink(), new FakeLog());
            var packs = new PackShop(catalog, unlocks, wallet, recovery, _saves, _level);
            int before = wallet.Balance;

            Assert.AreEqual(PackResult.LevelTooLow, packs.TryOpen("pack_late"));
            Assert.AreEqual((before, false), (wallet.Balance, unlocks.IsOpen("pack_late")));

            Reach(_level, 2);
            Assert.AreEqual(PackResult.Ok, packs.TryOpen("pack_late"));
        }

        // Levels 2 and 4 owe a box each.
        [Test]
        public void OldPackaging_LevelUp_GivesOneOfTheGoodsThatAreSold()
        {
            Unlocks unlocks = CreateUnlocks(out _, out _);
            OldPackaging old = CreateOld(unlocks);
            var opened = new List<string>();
            old.BoxOpened += opened.Add;

            Reach(_level, 4);
            CollectionAssert.AreEqual(new[] { "good_free" }, opened);
            Assert.IsTrue(old.IsOn("good_free"));

            // The second box waited for goods that fit.
            unlocks.OpenOwned("pack_late");
            old.OpenBoxes();
            CollectionAssert.AreEqual(new[] { "good_free", "good_late" }, opened);
            old.OpenBoxes();
            Assert.AreEqual(2, opened.Count);
        }

        [Test]
        public void OldPackaging_ToggleSaveAndLoad_KeepsTheChoice()
        {
            Unlocks unlocks = CreateUnlocks(out _, out _);
            OldPackaging old = CreateOld(unlocks);
            old.Toggle("good_free");
            Assert.IsFalse(old.Has("good_free"));

            Reach(_level, 2);
            old.Toggle("good_free");
            OldPackaging loaded = CreateOld(unlocks);
            Assert.IsTrue(loaded.TryRestore(old.Capture(), new LoadReport()));

            Assert.AreEqual((true, false), (loaded.Has("good_free"), loaded.IsOn("good_free")));
            loaded.Toggle("good_free");
            Assert.IsTrue(loaded.IsOn("good_free"));
            Assert.IsFalse(loaded.TryRestore("{}", new LoadReport()));
        }

        internal static LevelTuning Numbers() => new LevelTuning(
            1, PerErrand, Step, Cap, LastLevel, HelperLevel, KnockLevel, PerTicket, new[] { 2, 4 },
            ShelvesLevel, OrdersLevel, litterLevel: 2, cleanerLevel: CleanerLevel);

        internal static void Reach(ShopLevel level, int wanted)
        {
            while (level.Level < wanted) level.AddUnit(default);
        }

        internal static ItemCatalog Catalog()
        {
            // The catalog wants four goods from the start.
            List<GoodSource> goods = new[] { "good_free", "good_u", "good_v", "good_w", "good_late" }
                .Select(CatalogSamples.Good).ToList();
            goods[4].PackId = "pack_late";
            var packs = new List<PackSource>
            {
                new PackSource { Id = "pack_late", ShortName = "Late", Price = 100, SortOrder = 1, Level = 2 },
            };
            var problems = new List<DataProblem>();
            ItemCatalog catalog = CatalogRules.Build(goods, new List<DecorSource>(), packs, problems);
            Assert.IsEmpty(problems);
            return catalog;
        }

        private static Unlocks CreateUnlocks(out ItemCatalog catalog, out Wallet wallet)
        {
            var log = new FakeLog();
            var json = new Game.App.JsonUtilityJson();
            catalog = Catalog();
            wallet = new Wallet(log, new FakeTuned<MoneyTuning>(new MoneyTuning(5000)), json);
            wallet.SetNewGame();
            return new Unlocks(catalog, json, log);
        }

        private OldPackaging CreateOld(IUnlocks unlocks) => new OldPackaging(
            new[] { "good_free", "good_late" }, _level, unlocks, _saves, new ScriptedRandom(),
            new FakeTuned<LevelTuning>(Numbers()), new Game.App.JsonUtilityJson());

        private ShopLevel Create() =>
            new ShopLevel(_saves, new FakeTuned<LevelTuning>(Numbers()), new Game.App.JsonUtilityJson());

        private void Units(int count)
        {
            for (int i = 0; i < count; i++) _level.AddUnit(default);
        }
    }
}
