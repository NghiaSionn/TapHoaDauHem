using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Money
{
    /// <summary>AC-1 to AC-4 of money story 005, AC-1 to AC-3 of money story 006.</summary>
    public class MoneyRecoveryTests
    {
        private const string Noodle = "good_noodle";
        private const string Soda = "good_soda";
        private const string Snack = "good_snack";
        private const string Candy = "good_candy";

        private FakeLog _log;
        private Wallet _wallet;
        private List<GoodSource> _goods;
        private List<IStockSource> _sources;
        private FakeGiftBoxSink _giftBoxSink;

        [SetUp]
        public void SetUp()
        {
            _log = new FakeLog();
            _wallet = new Wallet(_log, new FakeTuned<MoneyTuning>(new MoneyTuning(60)), new JsonUtilityJson());
            _sources = new List<IStockSource>();
            _giftBoxSink = new FakeGiftBoxSink();

            // The prices of the MVP: the boxes cost 18, 36, 24 and 12.
            _goods = new List<GoodSource>
            {
                Good(Noodle, buyPrice: 3, sellPrice: 5, unitsPerBox: 6, sortOrder: 1),
                Good(Soda, buyPrice: 6, sellPrice: 10, unitsPerBox: 6, sortOrder: 2),
                Good(Snack, buyPrice: 4, sellPrice: 6, unitsPerBox: 6, sortOrder: 3),
                Good(Candy, buyPrice: 1, sellPrice: 2, unitsPerBox: 12, sortOrder: 4),
            };
        }

        // Story 005, AC-1

        [Test]
        public void CanBuyDecor_StockedShelvesAndOneBox_CountsAllOfThem()
        {
            SetBalance(60);
            AddStock((Noodle, 3), (Soda, 3), (Snack, 3), (Candy, 3));
            AddStock((Noodle, 6));
            MoneyRecovery recovery = CreateRecovery();

            Assert.AreEqual(99, recovery.RecoveryValueAfter(60));
            Assert.IsTrue(recovery.CanBuyDecor(60));
        }

        [Test]
        public void CanBuyDecor_CandyBoxOnItsWay_CountsIt()
        {
            SetBalance(20);
            AddStock((Candy, 12));
            MoneyRecovery recovery = CreateRecovery();

            Assert.AreEqual(24, recovery.RecoveryValueAfter(20));
            Assert.IsTrue(recovery.CanBuyDecor(20));
        }

        [Test]
        public void RecoveryValueAfter_SameGoodsInThreeSources_AddsAllThree()
        {
            SetBalance(60);
            AddStock((Noodle, 3));
            AddStock((Noodle, 6));
            AddStock((Noodle, 6));

            Assert.AreEqual(75, CreateRecovery().RecoveryValueAfter(60));
        }

        [Test]
        public void CanBuyDecorAndRecoveryValueAfter_Asked_ChangeNothing()
        {
            SetBalance(60);
            int events = 0;
            _wallet.BalanceChanged += _ => events++;
            MoneyRecovery recovery = CreateRecovery();

            recovery.RecoveryValueAfter(20);
            recovery.CanBuyDecor(20);

            Assert.AreEqual(60, _wallet.Balance);
            Assert.AreEqual(0, events);
        }

        // Story 005, AC-2

        [TestCase(72, 60, true)]
        [TestCase(72, 61, false)]
        [TestCase(70, 70, false)]
        public void CanBuyDecor_NoStock_NeedsTheCheapestBoxLeft(int balance, int price, bool expected)
        {
            SetBalance(balance);
            MoneyRecovery recovery = CreateRecovery();

            Assert.AreEqual(balance - price, recovery.RecoveryValueAfter(price));
            Assert.AreEqual(expected, recovery.CanBuyDecor(price));
        }

        [Test]
        public void CanBuyDecor_PriceAboveBalanceWithMuchStock_ReturnsFalse()
        {
            SetBalance(50);
            AddStock((Soda, 100));

            Assert.IsFalse(CreateRecovery().CanBuyDecor(70));
        }

        [Test]
        public void CanBuyDecor_PriceAboveBalanceWithNothingOnSale_ReturnsFalse()
        {
            SetBalance(50);
            _goods.ForEach(good => good.Discontinued = true);

            Assert.IsFalse(CreateRecovery().CanBuyDecor(70));
        }

        [TestCase(0)]
        [TestCase(-50)]
        public void CanBuyDecor_ZeroOrNegativePrice_ReturnsFalseAndLogsOneError(int price)
        {
            SetBalance(50);

            Assert.IsFalse(CreateRecovery().CanBuyDecor(price));
            Assert.AreEqual(1, _log.Errors.Count);
        }

        // Story 005, AC-3

        [Test]
        public void CanBuyDecor_CheapestGoodsDiscontinued_ComparesWithTheNextCheapest()
        {
            SetBalance(60);
            Discontinue(Candy);
            AddStock((Noodle, 3));
            MoneyRecovery recovery = CreateRecovery();

            Assert.AreEqual(15, recovery.RecoveryValueAfter(60));
            Assert.IsFalse(recovery.CanBuyDecor(60));
        }

        [Test]
        public void CanBuyDecor_DiscontinuedGoodsInStock_StillCountThem()
        {
            SetBalance(60);
            Discontinue(Noodle);
            AddStock((Noodle, 3));
            MoneyRecovery recovery = CreateRecovery();

            Assert.AreEqual(15, recovery.RecoveryValueAfter(60));
            Assert.IsTrue(recovery.CanBuyDecor(60));
        }

        [Test]
        public void RecoveryValueAfter_UnknownId_IsWorthNothing()
        {
            SetBalance(60);
            AddStock(("good_unknown", 10));

            Assert.AreEqual(60, CreateRecovery().RecoveryValueAfter(0));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CanBuyDecor_NothingOnSaleAndEnoughMoney_ReturnsTrue(bool isCatalogEmpty)
        {
            SetBalance(60);
            if (isCatalogEmpty)
            {
                _goods.Clear();
            }

            _goods.ForEach(good => good.Discontinued = true);

            Assert.IsTrue(CreateRecovery().CanBuyDecor(60));
        }

        // Story 005, AC-4

        [Test]
        public void RecoveryValueAfter_NoSourcesOrEmptySources_IsTheBalance()
        {
            SetBalance(60);
            Assert.AreEqual(60, CreateRecovery().RecoveryValueAfter(0));

            AddStock();
            AddStock();
            Assert.AreEqual(60, CreateRecovery().RecoveryValueAfter(0));
        }

        [Test]
        public void RecoveryValueAfter_AskedAgain_CountsFromZero()
        {
            SetBalance(60);
            var shelf = new FakeStockSource((Noodle, 3));
            _sources.Add(shelf);
            MoneyRecovery recovery = CreateRecovery();

            Assert.AreEqual(75, recovery.RecoveryValueAfter(0));
            Assert.AreEqual(75, recovery.RecoveryValueAfter(0));

            shelf.Stock = new[] { (Noodle, 1) };
            Assert.AreEqual(65, recovery.RecoveryValueAfter(0));
        }

        [Test]
        public void StockCountAdd_ZeroNegativeOrNullId_IsIgnored()
        {
            var total = new StockCount();
            total.Add(Noodle, 3);

            total.Add(Noodle, 0);
            total.Add(Noodle, -5);
            total.Add(null, 5);

            Assert.AreEqual(15, total.ValueAt(CreateCatalog()));
        }

        [Test]
        public void RecoveryValueAfter_HugeCountsInTwoSources_DoesNotOverflow()
        {
            AddStock((Soda, int.MaxValue));
            AddStock((Soda, int.MaxValue));

            Assert.AreEqual(42_949_672_940L, CreateRecovery().RecoveryValueAfter(0));
        }

        [TestCase("wallet")]
        [TestCase("catalog")]
        [TestCase("unlocks")]
        [TestCase("stockSources")]
        [TestCase("giftBoxSink")]
        [TestCase("log")]
        public void Constructor_NullParameter_ThrowsWithItsName(string missing)
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new MoneyRecovery(
                missing == "wallet" ? null : _wallet,
                missing == "catalog" ? null : CreateCatalog(),
                missing == "unlocks" ? null : CreateUnlocks(CreateCatalog()),
                missing == "stockSources" ? null : _sources,
                missing == "giftBoxSink" ? null : _giftBoxSink,
                missing == "log" ? null : _log));

            Assert.AreEqual(missing, exception.ParamName);
        }

        [Test]
        public void CanBuyDecor_AfterTheFirstCall_AllocatesNothing()
        {
            SetBalance(60);
            AddStock((Noodle, 3));
            MoneyRecovery recovery = CreateRecovery();
            recovery.CanBuyDecor(60);

            Assert.That(() => { recovery.CanBuyDecor(60); }, Is.Not.AllocatingGCMemory());
        }

        // Story 006, AC-1

        [TestCase(5)]
        [TestCase(11)]
        public void ApplySafetyNet_TooLittleMoneyAndNoStock_GivesTheCheapestBox(int balance)
        {
            SetBalance(balance);

            ApplySafetyNet();

            AssertGift(Candy, balance);
        }

        [Test]
        public void ApplySafetyNet_TooLittleStock_LogsTheValueWithStock()
        {
            SetBalance(5);
            AddStock((Noodle, 1));

            ApplySafetyNet();

            AssertGift(Candy, 10);
        }

        [TestCase(1, Noodle)]
        [TestCase(5, Candy)]
        public void ApplySafetyNet_TwoCheapestBoxes_GivesTheFirstOnSale(int noodleOrder, string expected)
        {
            GoodSource noodle = _goods.Find(good => good.Id == Noodle);
            noodle.BuyPrice = 2;
            noodle.SortOrder = noodleOrder;
            SetBalance(5);

            ApplySafetyNet();

            AssertGift(expected, 5);
        }

        [Test]
        public void ApplySafetyNet_CheapestDiscontinued_GivesTheCheapestOnSale()
        {
            Discontinue(Candy);
            SetBalance(5);

            ApplySafetyNet();

            AssertGift(Noodle, 5);
        }

        // Story 006, AC-2

        [TestCase(5, Candy, 12, 29)]
        [TestCase(2, Noodle, 2, 12)]
        [TestCase(12, Noodle, 0, 12)]
        public void ApplySafetyNet_EnoughForTheCheapestBox_GivesNothing(
            int balance, string id, int count, int recoveryValue)
        {
            SetBalance(balance);
            AddStock((id, count));
            Assert.AreEqual(recoveryValue, CreateRecovery().RecoveryValueAfter(0));

            ApplySafetyNet();

            AssertNoGift();
        }

        // Story 006, AC-3

        [TestCase(true)]
        [TestCase(false)]
        public void ApplySafetyNet_NothingOnSale_DoesNothing(bool isCatalogEmpty)
        {
            if (isCatalogEmpty)
            {
                _goods.Clear();
            }

            _goods.ForEach(good => good.Discontinued = true);

            ApplySafetyNet();

            AssertNoGift();
        }

        private MoneyRecovery CreateRecovery()
        {
            ItemCatalog catalog = CreateCatalog();
            return new MoneyRecovery(_wallet, catalog, CreateUnlocks(catalog), _sources, _giftBoxSink, _log);
        }

        private Unlocks CreateUnlocks(ItemCatalog catalog) => new Unlocks(catalog, new JsonUtilityJson(), _log);

        private ItemCatalog CreateCatalog()
        {
            var problems = new List<DataProblem>();
            ItemCatalog catalog = CatalogRules.Build(_goods, new List<DecorSource>(), problems);
            Assert.IsEmpty(problems);
            return catalog;
        }

        private void SetBalance(int balance)
        {
            if (balance > 0)
            {
                _wallet.Add(balance, MoneyReason.Sale);
            }
        }

        /// <summary>Applies the safety net and checks that it changed no money and raised no event.</summary>
        private void ApplySafetyNet()
        {
            int balance = _wallet.Balance;
            int events = 0;
            _wallet.BalanceChanged += _ => events++;

            CreateRecovery().ApplySafetyNet();

            Assert.AreEqual(balance, _wallet.Balance);
            Assert.AreEqual(0, events);
        }

        private void AssertGift(string id, int recoveryValue)
        {
            CollectionAssert.AreEqual(new[] { id }, _giftBoxSink.Given);
            Assert.AreEqual(1, _log.Warnings.Count);
            StringAssert.Contains(id, _log.Warnings[0]);
            StringAssert.Contains($"value {recoveryValue} ", _log.Warnings[0]);
        }

        private void AssertNoGift()
        {
            Assert.IsEmpty(_giftBoxSink.Given);
            Assert.IsEmpty(_log.Infos);
            Assert.IsEmpty(_log.Warnings);
            Assert.IsEmpty(_log.Errors);
        }

        private void AddStock(params (string Id, int Count)[] stock) => _sources.Add(new FakeStockSource(stock));

        private void Discontinue(string id) => _goods.Find(good => good.Id == id).Discontinued = true;

        private static GoodSource Good(string id, int buyPrice, int sellPrice, int unitsPerBox, int sortOrder)
        {
            GoodSource good = CatalogSamples.Good(id);
            good.BuyPrice = buyPrice;
            good.SellPrice = sellPrice;
            good.UnitsPerBox = unitsPerBox;
            good.SortOrder = sortOrder;
            return good;
        }
    }
}
