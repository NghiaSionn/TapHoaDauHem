using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Who helps at the counter, and who knocks. design/gdd/helpers.md.</summary>
    public class HelpersTests : IMoneyRecovery
    {
        private const string First = "help_first";
        private const float Wait = 3f, Speed = 0.5f;

        private readonly ScriptedRandom _random = new ScriptedRandom();
        private FakeSaveService _saves;
        private Wallet _wallet;
        private ShopLevel _level;
        private Helpers _helpers;
        private bool _wouldStrand;

        [SetUp]
        public void SetUp()
        {
            _random.Picks.Clear();
            _random.Value = 0.99f;
            _wouldStrand = false;
            _saves = new FakeSaveService { IsLoaded = true };
            _wallet = new Wallet(new FakeLog(), new FakeTuned<MoneyTuning>(new MoneyTuning(100000)), Json);
            _wallet.SetNewGame();
            _level = new ShopLevel(_saves, new FakeTuned<LevelTuning>(ShopLevelTests.Numbers()), Json);
            _helpers = Create();
        }

        [Test]
        public void LevelUp_HelperLevel_BringsTheFirstOneAndPutsThemAtTheCounter()
        {
            ShopLevelTests.Reach(_level, ShopLevelTests.HelperLevel - 1);
            Assert.AreEqual((0, false), (_helpers.KnownCount, _helpers.IsStaffed));

            ShopLevelTests.Reach(_level, ShopLevelTests.HelperLevel);

            Assert.AreEqual(First, _helpers.OnShift.Id);
            Assert.IsTrue(_helpers.IsStaffed);
            Assert.IsNotEmpty(_saves.Requests);
        }

        // An old shop is over the level when it loads, so nobody hears of a new level.
        [Test]
        public void WelcomeThePresent_Twice_BringsTheFirstOneOnce()
        {
            _level.RaiseTo(ShopLevelTests.HelperLevel);
            int met = 0;
            _helpers.Met += _ => met++;

            _helpers.WelcomeThePresent();
            _helpers.WelcomeThePresent();

            Assert.AreEqual((1, 1), (met, _helpers.KnownCount));
        }

        [Test]
        public void TryKnock_UntilNobodyIsLeft_BringsEachPersonOnceForThePricesOfTheList()
        {
            Open();
            var prices = new List<int>();
            var people = new List<string>();

            while (_helpers.CanKnock() == KnockAnswer.Ok)
            {
                int before = _wallet.Balance;
                Assert.AreEqual(KnockAnswer.Ok, _helpers.TryKnock(out HelperDef person));
                prices.Add(before - _wallet.Balance);
                people.Add(person.Id);
                Assert.AreSame(person, _helpers.OnShift);
            }

            CollectionAssert.AreEqual(new[] { 0, 300, 400, 500, 600, 700 }, prices);
            CollectionAssert.AllItemsAreUnique(people);
            Assert.AreEqual((KnockAnswer.AllKnown, 7), (_helpers.CanKnock(), _helpers.KnownCount));
        }

        [Test]
        public void TryKnock_WorstLuck_BringsTheFirstStarWithTheFourthKnock()
        {
            Open();
            var shown = new List<(int, float)>();
            var stars = new List<bool>();
            for (int i = 0; i < 6; i++)
            {
                shown.Add((_helpers.KnocksToStar, _helpers.StarChance));
                _helpers.TryKnock(out HelperDef person);
                stars.Add(person.IsStar);
            }

            CollectionAssert.AreEqual(new[] { false, false, false, true, false, true }, stars);

            // One plain person is left after the first star, so the second one comes with the second knock at the latest.
            CollectionAssert.AreEqual(new[] { (4, 0.2f), (3, 0.2f), (2, 0.2f), (1, 1f), (2, 0.2f), (1, 1f) }, shown);
        }

        [Test]
        public void TryKnock_BestLuck_ThenThereAreNoStarsToPromise()
        {
            Open();
            _random.Value = 0f;
            _helpers.TryKnock(out HelperDef one);
            _helpers.TryKnock(out HelperDef two);

            Assert.IsTrue(one.IsStar && two.IsStar);
            Assert.AreEqual((0, 0f), (_helpers.KnocksToStar, _helpers.StarChance));
            _helpers.TryKnock(out HelperDef three);
            Assert.IsFalse(three.IsStar);
        }

        [Test]
        public void TryKnock_MayNot_SaysWhyAndKeepsTheMoney()
        {
            Assert.AreEqual(KnockAnswer.NotYet, _helpers.TryKnock(out _));
            Open();
            _saves.IsLoaded = false;
            Assert.AreEqual(KnockAnswer.NotLoaded, _helpers.TryKnock(out _));
            _saves.IsLoaded = true;
            _wouldStrand = true;

            // The first one costs nothing, so it cannot strand anybody.
            Assert.AreEqual(KnockAnswer.Ok, _helpers.TryKnock(out _));
            int before = _wallet.Balance;
            Assert.AreEqual(KnockAnswer.WouldStrand, _helpers.TryKnock(out _));
            Assert.AreEqual(before, _wallet.Balance);
            _wallet.TrySpend(before - 299, MoneyReason.DecorPurchase);
            Assert.AreEqual(KnockAnswer.NotEnoughMoney, _helpers.TryKnock(out HelperDef person));
            Assert.IsNull(person);
        }

        [Test]
        public void SetOnShift_KnownStrangerAndNobody_ChangesOnlyForAKnownOne()
        {
            Open();
            int changes = 0;
            _helpers.ShiftChanged += () => changes++;

            _helpers.SetOnShift("help_stranger");
            _helpers.SetOnShift(First);
            Assert.AreEqual((First, 0), (_helpers.OnShift.Id, changes));

            _helpers.SetOnShift(null);
            Assert.AreEqual((false, 1), (_helpers.IsStaffed, changes));
            _helpers.SetOnShift(First);
            Assert.IsTrue(_helpers.IsStaffed);
        }

        [Test]
        public void Save_AndLoad_KeepsPeopleShiftPriceAndLuck()
        {
            Open();
            _helpers.TryKnock(out _);
            _helpers.TryKnock(out _);
            _helpers.SetOnShift(null);
            string saved = _helpers.Capture();

            Helpers loaded = Create();
            Assert.IsTrue(loaded.TryRestore(saved, new LoadReport()));

            Assert.AreEqual(saved, loaded.Capture());
            Assert.AreEqual(
                (3, (HelperDef)null, 400, 2), (loaded.KnownCount, loaded.OnShift, loaded.NextPrice, loaded.KnocksToStar));
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"v\":2,\"known\":[]}")]
        public void TryRestore_StrangeText_SaysNo(string json) =>
            Assert.IsFalse(_helpers.TryRestore(json, new LoadReport()));

        // Somebody of a later version is kept, but never works and does not count.
        [Test]
        public void TryRestore_StrangeNumbers_KeepsWhatMakesSense()
        {
            Assert.IsTrue(_helpers.TryRestore(
                "{\"v\":1,\"known\":[\"help_later\",\"help_first\",\"help_first\"],\"on_shift\":\"help_later\",\"knocks\":-3,\"since_star\":-1}",
                new LoadReport()));

            Assert.AreEqual((1, (HelperDef)null, false, 0), (_helpers.KnownCount, _helpers.OnShift, _helpers.IsStaffed, _helpers.NextPrice));
            StringAssert.Contains("help_later", _helpers.Capture());
        }

        // The guest waits, then half as fast as the shopkeeper: 0.4 s for a unit and 0.3 s to close.
        [Test]
        public void Checkout_ShopkeeperAway_TheHelperServesAfterTheWaitAtHalfTheSpeed()
        {
            CustomerRig rig = Shop();
            double from = rig.Now;

            rig.Until(() => rig.Checkout.IsHelperServing);
            Assert.AreEqual(from + Wait, rig.Now, 0.051);
            Assert.IsFalse(rig.Checkout.IsServing);

            rig.Until(() => rig.Customers.WaitingCount == 0);
            Assert.AreEqual(from + Wait + 0.4 + 0.3, rig.Now, 0.11);
            Assert.AreEqual(1, rig.Take("paid").Length);
        }

        [Test]
        public void Checkout_ShopkeeperComes_TakesOverInTheSameFrameAndKeepsWhatIsScanned()
        {
            CustomerRig rig = Shop();
            var byHelper = new List<bool>();
            rig.Checkout.ItemScanned += item => byHelper.Add(item.IsByHelper);
            rig.Until(() => byHelper.Count == 1);

            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick(0f);

            Assert.AreEqual((true, false), (rig.Checkout.IsServing, rig.Checkout.IsHelperServing));
            rig.Until(() => rig.Customers.WaitingCount == 0);
            CollectionAssert.AreEqual(new[] { true }, byHelper);
        }

        [Test]
        public void Checkout_ClockStandsOrNobodyWorks_TheGuestWaits()
        {
            CustomerRig rig = Shop();
            rig.Clock.AddPause(PauseReason.Decor);
            rig.Run(10);
            Assert.IsFalse(rig.Checkout.IsHelperServing);
            rig.Clock.RemovePause(PauseReason.Decor);

            _helpers.SetOnShift(null);
            rig.Run(10);
            Assert.IsFalse(rig.Checkout.IsHelperServing);
            Assert.AreEqual(1, rig.Customers.WaitingCount);
        }

        internal static HelperTuning Numbers() => new HelperTuning(
            Wait, Speed, 0.2f, 4, 2f, new[] { 0, 300, 400, 500, 600, 700 },
            new[] { "first", "a", "b", "c", "d", "star_1", "star_2" }
                .Select(name => new HelperDef("help_" + name, name, "Hi", name.StartsWith("star"))).ToArray());

        bool IMoneyRecovery.CanBuyDecor(int price) => !_wouldStrand;

        void IMoneyRecovery.ApplySafetyNet() { }

        private static IJson Json => new Game.App.JsonUtilityJson();

        private Helpers Create() => new Helpers(
            _wallet, this, _saves, _level, _random, new FakeTuned<HelperTuning>(Numbers()), Json);

        private void Open()
        {
            _level.RaiseTo(ShopLevelTests.KnockLevel);
            _helpers.WelcomeThePresent();
        }

        // Somebody just came to a stop at the counter, and the shopkeeper is away.
        private CustomerRig Shop()
        {
            Open();
            var rig = new CustomerRig();
            rig.Checkout.LetHelp(_helpers);
            rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => rig.Customers.TryGetReady(out _));
            return rig;
        }
    }
}
