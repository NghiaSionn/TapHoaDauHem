using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Litter, the bin and whoever sweeps. AC-LIT-01 to 07.</summary>
    public class LitterTests : IShopLevel
    {
        private const float Chance = 0.25f, Sweep = 0.6f, Bin = 2.5f, Clean = 1.2f, Wait = 3f;
        private const int From = 3;

        // Far from the way between the counter and the door.
        private static readonly Vector2 Corner = new Vector2(-3.6f, 1.5f);
        private static readonly Vector2 Home = new Vector2(3f, 0.5f);

        private readonly ScriptedRandom _random = new ScriptedRandom();
        private readonly FakeHelpers _helpers = new FakeHelpers();
        private CustomerRig _rig;
        private Litter _litter;
        private CleanHelper _cleaner;
        private int _level;

        event Action<int> IShopLevel.LevelUp { add { } remove { } }

        int IShopLevel.Level => _level;

        int IShopLevel.Points => 0;

        int IShopLevel.PointsNeeded => 1;

        bool IShopLevel.HasFirstHelper => false;

        bool IShopLevel.HasKnocks => false;

        int IShopLevel.LitterLevel => From;

        private LitterPiece[] Lying => _litter.Pieces.Where(piece => piece.State == LitterState.Lying).ToArray();

        [SetUp]
        public void SetUp()
        {
            _random.Value = 0f;
            _helpers.Staffed.Clear();
            _level = From;
            Use(Numbers());
        }

        int IShopLevel.LevelFor(HelperRole role) => 1;

        // AC-LIT-03 of the way it looks: it falls behind the guest, inside the shop.
        [Test]
        public void Pay_CarelessGuest_DropsOnePieceInTheShop()
        {
            var dropped = new List<LitterPiece>();
            _litter.Dropped += dropped.Add;

            Serve();
            Until(() => Lying.Length == 1);
            Run(20);

            Assert.AreEqual((1, 1), (dropped.Count, _litter.Count));
            Cell cell = _rig.Layout.Layout.WorldToCell(Lying[0].Place);
            Assert.AreNotEqual(CellKind.Alley, _rig.Layout.Layout.KindAt(cell));
        }

        [TestCase(From - 1, 0f)] // AC-LIT-01
        [TestCase(From, Chance)]
        public void Pay_LowLevelOrNoLuck_TheFloorStaysClean(int level, float roll)
        {
            _level = level;
            _random.Value = roll;

            Serve();
            Run(20);

            Assert.AreEqual(0, _litter.Count);
        }

        // AC-LIT-02
        [Test]
        public void Leave_WithoutGoods_DropsNothing()
        {
            _rig.SetStock(CustomerRig.Noodle, 0);
            _rig.Spawn(1, CustomerRig.Noodle);
            for (int i = 1; i < 4; i++) _rig.SetStock(i, 0);

            Run(40);

            Assert.AreEqual(0, _litter.Pieces.Count(piece => piece.State != LitterState.None));
        }

        // AC-LIT-03
        [Test]
        public void Pay_FloorIsFull_TheGuestKeepsIt()
        {
            Use(Numbers(max: 1));

            Serve();
            Until(() => Lying.Length == 1);
            Serve();
            Run(20);

            Assert.AreEqual(1, _litter.Count);
        }

        // AC-LIT-04
        [Test]
        public void Tick_ShopkeeperComesNear_SweepsIt()
        {
            int swept = 0;
            _litter.Swept += _ => swept++;
            Serve();
            Until(() => Lying.Length == 1);
            Vector2 place = Lying[0].Place;

            _rig.Shopkeeper.Position = place + new Vector2(Sweep + 0.01f, 0f);
            Run(1);
            Assert.AreEqual(1, Lying.Length);

            _rig.Shopkeeper.Position = place + new Vector2(Sweep - 0.01f, 0f);
            Run(1);
            Assert.AreEqual((1, 0), (swept, _litter.Count));
            Assert.IsTrue(_litter.Pieces.All(piece => piece.State == LitterState.None));
        }

        // AC-LIT-05
        [Test]
        public void Pay_BinCloseBy_NothingEverLiesOnTheFloor()
        {
            Use(Numbers(bins: LayoutRig.Stool));
            _rig.Layout.Put(LayoutRig.Stool, 6, 4);
            var dropped = new List<LitterState>();
            int most = 0;
            _litter.Dropped += piece => dropped.Add(piece.State);

            Serve();
            Until(() =>
            {
                most = Math.Max(most, _litter.Count);
                return dropped.Count > 0;
            });
            Run(5);

            CollectionAssert.AreEqual(new[] { LitterState.ToBin }, dropped);
            Assert.AreEqual((0, 0), (most, _litter.Count));
        }

        [Test]
        public void Decorate_PieceOnTopOfLitter_TheLitterIsGone()
        {
            Serve();
            Until(() => Lying.Length == 1);
            Cell cell = _rig.Layout.Layout.WorldToCell(Lying[0].Place);

            _rig.Decorate(() => _rig.Layout.Put(LayoutRig.Stool, cell.X, cell.Z));

            Assert.AreEqual(0, _litter.Count);
        }

        [Test]
        public void Tick_ClockStands_NothingIsSwept()
        {
            Serve();
            Until(() => Lying.Length == 1);
            _rig.Clock.AddPause(PauseReason.Decor);

            _rig.Shopkeeper.Position = Lying[0].Place;
            Run(3);

            Assert.AreEqual(1, Lying.Length);
        }

        // AC-LIT-06: the player has a moment to do it first.
        [Test]
        public void Cleaner_NewPiece_WaitsThenSweepsForAMoment()
        {
            _helpers.Staffed.Add(HelperRole.Floor);
            int swept = 0;
            _litter.Swept += _ => swept++;
            Serve();
            Until(() => Lying.Length == 1);
            double landed = _rig.Clock.GameTime;

            Until(() => _cleaner.IsSweeping);
            Assert.GreaterOrEqual(_rig.Clock.GameTime - landed, Wait - 2 * CustomerRig.Frame);

            double began = _rig.Clock.GameTime;
            Until(() => swept == 1);
            Assert.AreEqual(Clean, _rig.Clock.GameTime - began, 2 * CustomerRig.Frame);
        }

        // AC-LIT-06
        [Test]
        public void Cleaner_TwoPieces_SweepsTheOlderOneFirstAndGoesHome()
        {
            Serve();
            Until(() => Lying.Length == 1);
            Serve();
            Until(() => Lying.Length == 2);
            LitterPiece[] both = Lying;
            var swept = new List<LitterPiece>();
            _litter.Swept += swept.Add;

            _helpers.Staffed.Add(HelperRole.Floor);
            Run(15);

            CollectionAssert.AreEqual(both, swept);
            Assert.AreEqual((Home, false), (_cleaner.Position, _cleaner.IsSweeping));
        }

        [Test]
        public void Cleaner_PlayerWasFaster_GoesHome()
        {
            _helpers.Staffed.Add(HelperRole.Floor);
            Serve();
            Until(() => Lying.Length == 1);
            Until(() => _cleaner.Position != Home);

            _litter.Sweep(Lying[0]);
            Run(10);

            Assert.AreEqual((Home, false), (_cleaner.Position, _cleaner.IsSweeping));
        }

        [Test]
        public void Cleaner_NobodyWorks_TheLitterStays()
        {
            Serve();
            Run(40);

            Assert.AreEqual(1, Lying.Length);
            Assert.AreEqual(Home, _cleaner.Position);
        }

        // AC-LIT-08
        [Test]
        public void Tick_LitterLiesAndIsSwept_AllocatesNothing()
        {
            Serve();
            Until(() => Lying.Length == 1);
            _helpers.Staffed.Add(HelperRole.Floor);
            TestDelegate frame = () =>
            {
                _litter.Tick();
                _cleaner.Tick();
            };

            Assert.That(frame, Is.Not.AllocatingGCMemory());
            Until(() => _cleaner.IsSweeping);
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        // AC-LIT-07: three tenths off the chance of a half.
        [TestCase(0.34f, true)]
        [TestCase(0.36f, false)]
        public void TipFor_ThreePieces_AreThreeTenthsLess(float roll, bool isTip)
        {
            Use(Numbers());
            for (int i = 1; i <= 3; i++)
            {
                Serve();
                int wanted = i;
                Until(() => Lying.Length == wanted);
            }

            var layout = new LayoutRig();
            layout.Put(LayoutRig.Stool, 5, 5);
            var dice = new ScriptedRandom { Value = roll };
            var charm = new ShopCharm(
                layout.Layout, LayoutRig.Catalog(), dice,
                new FakeTuned<CheckoutTuning>(new CheckoutTuning(0.2f, 0.15f, 1.5f, 4, tipHalfPoints: 1f)));
            Assert.Greater(charm.TipFor(30), 0);

            charm.LookAtTheFloor(_litter);

            Assert.AreEqual(isTip, charm.TipFor(30) > 0);
        }

        [Test]
        public void TipFactor_VeryDirtyFloor_IsNeverNegative()
        {
            Use(Numbers(tipCut: 1f));
            Serve();
            Until(() => Lying.Length == 1);

            Assert.AreEqual(0f, _litter.TipFactor);
        }

        private static LitterTuning Numbers(int max = 6, float tipCut = 0.1f, params string[] bins) =>
            new LitterTuning(Chance, max, Sweep, Bin, Clean, tipCut, bins);

        private void Use(LitterTuning numbers)
        {
            _rig = new CustomerRig();
            _rig.Shopkeeper.Position = Corner;
            var tuning = new FakeTuned<LitterTuning>(numbers);
            _litter = new Litter(
                _rig.Checkout, _rig.Customers, _rig.Layout.Layout, LayoutRig.Catalog(), _rig.Decor, _rig.Shopkeeper, this,
                _rig.Clock, _random, tuning);
            _cleaner = new CleanHelper(
                _helpers, _litter, new StraightWays(), _rig.Decor, _rig.Clock, _rig.Saves, Home,
                new FakeTuned<HelperTuning>(HelpersTests.Numbers()), tuning);
        }

        // One guest buys and pays, and the shopkeeper goes away at once.
        private void Serve()
        {
            bool isPaid = false;
            void OnPaid(PaidInfo paid) => isPaid = true;
            _rig.Checkout.Paid += OnPaid;
            _rig.Spawn(1, CustomerRig.Noodle);
            Until(() => _rig.Customers.TryGetReady(out _));
            _rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            Until(() => isPaid);
            _rig.Checkout.Paid -= OnPaid;
            _rig.Shopkeeper.Position = Corner;
        }

        private void Tick()
        {
            _rig.Tick();
            _litter.Tick();
            _cleaner.Tick();
        }

        private void Run(float seconds)
        {
            for (int i = (int)Math.Round(seconds / CustomerRig.Frame); i > 0; i--) Tick();
        }

        private void Until(Func<bool> isDone)
        {
            for (int i = 0; i < 2400; i++)
            {
                if (isDone()) return;
                Tick();
            }

            Assert.Fail("It never happened.");
        }

        private sealed class StraightWays : IPathfinder
        {
            public bool TryFindPath(Vector2 from, Vector2 to, List<Vector2> result)
            {
                result.Clear();
                result.Add(to);
                return true;
            }
        }
    }
}
