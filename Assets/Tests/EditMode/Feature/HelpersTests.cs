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
        private const int SkillStep = 5;
        private const string First = "help_first";
        internal const float WalkSpeed = 2f, OrderTime = 5f;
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

            Assert.AreEqual(First, _helpers.At(HelperRole.Counter).Id);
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
                Assert.AreSame(person, _helpers.At(HelperRole.Counter));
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
        public void SetRole_KnownStrangerAndNobody_ChangesOnlyForAKnownOne()
        {
            Open();
            int changes = 0;
            _helpers.ShiftChanged += () => changes++;

            _helpers.SetRole("help_stranger", HelperRole.Counter);
            _helpers.SetRole(First, HelperRole.Counter);
            Assert.AreEqual((First, 0), (_helpers.At(HelperRole.Counter).Id, changes));

            _helpers.SetRole(Cashier, HelperRole.Resting);
            Assert.AreEqual((false, 1), (_helpers.IsStaffed, changes));
            _helpers.SetRole(First, HelperRole.Counter);
            Assert.IsTrue(_helpers.IsStaffed);
        }

        [Test]
        public void Save_AndLoad_KeepsPeopleShiftPriceAndLuck()
        {
            Open();
            _helpers.TryKnock(out _);
            _helpers.TryKnock(out _);
            _helpers.SetRole(Cashier, HelperRole.Resting);
            string saved = _helpers.Capture();

            Helpers loaded = Create();
            Assert.IsTrue(loaded.TryRestore(saved, new LoadReport()));

            Assert.AreEqual(saved, loaded.Capture());
            Assert.AreEqual(
                (3, (HelperDef)null, 400, 2), (loaded.KnownCount, loaded.At(HelperRole.Counter), loaded.NextPrice, loaded.KnocksToStar));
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

            Assert.AreEqual((1, (HelperDef)null, false, 0), (_helpers.KnownCount, _helpers.At(HelperRole.Counter), _helpers.IsStaffed, _helpers.NextPrice));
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

            _helpers.SetRole(Cashier, HelperRole.Resting);
            rig.Run(10);
            Assert.IsFalse(rig.Checkout.IsHelperServing);
            Assert.AreEqual(1, rig.Customers.WaitingCount);
        }

        [Test]
        public void LevelUp_NewWork_GoesToThoseWhoRest()
        {
            Open();
            _helpers.TryKnock(out HelperDef second);
            _helpers.TryKnock(out HelperDef third);
            _helpers.SetRole(First, HelperRole.Shelves);
            Assert.AreEqual(HelperRole.Resting, _helpers.RoleOf(First));

            ShopLevelTests.Reach(_level, ShopLevelTests.OrdersLevel);

            Assert.AreEqual(third, _helpers.At(HelperRole.Counter));
            CollectionAssert.AreEquivalent(
                new[] { First, second.Id }, new[] { _helpers.At(HelperRole.Shelves).Id, _helpers.At(HelperRole.Orders).Id });
        }

        [Test]
        public void TryKnock_WorkThatNobodyDoes_GoesToTheNewOne()
        {
            Open();
            _level.RaiseTo(ShopLevelTests.OrdersLevel);

            _helpers.TryKnock(out HelperDef second);
            _helpers.TryKnock(out HelperDef third);
            _helpers.TryKnock(out HelperDef fourth);

            Assert.AreEqual(second, _helpers.At(HelperRole.Shelves));
            Assert.AreEqual(third, _helpers.At(HelperRole.Orders));
            Assert.AreEqual((fourth, HelperRole.Resting), (_helpers.At(HelperRole.Counter), _helpers.RoleOf(First)));
        }

        [Test]
        public void SendOn_ManyTaps_GoesThroughTheFreeWorkAndThenRests()
        {
            Open();
            _level.RaiseTo(ShopLevelTests.OrdersLevel);
            _helpers.TryKnock(out HelperDef second);
            var roles = new List<HelperRole>();

            for (int i = 0; i < 4; i++)
            {
                _helpers.SendOn(First);
                roles.Add(_helpers.RoleOf(First));
            }

            CollectionAssert.AreEqual(
                new[] { HelperRole.Orders, HelperRole.Resting, HelperRole.Counter, HelperRole.Orders }, roles);
            Assert.AreEqual(second, _helpers.At(HelperRole.Shelves));
        }

        [Test]
        public void SendOn_EverybodyHasWork_TakesTheCounter()
        {
            Open();
            _helpers.TryKnock(out HelperDef second);

            _helpers.SendOn(First);

            Assert.AreEqual((HelperRole.Counter, HelperRole.Resting), (_helpers.RoleOf(First), _helpers.RoleOf(second.Id)));
        }

        // A file from before there was more than the counter: nobody has to find the new work in the book.
        [Test]
        public void WelcomeThePresent_OldFile_GivesTheNewWorkOnce()
        {
            _level.RaiseTo(ShopLevelTests.OrdersLevel);
            Assert.IsTrue(_helpers.TryRestore(
                "{\"v\":1,\"known\":[\"help_first\",\"help_a\",\"help_b\"],\"on_shift\":\"help_a\",\"knocks\":2,\"since_star\":2}",
                new LoadReport()));

            _helpers.WelcomeThePresent();

            Assert.AreEqual(
                (HelperRole.Shelves, HelperRole.Counter, HelperRole.Orders),
                (_helpers.RoleOf(First), _helpers.RoleOf("help_a"), _helpers.RoleOf("help_b")));

            _helpers.SetRole("help_b", HelperRole.Resting);
            Helpers loaded = Create();
            Assert.IsTrue(loaded.TryRestore(_helpers.Capture(), new LoadReport()));
            loaded.WelcomeThePresent();
            Assert.AreEqual((HelperRole.Resting, HelperRole.Shelves), (loaded.RoleOf("help_b"), loaded.RoleOf(First)));
        }

        // design/gdd/helpers.md, AC 6.
        [Test]
        public void AddWork_ReachesAStep_IsFasterInEveryRoleAndAfterALoad()
        {
            Open();
            string id = Cashier;
            var better = new List<string>();
            _helpers.GotBetter += person => better.Add(person.Id);

            for (int i = 0; i < SkillStep - 1; i++) _helpers.AddWork(HelperRole.Counter);
            _helpers.AddScan(default);
            Assert.AreEqual((0, Speed), (_helpers.SkillOf(id), _helpers.Speed), "the player scanned the last one");

            _helpers.AddWork(HelperRole.Counter);
            Assert.AreEqual(1, _helpers.SkillOf(id));
            Assert.AreEqual(Speed * 1.1f, _helpers.Speed, 0.001f);
            CollectionAssert.AreEqual(new[] { id }, better);

            Helpers loaded = Create();
            Assert.IsTrue(loaded.TryRestore(_helpers.Capture(), new LoadReport()));
            Assert.AreEqual(1, loaded.SkillOf(id));
            Assert.AreEqual(1, loaded.WorkingCount);
            loaded.SetRole(id, HelperRole.Resting);
            Assert.AreEqual((1, 1f, Speed, 0), (loaded.SkillOf(id), loaded.PaceOf(HelperRole.Counter), loaded.Speed, loaded.WorkingCount));
        }

        [Test]
        public void AddWork_NobodyThere_DoesNothing()
        {
            _helpers.AddWork(HelperRole.Orders);

            Assert.AreEqual(0, _helpers.SkillOf(First));
        }

        internal static HelperTuning Numbers() => new HelperTuning(
            Wait, Speed, 0.2f, 4, 2f, WalkSpeed, OrderTime, new[] { 0, 300, 400, 500, 600, 700 },
            new[] { "first", "a", "b", "c", "d", "star_1", "star_2" }
                .Select(name => new HelperDef("help_" + name, name, "Hi", name.StartsWith("star"))).ToArray(),
            new[] { SkillStep, 3 * SkillStep });

        bool IMoneyRecovery.CanBuyDecor(int price) => !_wouldStrand;

        void IMoneyRecovery.ApplySafetyNet() { }

        private string Cashier => _helpers.At(HelperRole.Counter).Id;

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
