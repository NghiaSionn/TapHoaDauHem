using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Money
{
    /// <summary>AC-1 to AC-4 of money story 001, AC-1 to AC-3 of money story 002.</summary>
    public class WalletTests
    {
        private static readonly ITuned<MoneyTuning> Tuning = new FakeTuned<MoneyTuning>(new MoneyTuning(60));

        private FakeLog _log;
        private List<MoneyChange> _changes;

        [SetUp]
        public void SetUp()
        {
            _log = new FakeLog();
            _changes = new List<MoneyChange>();
        }

        // AC-1

        [Test]
        public void Constructor_NewWallet_HasZeroBalanceAndDecorSpent()
        {
            var wallet = new Wallet(_log, Tuning, new JsonUtilityJson());

            Assert.AreEqual(0, wallet.Balance);
            Assert.AreEqual(0, wallet.DecorSpent);
        }

        [Test]
        public void TrySpend_ExactBalance_ReturnsTrueAndLeavesZero()
        {
            Wallet wallet = CreateWallet(36);

            bool isSpent = wallet.TrySpend(36, MoneyReason.Restock);

            Assert.IsTrue(isSpent);
            Assert.AreEqual(0, wallet.Balance);
        }

        [Test]
        public void TrySpend_MoreThanBalance_ReturnsFalseWithoutEventOrLog()
        {
            Wallet wallet = CreateWallet(24);
            Listen(wallet);

            bool isSpent = wallet.TrySpend(36, MoneyReason.Restock);

            Assert.IsFalse(isSpent);
            Assert.AreEqual(24, wallet.Balance);
            Assert.IsEmpty(_changes);
            Assert.IsEmpty(_log.Infos);
            Assert.IsEmpty(_log.Warnings);
            Assert.IsEmpty(_log.Errors);
        }

        [Test]
        public void TrySpend_AfterAdd_UsesTheAddedMoney()
        {
            Wallet wallet = CreateWallet(30);

            wallet.Add(10, MoneyReason.Sale);
            bool isSpent = wallet.TrySpend(36, MoneyReason.Restock);

            Assert.IsTrue(isSpent);
            Assert.AreEqual(4, wallet.Balance);
        }

        [Test]
        public void TrySpend_BeforeAdd_FailsAndAddStillCounts()
        {
            Wallet wallet = CreateWallet(30);

            bool isSpent = wallet.TrySpend(36, MoneyReason.Restock);
            wallet.Add(10, MoneyReason.Sale);

            Assert.IsFalse(isSpent);
            Assert.AreEqual(40, wallet.Balance);
        }

        [TestCase(10, false, 10)]
        [TestCase(12, true, 0)]
        public void TrySpend_RestockOfTwelve_SucceedsOnlyWithEnough(int balance, bool expected, int left)
        {
            Wallet wallet = CreateWallet(balance);

            bool isSpent = wallet.TrySpend(12, MoneyReason.Restock);

            Assert.AreEqual(expected, isSpent);
            Assert.AreEqual(left, wallet.Balance);
        }

        [Test]
        public void TrySpend_ThreeTimesInARow_ThirdFails()
        {
            Wallet wallet = CreateWallet(30);

            bool first = wallet.TrySpend(12, MoneyReason.Restock);
            bool second = wallet.TrySpend(12, MoneyReason.Restock);
            bool third = wallet.TrySpend(12, MoneyReason.Restock);

            Assert.IsTrue(first);
            Assert.IsTrue(second);
            Assert.IsFalse(third);
            Assert.AreEqual(6, wallet.Balance);
        }

        // AC-2

        [Test]
        public void Add_WithListener_RaisesOneEventWithTheChange()
        {
            Wallet wallet = CreateWallet(60);
            Listen(wallet);

            int added = wallet.Add(10, MoneyReason.Sale);

            Assert.AreEqual(10, added);
            AssertOneChange(60, 70, 10, MoneyReason.Sale);
        }

        [Test]
        public void Add_BalanceReadWhileListening_IsAlreadyNew()
        {
            Wallet wallet = CreateWallet(60);
            int seen = 0;
            wallet.BalanceChanged += _ => seen = wallet.Balance;

            wallet.Add(10, MoneyReason.Sale);

            Assert.AreEqual(70, seen);
        }

        [Test]
        public void TrySpend_WithListener_RaisesEventWithNegativeDelta()
        {
            Wallet wallet = CreateWallet(60);
            Listen(wallet);

            wallet.TrySpend(36, MoneyReason.Restock);

            AssertOneChange(60, 24, -36, MoneyReason.Restock);
        }

        [Test]
        public void AddAndTrySpend_NoListener_DoNotThrow()
        {
            var wallet = new Wallet(_log, Tuning, new JsonUtilityJson());

            Assert.DoesNotThrow(() => wallet.Add(10, MoneyReason.Sale));
            Assert.DoesNotThrow(() => wallet.TrySpend(10, MoneyReason.Restock));
        }

        [Test]
        public void AddAndTrySpend_WithListenerAfterWarmUp_DoNotAllocate()
        {
            Wallet wallet = CreateWallet(60);
            int calls = 0;
            wallet.BalanceChanged += _ => calls++;
            int added = 0;
            bool isSpent = false;
            TestDelegate addAndSpend = () =>
            {
                added = wallet.Add(10, MoneyReason.Sale);
                isSpent = wallet.TrySpend(10, MoneyReason.Restock);
            };
            addAndSpend();

            Assert.That(addAndSpend, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(10, added);
            Assert.IsTrue(isSpent);
            Assert.GreaterOrEqual(calls, 4);
        }

        // AC-3

        [TestCase(0)]
        [TestCase(-5)]
        [TestCase(int.MinValue)]
        public void Add_ZeroOrNegative_ReturnsZeroAndLogsOneError(int amount)
        {
            Wallet wallet = CreateWallet(50);
            Listen(wallet);

            int added = wallet.Add(amount, MoneyReason.Sale);

            Assert.AreEqual(0, added);
            Assert.AreEqual(50, wallet.Balance);
            Assert.IsEmpty(_changes);
            Assert.AreEqual(1, _log.Errors.Count);
        }

        [TestCase(0)]
        [TestCase(-5)]
        [TestCase(int.MinValue)]
        public void TrySpend_ZeroOrNegative_ReturnsFalseAndLogsOneError(int amount)
        {
            Wallet wallet = CreateWallet(50);
            Listen(wallet);

            bool isSpent = wallet.TrySpend(amount, MoneyReason.Restock);

            Assert.IsFalse(isSpent);
            Assert.AreEqual(50, wallet.Balance);
            Assert.IsEmpty(_changes);
            Assert.AreEqual(1, _log.Errors.Count);
        }

        // AC-4

        [Test]
        public void Add_PastTheCap_StopsAtTheCapAndWarns()
        {
            Wallet wallet = CreateWallet(9_999_990);
            Listen(wallet);

            int added = wallet.Add(20, MoneyReason.Sale);

            Assert.AreEqual(9, added);
            Assert.AreEqual(9_999_999, wallet.Balance);
            AssertOneChange(9_999_990, 9_999_999, 9, MoneyReason.Sale);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        [Test]
        public void Add_ExactlyToTheCap_DoesNotWarn()
        {
            Wallet wallet = CreateWallet(9_999_990);

            int added = wallet.Add(9, MoneyReason.Sale);

            Assert.AreEqual(9, added);
            Assert.AreEqual(9_999_999, wallet.Balance);
            Assert.IsEmpty(_log.Warnings);
        }

        [Test]
        public void Add_AtTheCap_ReturnsZeroWithoutEventAndWarns()
        {
            Wallet wallet = CreateWallet(9_999_999);
            Listen(wallet);

            int added = wallet.Add(1, MoneyReason.Sale);

            Assert.AreEqual(0, added);
            Assert.AreEqual(9_999_999, wallet.Balance);
            Assert.IsEmpty(_changes);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        [Test]
        public void Add_IntMaxValue_StopsAtTheCapWithoutOverflow()
        {
            Wallet wallet = CreateWallet(9_999_990);

            int added = wallet.Add(int.MaxValue, MoneyReason.Sale);

            Assert.AreEqual(9, added);
            Assert.AreEqual(9_999_999, wallet.Balance);
        }

        // Story 002, AC-1

        [Test]
        public void TrySpend_DecorPurchase_AddsThePriceToDecorSpent()
        {
            Wallet wallet = CreateWallet(100);

            bool isSpent = wallet.TrySpend(60, MoneyReason.DecorPurchase);

            Assert.IsTrue(isSpent);
            Assert.AreEqual(40, wallet.Balance);
            Assert.AreEqual(60, wallet.DecorSpent);
        }

        [Test]
        public void AddAndTrySpend_WithoutDecor_LeaveDecorSpent()
        {
            Wallet wallet = CreateWalletWithDecor(40, 60);

            wallet.Add(50, MoneyReason.Sale);
            wallet.TrySpend(12, MoneyReason.Restock);
            wallet.Add(10, MoneyReason.Refund);

            Assert.AreEqual(60, wallet.DecorSpent);
        }

        [Test]
        public void TrySpend_DecorPurchaseWithoutEnough_LeavesDecorSpent()
        {
            Wallet wallet = CreateWalletWithDecor(40, 60);

            bool isSpent = wallet.TrySpend(500, MoneyReason.DecorPurchase);

            Assert.IsFalse(isSpent);
            Assert.AreEqual(60, wallet.DecorSpent);
        }

        [Test]
        public void TrySpend_SecondDecorPurchase_AddsToDecorSpent()
        {
            Wallet wallet = CreateWalletWithDecor(40, 60);

            wallet.TrySpend(20, MoneyReason.DecorPurchase);

            Assert.AreEqual(80, wallet.DecorSpent);
        }

        // Story 002, AC-2

        [Test]
        public void Add_DecorRefund_GivesTheMoneyBackAndTakesItOffDecorSpent()
        {
            Wallet wallet = CreateWalletWithDecor(40, 60);
            Listen(wallet);

            wallet.Add(60, MoneyReason.Refund, isDecor: true);

            Assert.AreEqual(100, wallet.Balance);
            Assert.AreEqual(0, wallet.DecorSpent);
            AssertOneChange(40, 100, 60, MoneyReason.Refund);
        }

        [Test]
        public void Add_DecorRefundNearTheCap_TakesTheWholePriceOffDecorSpent()
        {
            Wallet wallet = CreateWalletWithDecor(9_999_990, 60);

            int added = wallet.Add(60, MoneyReason.Refund, isDecor: true);

            Assert.AreEqual(9, added);
            Assert.AreEqual(0, wallet.DecorSpent);
        }

        [Test]
        public void Add_DecorRefundAtTheCap_TakesThePriceOffDecorSpentWithoutEvent()
        {
            Wallet wallet = CreateWalletWithDecor(9_999_999, 60);
            Listen(wallet);

            int added = wallet.Add(60, MoneyReason.Refund, isDecor: true);

            Assert.AreEqual(0, added);
            Assert.IsEmpty(_changes);
            Assert.AreEqual(0, wallet.DecorSpent);
        }

        [TestCase(0)]
        [TestCase(-60)]
        public void Add_DecorZeroOrNegative_LeavesDecorSpentAndLogsOneError(int amount)
        {
            Wallet wallet = CreateWalletWithDecor(40, 60);

            wallet.Add(amount, MoneyReason.Refund, isDecor: true);

            Assert.AreEqual(60, wallet.DecorSpent);
            Assert.AreEqual(1, _log.Errors.Count);
        }

        [Test]
        public void Add_DecorRefundOfOneOfTwoItems_LeavesThePriceOfTheOther()
        {
            Wallet wallet = CreateWallet(100);
            wallet.TrySpend(60, MoneyReason.DecorPurchase);
            wallet.TrySpend(20, MoneyReason.DecorPurchase);

            wallet.Add(20, MoneyReason.Refund, isDecor: true);

            Assert.AreEqual(40, wallet.Balance);
            Assert.AreEqual(60, wallet.DecorSpent);
            Assert.IsEmpty(_log.Warnings);
        }

        [Test]
        public void Add_DecorWithAnotherReason_TakesItOffDecorSpent()
        {
            Wallet wallet = CreateWalletWithDecor(40, 60);

            wallet.Add(60, MoneyReason.Sale, isDecor: true);

            Assert.AreEqual(100, wallet.Balance);
            Assert.AreEqual(0, wallet.DecorSpent);
        }

        // Story 002, AC-3

        [Test]
        public void Add_DecorMoreThanDecorSpent_KeepsZeroAndLogsOneWarning()
        {
            Wallet wallet = CreateWalletWithDecor(40, 60);

            wallet.Add(90, MoneyReason.Refund, isDecor: true);

            Assert.AreEqual(130, wallet.Balance);
            Assert.AreEqual(0, wallet.DecorSpent);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        [Test]
        public void Add_DecorExactlyDecorSpent_DoesNotWarn()
        {
            Wallet wallet = CreateWalletWithDecor(40, 60);

            wallet.Add(60, MoneyReason.Refund, isDecor: true);

            Assert.AreEqual(0, wallet.DecorSpent);
            Assert.IsEmpty(_log.Warnings);
        }

        [Test]
        public void TrySpendAndAdd_DecorSpentReadWhileListening_IsAlreadyNew()
        {
            Wallet wallet = CreateWallet(100);
            var seen = new List<int>();
            wallet.BalanceChanged += _ => seen.Add(wallet.DecorSpent);

            wallet.TrySpend(60, MoneyReason.DecorPurchase);
            wallet.Add(60, MoneyReason.Refund, isDecor: true);

            CollectionAssert.AreEqual(new[] { 60, 0 }, seen);
        }

        [Test]
        public void Add_DecorPastTheCapAndDecorSpent_LogsTwoWarnings()
        {
            Wallet wallet = CreateWalletWithDecor(9_999_990, 60);

            int added = wallet.Add(90, MoneyReason.Refund, isDecor: true);

            Assert.AreEqual(9, added);
            Assert.AreEqual(9_999_999, wallet.Balance);
            Assert.AreEqual(0, wallet.DecorSpent);
            Assert.AreEqual(2, _log.Warnings.Count);
        }

        // The one place a test makes a wallet with money, so a new constructor argument changes one line.
        private Wallet CreateWallet(int balance)
        {
            var wallet = new Wallet(_log, Tuning, new JsonUtilityJson());
            wallet.Add(balance, MoneyReason.Sale);
            return wallet;
        }

        // A wallet that has bought decor for decorSpent and then holds balance.
        private Wallet CreateWalletWithDecor(int balance, int decorSpent)
        {
            Wallet wallet = CreateWallet(decorSpent);
            wallet.TrySpend(decorSpent, MoneyReason.DecorPurchase);
            wallet.Add(balance, MoneyReason.Sale);
            return wallet;
        }

        private void Listen(IWallet wallet) => wallet.BalanceChanged += _changes.Add;

        private void AssertOneChange(int oldBalance, int newBalance, int delta, MoneyReason reason)
        {
            Assert.AreEqual(1, _changes.Count);
            Assert.AreEqual(oldBalance, _changes[0].Old);
            Assert.AreEqual(newBalance, _changes[0].New);
            Assert.AreEqual(delta, _changes[0].Delta);
            Assert.AreEqual(reason, _changes[0].Reason);
        }
    }
}
