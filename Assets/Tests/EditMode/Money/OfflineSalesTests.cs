using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;
using Vector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.EditMode.Money
{
    /// <summary>design/gdd/money.md rule 10, AC-14 and AC-15: what the shop sells while the game is closed.</summary>
    public class OfflineSalesTests
    {
        private static readonly DateTime Saved = new DateTime(2026, 12, 26, 8, 0, 0, DateTimeKind.Utc);
        private static readonly string[] Names = { "noodle", "soda", "snack", "candy" };

        // The prices of the game: buying, selling.
        private static readonly (int Buy, int Sell)[] Prices = { (3, 5), (6, 10), (4, 6), (1, 2) };

        private Wallet _wallet;
        private Shelves _shelves;
        private FakeSaveService _saves;
        private OfflineSales _sales;
        private int _events;

        [SetUp]
        public void SetUp()
        {
            var log = new FakeLog();
            var tuning = new FakeTuned<MoneyTuning>(new MoneyTuning(60));
            _wallet = new Wallet(log, tuning, new JsonUtilityJson());
            _wallet.SetNewGame();
            _saves = new FakeSaveService { IsLoaded = true };
            ItemCatalog catalog = CatalogRules.Build(
                Names.Select((name, i) =>
                {
                    GoodSource good = CatalogSamples.Good("good_" + name);
                    good.BuyPrice = Prices[i].Buy;
                    good.SellPrice = Prices[i].Sell;
                    good.SortOrder = i;
                    return good;
                }).ToList(),
                new List<DecorSource>(), new List<DataProblem>());
            _shelves = new Shelves(
                Names.Select((name, i) => new ShelfDef(
                    "shelf_" + name, "good_" + name, new Vector2(i, 1f), new Vector2(i, 2f))).ToList(),
                catalog, new FakeGameClock(), _saves, new FakeTuned<ShelfTuning>(new ShelfTuning(12, 6, 3, 3)),
                new FakeTuned<SharedTuning>(LayoutRig.Numbers()), new JsonUtilityJson(), log);
            _sales = new OfflineSales(catalog, _shelves, _wallet, tuning);
        }

        [Test]
        public void TakeGoods_ThirtyMinutes_SellsFifteenInTurn()
        {
            Fill(6, 6, 6, 6);

            Sell(Saved.AddMinutes(30));

            CollectionAssert.AreEqual(new[] { 2, 2, 2, 3 }, _shelves.All.Select(shelf => shelf.OnShelf));
            Assert.AreEqual(15, _sales.UnitsSold);
            Assert.AreEqual(90, _sales.Income);
            Assert.AreEqual(90, _sales.Pay());
            Assert.AreEqual(150, _wallet.Balance);
            Assert.AreEqual(0, _events, "nobody may hear of goods that left before the views were there");
        }

        [Test]
        public void TakeGoods_OneKindRunsOut_SharesTheRestAmongTheOthers()
        {
            Fill(6, 6, 6, 1);

            Sell(Saved.AddMinutes(30));

            CollectionAssert.AreEqual(new[] { 1, 1, 2, 0 }, _shelves.All.Select(shelf => shelf.OnShelf));
            Assert.AreEqual(15, _sales.UnitsSold);
        }

        [TestCase(-60)]
        [TestCase(0)]
        [TestCase(1.9)]
        public void TakeGoods_ClockSetBackOrHardlyAway_SellsNothing(double minutes)
        {
            Fill(6, 6, 6, 6);

            Sell(Saved.AddMinutes(minutes));

            Assert.AreEqual(0, _sales.UnitsSold);
            Assert.AreEqual(0, _sales.Pay());
            Assert.AreEqual(60, _wallet.Balance);
        }

        [Test]
        public void TakeGoods_TenDays_CountsTwoHours()
        {
            for (int i = 0; i < 4; i++) Fill(12, 12, 12, 12);

            Sell(Saved.AddDays(10));

            // 60 would go in two hours, 48 are there.
            Assert.AreEqual(48, _sales.UnitsSold);
        }

        [Test]
        public void TakeGoods_EmptyShelves_SellsNothing()
        {
            Sell(Saved.AddMinutes(120));

            Assert.AreEqual(0, _sales.UnitsSold);
            Assert.AreEqual(0, _sales.Pay());
        }

        [Test]
        public void Pay_AfterASale_HasItsOwnReason()
        {
            Fill(6, 0, 0, 0);
            var reasons = new List<MoneyReason>();
            _wallet.BalanceChanged += change => reasons.Add(change.Reason);

            Sell(Saved.AddMinutes(4));
            _sales.Pay();

            CollectionAssert.AreEqual(new[] { MoneyReason.OfflineSale }, reasons);
        }

        // money.md, rule 10: each helper sells a quarter of a unit more in every minute.
        [Test]
        public void TakeGoods_TwoHelpers_SellsTwiceAsMuch()
        {
            Fill(12, 12, 12, 12);

            _sales.TakeGoods(Saved, Saved.AddMinutes(30), helpers: 2);

            Assert.AreEqual(30, _sales.UnitsSold);
        }

        [Test]
        public void TakeGoods_Refilled_LeavesTheShelvesAndPaysTheProfit()
        {
            Fill(1, 0, 0, 0);

            _sales.TakeGoods(Saved, Saved.AddDays(1), helpers: 2, isRefilled: true);

            CollectionAssert.AreEqual(new[] { 1, 0, 0, 0 }, _shelves.All.Select(shelf => shelf.OnShelf));
            Assert.AreEqual(120, _sales.UnitsSold);
            Assert.AreEqual(30 * (2 + 4 + 2 + 1), _sales.Income);
        }

        private void Sell(DateTime now)
        {
            _events = 0;
            _shelves.Taken += e => _events++;
            _shelves.LevelChanged += e => _events++;
            _sales.TakeGoods(Saved, now);
        }

        private void Fill(params int[] units)
        {
            for (int i = 0; i < units.Length; i++)
            {
                for (int n = 0; n < units[i]; n++)
                {
                    _shelves.TryStock("shelf_" + Names[i], "good_" + Names[i], Prices[i].Buy, out _);
                }
            }
        }
    }
}
