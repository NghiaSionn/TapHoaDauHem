using System;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>design/gdd/money-ledger.md, AC-LED-01 to 04.</summary>
    public class MoneyLedgerTests
    {
        private const int StartMoney = 1000;

        private static readonly IJson Json = new JsonUtilityJson();

        private Wallet _wallet;
        private FakeGameClock _clock;
        private MoneyLedger _ledger;

        [SetUp]
        public void SetUp()
        {
            _wallet = new Wallet(new FakeLog(), new FakeTuned<MoneyTuning>(new MoneyTuning(StartMoney)), Json);
            _wallet.SetNewGame();
            _clock = new FakeGameClock();
            _ledger = Create();
        }

        // AC-LED-01
        [Test]
        public void Money_EveryReason_IsInOnePlace([Values] MoneyReason reason)
        {
            bool isGoods = reason == MoneyReason.Restock;
            bool isThing = reason == MoneyReason.DecorPurchase || reason == MoneyReason.Unlock
                || reason == MoneyReason.GiftTurn || reason == MoneyReason.Knock;
            bool isBack = reason == MoneyReason.Refund || reason == MoneyReason.Resale;

            if (isGoods || isThing) _wallet.TrySpend(10, reason);
            else _wallet.Add(10, reason);

            Assert.AreEqual((isGoods || isThing || isBack ? 0 : 10, isGoods ? 10 : 0, isThing ? 10 : 0), Day(0));
        }

        // AC-LED-02
        [Test]
        public void Day_Eight_PushesTheOldestOut()
        {
            for (int day = 1; day <= MoneyLedger.DayCount + 1; day++)
            {
                _wallet.Add(day, MoneyReason.Sale);
                if (day <= MoneyLedger.DayCount) _clock.StartDay();
            }

            Assert.AreEqual(MoneyLedger.DayCount + 1, _ledger.DayAgo(0).Earned);
            Assert.AreEqual(2, _ledger.DayAgo(MoneyLedger.DayCount - 1).Earned);
        }

        // AC-LED-03
        [Test]
        public void Capture_ReadBack_IsTheSame()
        {
            _wallet.Add(30, MoneyReason.Sale);
            _wallet.TrySpend(12, MoneyReason.Restock);
            _clock.StartDay();
            _wallet.Add(5, MoneyReason.Tip);
            _wallet.TrySpend(7, MoneyReason.Knock);

            string saved = _ledger.Capture();
            _ledger = Create();
            Assert.IsTrue(_ledger.TryRestore(saved, null));

            Assert.AreEqual((5, 0, 7), Day(0));
            Assert.AreEqual((30, 12, 0), Day(1));
            Assert.AreEqual((0, 0, 0), Day(2));

            // The next day still has its own page.
            _clock.StartDay();
            Assert.AreEqual((5, 0, 7), Day(1));
        }

        [TestCase("{}")]
        [TestCase("{\"v\":1}")]
        [TestCase("{\"v\":1,\"days\":[1,2]}")]
        [TestCase("no")]
        public void TryRestore_BrokenData_IsRefused(string json) => Assert.IsFalse(_ledger.TryRestore(json, null));

        // AC-LED-04
        [Test]
        public void MoneyBack_MoreThanWasSpentToday_StopsAtZero()
        {
            _wallet.TrySpend(60, MoneyReason.DecorPurchase);
            _wallet.Add(20, MoneyReason.Resale);
            Assert.AreEqual((0, 0, 40), Day(0));

            _wallet.Add(100, MoneyReason.Refund);

            Assert.AreEqual((0, 0, 0), Day(0));
        }

        private MoneyLedger Create()
        {
            var ledger = new MoneyLedger(_wallet, _clock, Json);
            ledger.SetNewGame();
            return ledger;
        }

        private (int, int, int) Day(int ago)
        {
            LedgerDay day = _ledger.DayAgo(ago);
            return (day.Earned, day.Goods, day.Things);
        }
    }
}
