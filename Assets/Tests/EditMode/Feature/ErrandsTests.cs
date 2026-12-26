using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The favours for the neighbours. design/gdd/errands.md.</summary>
    public class ErrandsTests : ICheckout, ICarryStack, IMoneyRecovery
    {
        // As in GiftMachineTests.Numbers.
        private const int Units = 3, Guests = 2, Stock = 4, Money = 40;
        private const double Gap = 20;

        private readonly ScriptedRandom _random = new ScriptedRandom();
        private readonly List<bool> _thanks = new List<bool>();
        private CustomerRig _shop;
        private GiftMachine _machine;
        private Errands _errands;
        private int _steps;

        public event Action<ItemScannedInfo> ItemScanned;

        public event Action<PaidInfo> Paid;

        public event Action<ItemFlewInfo> ItemFlew;

        [SetUp]
        public void SetUp()
        {
            _random.Picks.Clear();
            _thanks.Clear();
            _steps = 0;
            ItemScanned = null;
            Paid = null;
            ItemFlew = null;
            _shop = new CustomerRig();
            var tuning = new FakeTuned<GiftTuning>(GiftMachineTests.Numbers());
            _machine = new GiftMachine(
                GiftMachineTests.Toys(1, 1, 1), _shop.Wallet, this, _shop.Layout.Layout, _shop.Layout.Layout, _shop.Saves,
                _random, tuning, _shop.Layout.Tuning, _shop.Layout.Json, _shop.Log);
            _errands = Create(tuning);
            _errands.SetNewGame();
            _errands.Progressed += () => _steps++;
            _errands.Finished += _thanks.Add;
        }

        // AC-ERR-01.
        [Test]
        public void Tick_AfterTheGap_AsksToSellSomethingFromAShelf()
        {
            Tick(0);
            Tick(Gap - 1);
            Assert.AreEqual(ErrandKind.None, _errands.Kind);

            _random.Picks.Enqueue(1);
            _random.Picks.Enqueue(CustomerRig.Soda);
            Tick(1);

            Assert.AreEqual((ErrandKind.SellGood, BoxRig.Soda, 0, Units), State());
        }

        // AC-ERR-02 and 03.
        [Test]
        public void Tick_WorkIsDone_GivesATicketAndTheNextOneIsOfAnotherKind()
        {
            Ask(1, CustomerRig.Soda);
            Scan(BoxRig.Noodle);
            Pay();
            Fly();
            Assert.AreEqual(0, _steps);

            for (int i = 0; i < Units + 1; i++) Scan(BoxRig.Soda);
            Tick(0);

            Assert.AreEqual(Units, _steps);
            CollectionAssert.AreEqual(new[] { true }, _thanks);
            Assert.AreEqual(1, _machine.Tickets);
            CollectionAssert.Contains(_shop.Saves.Requests, SaveReason.MoneySpent);

            Ask(1);
            Assert.AreEqual((ErrandKind.ServeGuests, (string)null, 0, Guests), State());
            for (int i = 0; i < Guests; i++) Pay();
            Ask(1);
            Assert.AreEqual((ErrandKind.StockShelves, (string)null, 0, Stock), State());
            for (int i = 0; i < Stock; i++) Fly();
            Ask(2, CustomerRig.Soda);
            Assert.AreEqual(ErrandKind.ServeGuests, _errands.Kind);
            Assert.AreEqual(3, _machine.Tickets);
        }

        // AC-ERR-04.
        [Test]
        public void Tick_EveryToyFound_GivesMoney()
        {
            string found = string.Join(",", GiftMachineTests.Toys(1, 1, 1).Prizes.Select(toy => $"\"{toy.Id}\""));
            Assert.IsTrue(_machine.TryRestore($"{{\"v\":1,\"found\":[{found}]}}", new LoadReport()));
            int before = _shop.Wallet.Balance;
            Ask(1, CustomerRig.Noodle);
            for (int i = 0; i < Units; i++) Scan(BoxRig.Noodle);

            Tick(0);

            CollectionAssert.AreEqual(new[] { false }, _thanks);
            Assert.AreEqual((before + Money, 0), (_shop.Wallet.Balance, _machine.Tickets));
        }

        // AC-ERR-05.
        [Test]
        public void Tick_GoodsAreNoLongerSold_ForgetsTheFavour()
        {
            Assert.IsTrue(_errands.TryRestore(
                "{\"v\":1,\"kind\":1,\"good\":\"good_gone\",\"done\":2,\"target\":3,\"last\":1,\"last_good\":\"good_gone\"}",
                new LoadReport()));

            Tick(0);

            Assert.AreEqual((ErrandKind.None, (string)null, 0, 0), State());
            Assert.IsEmpty(_thanks);
        }

        // AC-ERR-06.
        [Test]
        public void Save_AndLoad_KeepsHowFarItIs()
        {
            Ask(1, CustomerRig.Snack);
            Scan(BoxRig.Snack);
            string saved = _errands.Capture();

            Errands loaded = Create(new FakeTuned<GiftTuning>(GiftMachineTests.Numbers()));
            Assert.IsTrue(loaded.TryRestore(saved, new LoadReport()));

            Assert.AreEqual(saved, loaded.Capture());
            Assert.AreEqual((ErrandKind.SellGood, BoxRig.Snack, 1, Units), (loaded.Kind, loaded.GoodId, loaded.Done, loaded.Target));
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"v\":2}")]
        public void TryRestore_StrangeText_SaysNo(string json) =>
            Assert.IsFalse(_errands.TryRestore(json, new LoadReport()));

        [TestCase(9, 3)]
        [TestCase(-1, 3)]
        [TestCase(2, 0)]
        public void TryRestore_StrangeNumbers_WaitsForTheNextOne(int kind, int target)
        {
            Assert.IsTrue(_errands.TryRestore($"{{\"v\":1,\"kind\":{kind},\"target\":{target}}}", new LoadReport()));

            Assert.AreEqual((ErrandKind.None, (string)null, 0, 0), State());
        }

        private (ErrandKind, string, int, int) State() =>
            (_errands.Kind, _errands.GoodId, _errands.Done, _errands.Target);

        private void Tick(double seconds)
        {
            _shop.Clock.Tick((float)seconds);
            _errands.Tick();
        }

        // Finishes what is done and waits for the next one.
        private void Ask(int step, int? shelf = null)
        {
            Tick(0);
            _random.Picks.Enqueue(step);
            if (shelf != null) _random.Picks.Enqueue(shelf.Value);
            Tick(Gap);
            _random.Picks.Clear();
        }

        private void Scan(string goodId) => ItemScanned?.Invoke(Make<ItemScannedInfo>("GoodId", goodId));

        private void Pay() => Paid?.Invoke(default);

        private void Fly() => ItemFlew?.Invoke(default);

        private static T Make<T>(string field, object value) where T : struct
        {
            object made = default(T);
            typeof(T).GetField(field, BindingFlags.Instance | BindingFlags.Public).SetValue(made, value);
            return (T)made;
        }

        private Errands Create(ITuned<GiftTuning> tuning) => new Errands(
            _shop.Shelves, this, this, _machine, _shop.Clock, _shop.Saves, _random, tuning,
            _shop.Layout.Json);

        // Nothing here asks for the rest.

        bool IMoneyRecovery.CanBuyDecor(int price) => true;

        void IMoneyRecovery.ApplySafetyNet() { }

        IReadOnlyList<BoxData> ICarryStack.Boxes => Array.Empty<BoxData>();

        event Action<BoxPickedInfo> ICarryStack.BoxPickedUp { add { } remove { } }

        event Action<BoxEmptiedInfo> ICarryStack.BoxEmptied { add { } remove { } }

        event Action<BoxDroppedInfo> ICarryStack.BoxDropped { add { } remove { } }

        event Action<string> ICarryStack.ReturnRejected { add { } remove { } }

        bool ICarryStack.IsBoxLocked(int doorSlot) => false;

        bool ICarryStack.TryGetNextBox(out BoxData box)
        {
            box = default;
            return false;
        }

        bool ICheckout.IsServing => false;

        bool ICheckout.IsHelperServing => false;
    }
}
