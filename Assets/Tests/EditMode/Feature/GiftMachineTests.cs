using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The gift machine and its card. design/gdd/gift-machine.md.</summary>
    public class GiftMachineTests : IMoneyRecovery
    {
        private const int Price = 80;
        private const int CommonShells = 1, RareShells = 3, EpicShells = 10, ShellsPerTurn = 10;
        private const int RareWithin = 10, EpicWithin = 40;

        // What the random number must be for each rarity.
        private const float RollEpic = 0.03f, RollRare = 0.1f, RollCommon = 0.9f;

        private readonly FakeSaveService _saves = new FakeSaveService();
        private readonly FakeLog _log = new FakeLog();
        private readonly ScriptedRandom _random = new ScriptedRandom();
        private ItemCatalog _catalog;
        private Wallet _wallet;
        private ShopLayout _layout;
        private GiftMachine _machine;
        private bool _canAfford;

        [SetUp]
        public void SetUp()
        {
            _saves.IsLoaded = true;
            _saves.Requests.Clear();
            _random.Picks.Clear();
            _random.Value = RollCommon;
            _canAfford = true;
            _catalog = Toys(common: 3, rare: 2, epic: 1);
            _wallet = new Wallet(_log, new FakeTuned<MoneyTuning>(new MoneyTuning(1000)), new JsonUtilityJson());
            _wallet.SetNewGame();
            _layout = new ShopLayout(
                new[] { MapSamples.Build(MapSamples.Tier1()) }, _catalog, new FakeTuned<SharedTuning>(LayoutRig.Numbers()),
                new JsonUtilityJson(), _log);
            _layout.SetNewGame();
            _machine = Machine(_random);
            _machine.SetNewGame();
        }

        // AC-GIFT-01.
        [Test]
        public void TryTurn_FirstTime_TakesTheFreeTicketAndPutsTheToyInTheTray()
        {
            Assert.AreEqual(GiftPay.Ticket, _machine.NextPay);

            Assert.AreEqual(GiftAnswer.Ok, _machine.TryTurn(out GiftInfo gift));

            Assert.AreEqual(("decor_common_a", DecorRarity.Common, true, 0), (gift.DecorId, gift.Rarity, gift.IsNew, gift.Shells));
            Assert.AreEqual(1000, _wallet.Balance);
            Assert.AreEqual((0, 1), (_machine.Tickets, _machine.FoundCount));
            TrayItem toy = _layout.Tray.Single();
            Assert.AreEqual(("decor_common_a", 0), (toy.DecorId, toy.PricePaid));
            CollectionAssert.AreEqual(new[] { SaveReason.MoneySpent }, _saves.Requests);
        }

        // AC-GIFT-02.
        [Test]
        public void TryTurn_WithoutATicket_CostsMoneyThatIsNotForGoods()
        {
            var reasons = new List<(int, MoneyReason)>();
            _wallet.BalanceChanged += change => reasons.Add((change.Delta, change.Reason));
            Turn(RollCommon);

            Turn(RollCommon, 1);

            CollectionAssert.AreEqual(new[] { (-Price, MoneyReason.GiftTurn) }, reasons);
        }

        // AC-GIFT-03: 10 shells are a turn, and they go before money.
        [Test]
        public void TryTurn_ToyThatThePlayerHas_GivesShellsThatPayTheNextTurn()
        {
            Turn(RollEpic);

            GiftInfo again = Turn(RollEpic);

            Assert.AreEqual((false, EpicShells), (again.IsNew, again.Shells));
            Assert.AreEqual(1, _layout.Tray.Count);
            Assert.AreEqual(GiftPay.Shells, _machine.NextPay);
            int money = _wallet.Balance;
            Assert.AreEqual(GiftPay.Shells, Turn(RollCommon).Pay);
            Assert.AreEqual((money, EpicShells - ShellsPerTurn), (_wallet.Balance, _machine.Shells));
        }

        // AC-GIFT-04: a second try, so the last toys do not take for ever.
        [Test]
        public void TryTurn_ToyThatThePlayerHas_IsPickedOnceMore()
        {
            Turn(RollCommon, 0);

            Assert.AreEqual("decor_common_c", Turn(RollCommon, 0, 2).DecorId);
            Assert.AreEqual((false, CommonShells), Pick(Turn(RollCommon, 0, 0)));
        }

        // AC-GIFT-05.
        [Test]
        public void TryTurn_OnlyBadLuck_GivesARareAndAnEpicToyInTime()
        {
            _wallet.Add(10000, MoneyReason.Sale);
            var seen = new List<DecorRarity>();
            for (int i = 0; i < EpicWithin; i++)
            {
                Assert.AreEqual(RareWithin - i % RareWithin, _machine.TurnsToRare);
                Assert.AreEqual(EpicWithin - i, _machine.TurnsToEpic);
                seen.Add(Turn(RollCommon).Rarity);
            }

            for (int i = 0; i < EpicWithin; i++)
            {
                DecorRarity expected = i == EpicWithin - 1 ? DecorRarity.Epic
                    : i % RareWithin == RareWithin - 1 ? DecorRarity.Rare
                    : DecorRarity.Common;
                Assert.AreEqual(expected, seen[i], "turn " + (i + 1));
            }

            Assert.AreEqual((RareWithin, EpicWithin), (_machine.TurnsToRare, _machine.TurnsToEpic));
        }

        // AC-GIFT-06: the card tells the truth. The promises make rare toys come a little more often, never less.
        [Test]
        public void TryTurn_ManyTimes_IsAtLeastAsGoodAsTheCardSays()
        {
            const int turns = 20000;
            _catalog = Toys(common: 3, rare: 2, epic: 1);
            var count = new int[4];
            _machine = Machine(new SeededRandom(5));
            _machine.SetNewGame();
            _wallet.Add(turns * Price, MoneyReason.Sale);
            _machine.Turned += gift => count[(int)gift.Rarity]++;

            // With everything found the list starts again, so the machine never runs out.
            for (int i = 0; i < turns; i++)
            {
                if (_machine.HasAll) _machine.TryRestore(Save(tickets: 0), new LoadReport());
                while (_layout.Tray.Count > 0) _layout.RemoveFromTray(0);
                Assert.AreEqual(GiftAnswer.Ok, _machine.TryTurn(out _));
            }

            Assert.That(count[(int)DecorRarity.Rare] / (float)turns, Is.InRange(0.21f, 0.26f));
            Assert.That(count[(int)DecorRarity.Epic] / (float)turns, Is.InRange(0.038f, 0.056f));
        }

        // AC-GIFT-07.
        [Test]
        public void TryTurn_NotPossible_TakesNothing()
        {
            Turn(RollCommon);
            _canAfford = false;
            Assert.AreEqual(GiftAnswer.WouldStrand, _machine.TryTurn(out _));

            _wallet.TrySpend(_wallet.Balance - Price + 1, MoneyReason.Restock);
            Assert.AreEqual(GiftAnswer.NotEnoughMoney, _machine.TryTurn(out _));

            _saves.IsLoaded = false;
            Assert.AreEqual(GiftAnswer.NotLoaded, _machine.TryTurn(out _));

            Assert.AreEqual((Price - 1, 1, 0), (_wallet.Balance, _machine.FoundCount, _machine.Shells));
        }

        // AC-GIFT-08.
        [Test]
        public void TryTurn_EveryToyFound_SaysSo()
        {
            Assert.IsTrue(_machine.TryRestore(Save(3, _catalog.Prizes.Select(toy => toy.Id).ToArray()), new LoadReport()));

            Assert.IsTrue(_machine.HasAll);
            Assert.AreEqual(GiftAnswer.AllFound, _machine.TryTurn(out _));
            Assert.AreEqual(3, _machine.Tickets);
        }

        // AC-GIFT-09.
        [Test]
        public void Save_AndLoad_KeepsEverything()
        {
            Turn(RollEpic);
            Turn(RollEpic);
            Turn(RollCommon);
            _machine.AddTicket();
            string saved = _machine.Capture();

            GiftMachine loaded = Machine(_random);
            Assert.IsTrue(loaded.TryRestore(saved, new LoadReport()));

            Assert.AreEqual(saved, loaded.Capture());
            Assert.AreEqual((1, 2, RareWithin - 1), (loaded.Tickets, loaded.FoundCount, loaded.TurnsToRare));
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"v\":2,\"found\":[]}")]
        public void TryRestore_StrangeText_SaysNo(string json) =>
            Assert.IsFalse(_machine.TryRestore(json, new LoadReport()));

        // AC-GIFT-10: the toys are in the layout, so they are not lost with the section.
        [Test]
        public void SetDamaged_ToysInTheShop_CountAsFound()
        {
            Turn(RollEpic);
            Turn(RollCommon);
            Assert.IsTrue(_layout.PlaceFromTray(0, new Cell(5, 5), Facing.Deg0).Ok);

            _machine.SetDamaged();

            Assert.AreEqual(2, _machine.FoundCount);
            Assert.IsTrue(_machine.HasFound("decor_epic_a"));
        }

        // AC-GIFT-11: the card, from the ring to the open egg.
        [Test]
        public void Screen_FromTheButtonToTheOpenEgg_GoesThroughItsPages()
        {
            var time = new FakeRealTime();
            var spots = new Rings();
            var screen = new GiftScreen(
                _machine, spots, new DecorSession(), time, new FakeTuned<GiftTuning>(Numbers()), new FakeComfort());
            var pages = new List<GiftPage>();
            screen.PageChanged += pages.Add;

            screen.Push();
            Assert.IsEmpty(pages);
            spots.Activate(SpotKind.Computer);
            Assert.IsFalse(screen.IsOpen);
            spots.Activate(SpotKind.GiftMachine);
            screen.Push();
            screen.Push();
            time.RealTime += 1d;
            screen.Tick();
            Assert.AreEqual(0.5f, screen.Progress, 0.001f);
            time.RealTime += 1d;
            screen.Tick();
            screen.GoOn();
            spots.Exit(SpotKind.GiftMachine);

            CollectionAssert.AreEqual(
                new[] { GiftPage.Ready, GiftPage.Turning, GiftPage.Opened, GiftPage.Ready, GiftPage.Closed }, pages);
            Assert.AreEqual(1, _machine.FoundCount);
        }

        [Test]
        public void Screen_NotEnoughMoney_StaysAndShakes()
        {
            Turn(RollCommon);
            _wallet.TrySpend(_wallet.Balance, MoneyReason.Restock);
            var spots = new Rings();
            var time = new FakeRealTime { RealTime = 7d };
            var screen = new GiftScreen(
                _machine, spots, new DecorSession(), time, new FakeTuned<GiftTuning>(Numbers()), new FakeComfort());
            var answers = new List<GiftAnswer>();
            screen.Rejected += answers.Add;
            spots.Activate(SpotKind.GiftMachine);

            screen.Push();

            Assert.AreEqual(GiftPage.Ready, screen.Page);
            Assert.AreEqual(7d, screen.RejectedAt);
            CollectionAssert.AreEqual(new[] { GiftAnswer.NotEnoughMoney }, answers);
        }

        [TestCase(0.9f, 0.2f, 10, 40, false)]
        [TestCase(0.21f, 0.04f, 10, 40, true)]
        public void Check_Chances_MustFitTogether(float rare, float epic, int rareWithin, int epicWithin, bool isFine)
        {
            var problems = new List<DataProblem>();
            GiftTuning.Check(Numbers(rare, epic, rareWithin, epicWithin), "asset", problems);

            Assert.AreEqual(isFine, problems.All(problem => problem.Severity != Severity.Error));
        }

        bool IMoneyRecovery.CanBuyDecor(int price) => _canAfford;

        void IMoneyRecovery.ApplySafetyNet() { }

        internal static GiftTuning Numbers(
            float rare = 0.21f, float epic = 0.04f, int rareWithin = RareWithin, int epicWithin = EpicWithin) =>
            new GiftTuning(
                Price, rare, epic, rareWithin, epicWithin, CommonShells, RareShells, EpicShells, ShellsPerTurn, 1, 2f, 3, 2,
                4, 40, 20f);

        internal static ItemCatalog Toys(int common, int rare, int epic)
        {
            var toys = new List<DecorSource>();
            void Add(string kind, DecorRarity rarity, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    DecorSource toy = CatalogSamples.Decor($"decor_{kind}_{(char)('a' + i)}");
                    toy.BuyPrice = 0;
                    toy.Rarity = rarity;
                    toys.Add(toy);
                }
            }

            Add("common", DecorRarity.Common, common);
            Add("rare", DecorRarity.Rare, rare);
            Add("epic", DecorRarity.Epic, epic);
            var problems = new List<DataProblem>();
            ItemCatalog catalog = CatalogRules.Build(new List<GoodSource>(), toys, problems);
            Assert.IsFalse(problems.Any(problem => problem.Severity == Severity.Error));
            return catalog;
        }

        private static (bool, int) Pick(GiftInfo gift) => (gift.IsNew, gift.Shells);

        private static string Save(int tickets, params string[] found) =>
            $"{{\"v\":1,\"tickets\":{tickets},\"shells\":0,\"since_rare\":0,\"since_epic\":0,\"found\":["
            + string.Join(",", found.Select(id => $"\"{id}\"")) + "]}";

        private GiftMachine Machine(IRandom random) => new GiftMachine(
            _catalog, _wallet, this, _layout, _layout, _saves, random, new FakeTuned<GiftTuning>(Numbers()),
            new FakeTuned<SharedTuning>(LayoutRig.Numbers()), new JsonUtilityJson(), _log);

        private GiftInfo Turn(float roll, params int[] picks)
        {
            _random.Value = roll;
            foreach (int pick in picks) _random.Picks.Enqueue(pick);
            Assert.AreEqual(GiftAnswer.Ok, _machine.TryTurn(out GiftInfo gift));
            return gift;
        }

        /// <summary>Rings that the test enters and leaves.</summary>
        private sealed class Rings : IInteractionRings
        {
            public event Action<SpotEvent> Activated;

            public event Action<SpotEvent> Exited;

            event Action<SpotEvent> IInteractionRings.Entered { add { } remove { } }

            IReadOnlyList<SpotDef> IInteractionRings.Spots => Array.Empty<SpotDef>();

            IReadOnlyList<string> IInteractionRings.InsideSpots => Array.Empty<string>();

            bool IInteractionRings.IsLocked => false;

            public void Activate(SpotKind kind) => Activated?.Invoke(At(kind));

            public void Exit(SpotKind kind) => Exited?.Invoke(At(kind));

            bool IInteractionRings.IsActivated(string spotId) => false;

            float IInteractionRings.Radius(string spotId) => 0f;

            float IInteractionRings.DiscDiameter(string spotId) => 0f;

            void IInteractionRings.SetProgress(string spotId, float value) { }

            private static SpotEvent At(SpotKind kind) => (SpotEvent)Activator.CreateInstance(
                typeof(SpotEvent), BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { "spot", kind, false }, null);
        }
    }
}
