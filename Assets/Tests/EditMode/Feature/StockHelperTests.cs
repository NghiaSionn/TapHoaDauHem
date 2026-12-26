using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Who fills the shelves and who orders. design/gdd/helpers.md.</summary>
    public class StockHelperTests : IPathfinder, IHelpers
    {
        private const float Wait = 3f;

        // Two seconds from the door, four from the noodles.
        private static readonly Vector2 Home = new Vector2(0f, 2f);
        private static readonly HelperDef Worker = new HelperDef("help_a", "A", "Hi", false);

        private readonly HashSet<HelperRole> _staffed = new HashSet<HelperRole>();
        private BoxRig _rig;
        private DecorSession _decor;
        private StockHelper _stocker;
        private OrderHelper _orderer;
        private List<string> _flown;

        event Action<HelperDef> IHelpers.Met { add { } remove { } }

        event Action IHelpers.ShiftChanged { add { } remove { } }

        IReadOnlyList<HelperDef> IHelpers.All => new[] { Worker };

        int IHelpers.KnownCount => 1;

        int IHelpers.NextPrice => 0;

        float IHelpers.StarChance => 0f;

        int IHelpers.KnocksToStar => 0;

        [SetUp]
        public void SetUp()
        {
            _staffed.Clear();
            _staffed.Add(HelperRole.Shelves);
            Use(new BoxRig(money: 500));
        }

        [Test]
        public void Tick_BoxAtTheDoor_WaitsForThePlayerAndThenFillsTheShelf()
        {
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)));

            Run(Wait - 0.1f);
            Assert.IsFalse(_stocker.HasBox);
            Assert.AreEqual(Home, _stocker.Position);

            Until(() => _stocker.HasBox);
            Assert.AreEqual(BoxRig.BoxSpots[0], _stocker.Position);
            Assert.IsEmpty(_rig.DoorText);

            Until(() => !_stocker.HasBox);
            Assert.AreEqual(6, _rig.Shelf().OnShelf);
            Assert.AreEqual(6, _flown.Count);

            Run(10);
            Assert.AreEqual(Home, _stocker.Position);
        }

        // Half as fast as the shopkeeper, who needs 0.15 seconds for a unit.
        [Test]
        public void Tick_AtTheShelf_PutsAUnitUpEachThreeTenths()
        {
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)));
            Until(() => _flown.Count == 1);
            double from = _rig.Clock.GameTime;

            Until(() => _flown.Count == 6);

            Assert.AreEqual(1.5, _rig.Clock.GameTime - from, 0.051);
        }

        [Test]
        public void Tick_SeveralBoxes_BringsTheOneOfTheBarestShelfFirst()
        {
            _rig.SetShelf(BoxRig.Noodle, 5);
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)), (1, BoxRig.Box(BoxRig.Soda, 6)));

            Until(() => _stocker.HasBox);

            Assert.AreEqual(BoxRig.Soda, _stocker.Box.GoodId);
        }

        [Test]
        public void Tick_ShelfMoreThanHalfFullOrNoShelfOrPlayerHoldsTheSame_LeavesTheBox()
        {
            _rig.SetShelf(BoxRig.Noodle, 7);
            _rig.Hold(BoxRig.Box(BoxRig.Soda, 6));
            _rig.Place(
                (0, BoxRig.Box(BoxRig.Noodle, 6)), (1, BoxRig.Box(BoxRig.Unsold, 6)), (2, BoxRig.Box(BoxRig.Soda, 6)));

            Run(20);

            Assert.IsFalse(_stocker.HasBox);
            Assert.AreEqual(Home, _stocker.Position);
        }

        [Test]
        public void Tick_PlayerTakesTheBoxFirst_TheHelperGoesHome()
        {
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)));
            Until(() => _stocker.Position != Home);

            _rig.GoTo(BoxRig.BoxSpots[0]);
            Assert.AreEqual("noodle 6@3", _rig.HandsText);
            Run(10);

            Assert.IsFalse(_stocker.HasBox);
            Assert.AreEqual(Home, _stocker.Position);
        }

        // The player filled the shelf in the meantime, so the rest stands at the door and not in the way.
        [Test]
        public void Tick_ShelfGetsFull_BringsTheRestBackAndTakesItAgainLater()
        {
            _rig.SetShelf(BoxRig.Noodle, 6);
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)));
            Until(() => _flown.Count == 2);
            _rig.SetShelf(BoxRig.Noodle, 12);

            Until(() => !_stocker.HasBox);
            Assert.AreEqual("0:noodle 4@3*", _rig.DoorText);

            _rig.SetShelf(BoxRig.Noodle, 0);
            Until(() => _flown.Count == 6);
            Assert.AreEqual(4, _rig.Shelf().OnShelf);
        }

        [Test]
        public void Tick_NobodyWorksAnyMore_TheBoxGoesBackToTheDoor()
        {
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)));
            Until(() => _stocker.HasBox);

            _staffed.Clear();
            Run(1);

            Assert.IsFalse(_stocker.HasBox);
            Assert.AreEqual("0:noodle 6@3", _rig.DoorText);
        }

        [Test]
        public void Tick_NobodyWorksAndTheDoorIsFull_KeepsTheGoodsUntilThereIsAPlace()
        {
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)));
            Until(() => _stocker.HasBox);
            _rig.Place(Enumerable.Range(0, 6).Select(i => (i, BoxRig.Box(BoxRig.Unsold, 6))).ToArray());

            _staffed.Clear();
            Run(1);
            Assert.IsTrue(_stocker.HasBox);

            Assert.IsTrue(_rig.Ordering.TryTakeBox(4, out _));
            Run(1);
            Assert.IsFalse(_stocker.HasBox);
            StringAssert.Contains("4:noodle 6@3", _rig.DoorText);
        }

        [Test]
        public void Tick_ClockStands_NothingMoves()
        {
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)));
            Until(() => _stocker.Position != Home);
            Vector2 before = _stocker.Position;

            _rig.Clock.AddPause(PauseReason.Decor);
            Run(5);

            Assert.AreEqual(before, _stocker.Position);
        }

        [Test]
        public void Tick_AfterDecorating_StillReachesTheDoor()
        {
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6)));
            Until(() => _stocker.Position != Home);

            _decor.Enter();
            _decor.Exit();

            Until(() => !_stocker.HasBox && _flown.Count == 6);
        }

        [Test]
        public void Save_WithABoxInTheHands_KeepsEveryUnitAndGoesOn()
        {
            _rig.Place((0, BoxRig.Box(BoxRig.Noodle, 6, cost: 2)));
            Until(() => _flown.Count == 2);
            string saved = _stocker.Capture();
            var count = new StockCount();
            _stocker.AddStockTo(count);
            Assert.AreEqual(4, count.CountOf(BoxRig.Noodle));

            Use(_rig.Reload());
            Assert.AreEqual(0, BoxRig.Restore(_stocker, saved));

            Assert.AreEqual((4, 2, true), (_stocker.Box.Count, _stocker.Box.UnitCost, _stocker.Box.Opened));
            Assert.AreEqual(saved, _stocker.Capture());
            Until(() => !_stocker.HasBox);
            Assert.AreEqual(6, _rig.Shelf().OnShelf);
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"v\":2,\"boxes\":[]}")]
        public void TryRestore_StrangeText_SaysNo(string json) =>
            Assert.IsFalse(_stocker.TryRestore(json, new LoadReport()));

        // Only one box fits in the hands. The second one stands at the door, and unknown goods are paid back.
        [Test]
        public void TryRestore_TooMuch_LosesNothing()
        {
            int refund = BoxRig.Restore(
                _stocker,
                BoxRig.CarryJson(BoxRig.Box(BoxRig.Noodle, 6), BoxRig.Box(BoxRig.Soda, 5), BoxRig.Box("good_gone", 2, 7)));

            Assert.AreEqual((BoxRig.Noodle, 14), (_stocker.Box.GoodId, refund));
            Assert.AreEqual("0:soda 5@3", _rig.DoorText);
        }

        [Test]
        public void Orderer_ShelvesRunLow_OrdersOneAfterTheOtherAndKeepsPlacesForThePlayer()
        {
            _staffed.Clear();
            _staffed.Add(HelperRole.Orders);
            var ordered = new List<string>();
            _orderer.Ordered += ordered.Add;
            _rig.SetShelf(BoxRig.Noodle, 3);
            _rig.SetShelf(BoxRig.Candy, 7);

            Run(1);
            Assert.AreEqual(1, ordered.Count);
            Run(60);

            Assert.AreEqual(4, _rig.Ordering.UsedDoorSlots);

            // Two boxes for each bare shelf, one for the noodles, and none for the candy.
            CollectionAssert.AreEqual(new[] { BoxRig.Soda, BoxRig.Snack, BoxRig.Noodle, BoxRig.Soda }, ordered);
        }

        [Test]
        public void Orderer_NoMoneyOrNobodyWorks_OrdersNothing()
        {
            Run(30);
            Assert.AreEqual(0, _rig.Ordering.UsedDoorSlots);

            _staffed.Add(HelperRole.Orders);
            _rig.Wallet.TrySpend(_rig.Wallet.Balance, MoneyReason.DecorPurchase);
            Run(30);
            Assert.AreEqual(0, _rig.Ordering.UsedDoorSlots);
        }

        // The player is away, and the shop still goes on: a shelf that sells gets full again and again.
        [Test]
        public void Both_PlayerAway_KeepTheShelvesFull()
        {
            _staffed.Add(HelperRole.Orders);
            for (int i = 0; i < 12; i++)
            {
                Run(20);
                _rig.SetShelf(BoxRig.Noodle, Math.Max(0, _rig.Shelf().OnShelf - 3));
            }

            Assert.Greater(_rig.Shelf().OnShelf, 2);
            Assert.Greater(_rig.Shelf(BoxRig.Snack).OnShelf, 5);
        }

        bool IPathfinder.TryFindPath(Vector2 from, Vector2 to, List<Vector2> result)
        {
            result.Clear();
            result.Add(to);
            return true;
        }

        HelperDef IHelpers.At(HelperRole role) => _staffed.Contains(role) ? Worker : null;

        HelperRole IHelpers.RoleOf(string id) => HelperRole.Resting;

        bool IHelpers.Knows(string id) => true;

        void IHelpers.SetRole(string id, HelperRole role) { }

        void IHelpers.SendOn(string id) { }

        KnockAnswer IHelpers.CanKnock() => KnockAnswer.NotYet;

        KnockAnswer IHelpers.TryKnock(out HelperDef person)
        {
            person = null;
            return KnockAnswer.NotYet;
        }

        private void Use(BoxRig rig)
        {
            _rig = rig;
            _decor = new DecorSession();
            _flown = new List<string>();
            var tuning = new FakeTuned<HelperTuning>(HelpersTests.Numbers());
            _stocker = new StockHelper(
                rig.Ordering, rig.Ordering, rig.Carry, rig.Shelves, this, _decor, rig.Clock, rig.Saves, rig.Catalog,
                BoxRig.BoxSpots, Home, tuning, rig.CarryNumbers, rig.Json, rig.Log);
            _stocker.LetHelp(this);
            _stocker.UnitFlew += unit => _flown.Add(unit.GoodId);
            _orderer = new OrderHelper(
                this, rig.Ordering, rig.Shelves, new IStockSource[] { rig.Ordering, rig.Carry, _stocker }, rig.Clock,
                rig.Saves, tuning);
        }

        private void Tick()
        {
            _rig.Tick();
            _stocker.Tick();
            _orderer.Tick();
        }

        private void Run(float seconds)
        {
            for (int i = (int)Math.Round(seconds / BoxRig.Frame); i > 0; i--) Tick();
        }

        private void Until(Func<bool> isDone)
        {
            for (int i = 0; i < 2400 && !isDone(); i++) Tick();
            Assert.IsTrue(isDone(), "This never happened");
        }
    }
}
