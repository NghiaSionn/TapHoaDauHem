using System;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Money
{
    /// <summary>AC-1 to AC-4 of money story 003, with the JSON code of the game.</summary>
    public class WalletSaveTests
    {
        private const int StartMoney = 60;
        private const int Cap = 9_999_999;

        private FakeLog _log;
        private FakeTuned<MoneyTuning> _tuning;

        [SetUp]
        public void SetUp()
        {
            _log = new FakeLog();
            _tuning = new FakeTuned<MoneyTuning>(new MoneyTuning(StartMoney));
        }

        // Story 003, AC-1

        [Test]
        public void SetNewGame_Wallet_HasStartMoneyAndNoDecorSpent()
        {
            Wallet wallet = Load(70, 60);

            wallet.SetNewGame();

            AssertState(wallet, 60, 0);
        }

        [Test]
        public void StartMoney_ChangedAfterConstruction_IsReadAtEachUse()
        {
            Wallet wallet = Load(70, 60);
            _tuning.Value = new MoneyTuning(75);

            wallet.SetNewGame();
            Assert.AreEqual(75, wallet.Balance);

            _tuning.Value = new MoneyTuning(76);
            wallet.SetDamaged();
            Assert.AreEqual(76, wallet.Balance);

            _tuning.Value = new MoneyTuning(77);
            Restore(wallet, "{\"v\":1,\"decor_spent\":0}");
            Assert.AreEqual(77, wallet.Balance);
        }

        [Test]
        public void SaveSection_Wallet_HasTheKeyAndOrderOfTheSaveFile()
        {
            ISaveSection section = CreateWallet();

            Assert.AreEqual("money", section.Key);
            Assert.AreEqual(10, section.LoadOrder);
            Assert.IsFalse(section.CanRestoreFromBackup);
        }

        [TestCase(123, 60)]
        [TestCase(0, 0)]
        [TestCase(Cap, Cap)]
        [TestCase(0, Cap)]
        [TestCase(Cap, 0)]
        public void CaptureThenTryRestore_AnotherWallet_HasTheSameNumbers(int balance, int decorSpent)
        {
            Wallet saved = Load(balance, decorSpent);
            Wallet loaded = Load(70, 61);

            string json = saved.Capture();
            bool isRestored = loaded.TryRestore(json, new LoadReport());

            Assert.IsTrue(isRestored);
            AssertState(loaded, balance, decorSpent);
            AssertState(saved, balance, decorSpent);
            Assert.IsEmpty(_log.Warnings);
        }

        [Test]
        public void Capture_AfterPlaying_WritesTheNumbersOfNow()
        {
            Wallet wallet = Load(100, 60);
            wallet.TrySpend(30, MoneyReason.DecorPurchase);

            Assert.AreEqual("{\"v\":1,\"balance\":70,\"decor_spent\":90,\"paid_packs\":[]}", wallet.Capture());
        }

        // Story 003, AC-2

        [TestCase("-40", 0)]
        [TestCase("-1", 0)]
        [TestCase("20000000", Cap)]
        [TestCase("10000000", Cap)]
        public void TryRestore_BalanceOutOfRange_IsClampedWithOneWarning(string balance, int expected)
        {
            Wallet wallet = Load(70, 60);

            Assert.IsTrue(Restore(wallet, $"{{\"v\":1,\"balance\":{balance},\"decor_spent\":0}}"));

            Assert.AreEqual(expected, wallet.Balance);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        [Test]
        public void TryRestore_BalanceMissing_IsStartMoneyWithOneWarning()
        {
            Wallet wallet = Load(70, 60);

            Assert.IsTrue(Restore(wallet, "{\"v\":1,\"decor_spent\":0}"));

            Assert.AreEqual(StartMoney, wallet.Balance);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        // An accepted limit of JsonUtility, ADR-0004: a wrong type reads as 0 and nobody is told.
        [Test]
        public void TryRestore_BalanceIsText_ReadsAsZeroWithoutWarning()
        {
            Wallet wallet = Load(70, 60);

            Assert.IsTrue(Restore(wallet, "{\"v\":1,\"balance\":\"abc\",\"decor_spent\":0}"));

            Assert.AreEqual(0, wallet.Balance);
            Assert.IsEmpty(_log.Warnings);
        }

        [Test]
        public void TryRestore_BothNumbersBad_LogsTwoWarnings()
        {
            Wallet wallet = Load(70, 60);

            Assert.IsTrue(Restore(wallet, "{\"v\":1,\"balance\":-40,\"decor_spent\":-30}"));

            AssertState(wallet, 0, 0);
            Assert.AreEqual(2, _log.Warnings.Count);
        }

        // Story 003, AC-3

        [TestCase(",\"decor_spent\":-30")]
        [TestCase(",\"decor_spent\":-1")]
        [TestCase(",\"decor_spent\":10000000")]
        [TestCase("")]
        public void TryRestore_DecorSpentUnusable_IsZeroAndReportedAsUnknown(string decorField)
        {
            Wallet wallet = Load(70, 60);

            Assert.IsTrue(Restore(wallet, $"{{\"v\":1,\"balance\":100{decorField}}}"));

            AssertState(wallet, 100, 0);
            AssertSavedDecorSpent(wallet, false, 0);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        [TestCase(0)]
        [TestCase(210)]
        [TestCase(Cap)]
        public void TryGetSavedDecorSpent_GoodNumber_GivesItEachTimeWithoutLog(int decorSpent)
        {
            Wallet wallet = Load(100, decorSpent);

            AssertSavedDecorSpent(wallet, true, decorSpent);
            AssertSavedDecorSpent(wallet, true, decorSpent);
            Assert.AreEqual(decorSpent, wallet.DecorSpent);
            Assert.IsEmpty(_log.Warnings);
        }

        [Test]
        public void SetDecorSpent_Number_ReplacesOnlyDecorSpent()
        {
            Wallet wallet = Load(100, 210);

            wallet.SetDecorSpent(130);

            AssertState(wallet, 100, 130);
            AssertSavedDecorSpent(wallet, true, 210);
            Assert.IsEmpty(_log.Warnings);
        }

        [Test]
        public void SetDecorSpent_Negative_IsZeroWithOneWarning()
        {
            Wallet wallet = Load(100, 210);

            wallet.SetDecorSpent(-1);

            AssertState(wallet, 100, 0);
            Assert.AreEqual(1, _log.Warnings.Count);
        }

        // Story 003, AC-4

        [TestCase(null)]
        [TestCase("")]
        [TestCase("abc")]
        [TestCase("{\"v\":1,\"balance\":5,\"decor_")]
        [TestCase("{}")]
        [TestCase("{\"balance\":5,\"decor_spent\":5}")]
        [TestCase("{\"v\":0,\"balance\":5,\"decor_spent\":5}")]
        [TestCase("{\"v\":2,\"balance\":5,\"decor_spent\":5}")]
        public void TryRestore_UnreadableOrUnknownVersion_ReturnsFalseAndChangesNothing(string json)
        {
            Wallet wallet = Load(70, 60);

            Assert.IsFalse(Restore(wallet, json));

            AssertState(wallet, 70, 60);
            AssertSavedDecorSpent(wallet, true, 60);
        }

        [Test]
        public void SetDamagedThenSetNewGame_LoadedWallet_StartsOver()
        {
            Wallet wallet = Load(70, 60);

            wallet.SetDamaged();

            AssertState(wallet, StartMoney, 0);
            AssertSavedDecorSpent(wallet, false, 0);

            wallet.SetNewGame();

            AssertState(wallet, StartMoney, 0);
            AssertSavedDecorSpent(wallet, true, 0);
        }

        [Test]
        public void LoadCommands_WithListener_RaiseNoEvent()
        {
            Wallet wallet = Load(70, 60);
            int events = 0;
            wallet.BalanceChanged += _ => events++;

            Assert.IsTrue(Restore(wallet, "{\"v\":1,\"balance\":123,\"decor_spent\":210}"));
            Assert.IsFalse(Restore(wallet, "abc"));
            wallet.SetDecorSpent(130);
            wallet.SetDamaged();
            Restore(wallet, "{\"v\":1,\"balance\":-40,\"decor_spent\":-30}");
            wallet.SetNewGame();

            Assert.AreEqual(0, events);
        }

        [TestCase("log")]
        [TestCase("tuning")]
        [TestCase("json")]
        public void Constructor_NullParameter_ThrowsWithItsName(string missing)
        {
            var exception = Assert.Throws<ArgumentNullException>(() => new Wallet(
                missing == "log" ? null : _log,
                missing == "tuning" ? null : _tuning,
                missing == "json" ? null : new JsonUtilityJson()));

            Assert.AreEqual(missing, exception.ParamName);
        }

        private Wallet CreateWallet() => new Wallet(_log, _tuning, new JsonUtilityJson());

        /// <summary>Returns a wallet that loaded these numbers.</summary>
        private Wallet Load(int balance, int decorSpent)
        {
            Wallet wallet = CreateWallet();
            Assert.IsTrue(Restore(wallet, $"{{\"v\":1,\"balance\":{balance},\"decor_spent\":{decorSpent}}}"));
            return wallet;
        }

        private static bool Restore(Wallet wallet, string json) => wallet.TryRestore(json, new LoadReport());

        private static void AssertState(Wallet wallet, int balance, int decorSpent)
        {
            Assert.AreEqual(balance, wallet.Balance);
            Assert.AreEqual(decorSpent, wallet.DecorSpent);
        }

        private static void AssertSavedDecorSpent(IWalletLoad wallet, bool isKnown, int amount)
        {
            Assert.AreEqual(isKnown, wallet.TryGetSavedDecorSpent(out int saved));
            Assert.AreEqual(amount, saved);
        }
    }
}
