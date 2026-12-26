using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The thief in the night. AC-THIEF-01 to 10.</summary>
    public class ThiefTests : IShopLevel
    {
        private const int From = 6, Units = 3, Sorry = 15;
        private const float Chance = 0.6f, Look = 1.5f, Guard = 1.5f, Take = 0.8f, Catch = 0.8f, Standing = 1.6f;

        // Just before the night of a day of 240 seconds.
        private const double Evening = 149;

        private static readonly Vector2 Corner = new Vector2(3.4f, 2f);

        private readonly ScriptedRandom _random = new ScriptedRandom();
        private readonly List<ThiefState> _states = new List<ThiefState>();
        private readonly List<ThiefEndInfo> _caught = new List<ThiefEndInfo>(), _escaped = new List<ThiefEndInfo>();
        private CustomerRig _rig;
        private FallenGoods _fallen;
        private Thief _thief;
        private int _level;

        event Action<int> IShopLevel.LevelUp { add { } remove { } }

        int IShopLevel.Level => _level;

        int IShopLevel.Points => 0;

        int IShopLevel.PointsNeeded => 1;

        bool IShopLevel.HasFirstHelper => false;

        bool IShopLevel.HasKnocks => false;

        int IShopLevel.LitterLevel => 1;

        private int OnShelves => _rig.Shelves.All.Sum(shelf => shelf.OnShelf);

        private int InHands => _rig.Shelves.All.Sum(shelf => shelf.Held);

        [SetUp]
        public void SetUp()
        {
            _random.Value = 0f;
            _level = From;
            Use();
        }

        int IShopLevel.LevelFor(HelperRole role) => 1;

        // AC-THIEF-01, AC-THIEF-02
        [TestCase(From - 1, 0f, false)]
        [TestCase(From, Chance, false)]
        [TestCase(From, 0f, true)]
        public void Night_LevelAndLuck_DecideWhetherOneComes(int level, float roll, bool comes)
        {
            _level = level;
            _random.Value = roll;

            Run(70);

            Assert.AreEqual(comes, _states.Contains(ThiefState.Sneaking));
        }

        // AC-THIEF-02
        [Test]
        public void Days_Three_BringAtMostOneEach()
        {
            Run(3 * 240);

            Assert.AreEqual(3, _states.Count(state => state == ThiefState.Coming));
        }

        // AC-THIEF-03, AC-THIEF-05
        [Test]
        public void Visit_NobodyCares_TakesThreeUnitsAndIsGone()
        {
            int before = OnShelves, money = _rig.Wallet.Balance;

            Until(() => _escaped.Count == 1);

            CollectionAssert.AreEqual(
                new[]
                {
                    ThiefState.Coming, ThiefState.Sneaking, ThiefState.Looking, ThiefState.Taking, ThiefState.Fleeing,
                    ThiefState.Away,
                },
                _states);
            Assert.AreEqual((Units, before - Units, 0), (_escaped[0].Units, OnShelves, InHands));
            Assert.AreEqual((money, 0), (_rig.Wallet.Balance, _caught.Count));
        }

        [Test]
        public void Visit_LowShelf_LeavesNothingElseAlone()
        {
            for (int i = 0; i < 4; i++) _rig.SetStock(i, i == CustomerRig.Snack ? 2 : 1);

            Until(() => _escaped.Count == 1);

            Assert.AreEqual((2, 0), (_escaped[0].Units, _rig.Shelves.All[CustomerRig.Snack].OnShelf));
        }

        [Test]
        public void Night_EveryShelfIsEmpty_NobodyComes()
        {
            for (int i = 0; i < 4; i++) _rig.SetStock(i, 0);

            Run(70);

            CollectionAssert.IsEmpty(_states);
        }

        // AC-THIEF-04
        [Test]
        public void Touch_FullSack_GoodsGoBackAndMoneyIsLeft()
        {
            int before = OnShelves, money = _rig.Wallet.Balance;
            Until(() => _thief.State == ThiefState.Fleeing);
            Assert.AreEqual(Units, _thief.UnitsInSack);

            _rig.Shopkeeper.Position = _thief.Position + new Vector2(Catch - 0.01f, 0f);
            Tick();
            Assert.AreEqual((ThiefState.Caught, 0), (_thief.State, _thief.UnitsInSack));
            Assert.AreEqual((Units, Sorry), (_caught[0].Units, _caught[0].Money));
            Assert.AreEqual(Units, _fallen.Units.Count(unit => unit.State == FallState.Falling));

            Run(20);
            Assert.AreEqual((before, 0, money + Sorry), (OnShelves, InHands, _rig.Wallet.Balance));
            Assert.AreEqual((ThiefState.Away, 0, 1), (_thief.State, _escaped.Count, _caught.Count));
        }

        // Rule 5: whoever has not moved since the thief came in catches nobody.
        [Test]
        public void Touch_ShopkeeperNeverMoved_CatchesOnlyAfterAStep()
        {
            Vector2 shelf = _rig.Shelves.All[CustomerRig.Noodle].PickSpot;
            _rig.Shopkeeper.Position = shelf;

            Until(() => _thief.State == ThiefState.Taking);
            Assert.LessOrEqual(Vector2.Distance(_thief.Position, shelf), Catch);
            CollectionAssert.IsEmpty(_caught);

            _rig.Shopkeeper.Position = shelf + new Vector2(0.1f, 0f);
            Tick();
            Assert.AreEqual(1, _caught.Count);
        }

        // AC-THIEF-04
        [Test]
        public void Touch_FloorHasNoRoom_GoodsAreOnTheShelfAtOnce()
        {
            var others = new List<Ticket>();
            for (int i = 0; i < FallTuning.MaxCount; i++)
            {
                _rig.Shelves.TryTake(_rig.Shelves.All[CustomerRig.Candy].Id, out Ticket ticket);
                others.Add(ticket);
            }

            Until(() => _thief.State == ThiefState.Fleeing);
            foreach (Ticket ticket in others) _fallen.Spill(ticket, Vector2.Zero);
            _rig.Shopkeeper.Position = _thief.Position;
            Tick();

            Assert.AreEqual(12, _rig.Shelves.All[CustomerRig.Noodle].OnShelf);
        }

        [Test]
        public void Touch_BeforeTheFirstUnit_CountsToo()
        {
            Until(() => _thief.State == ThiefState.Looking);

            _rig.Shopkeeper.Position = _thief.Position;
            Run(10);

            Assert.AreEqual((1, 0, Sorry), (_caught.Count, _caught[0].Units, _caught[0].Money));
        }

        [Test]
        public void Touch_OutsideOrTooFar_DoesNothing()
        {
            Until(() => _thief.State == ThiefState.Coming);
            _rig.Shopkeeper.Position = _thief.Position;
            Tick();
            Assert.AreEqual(ThiefState.Coming, _thief.State);

            _rig.Shopkeeper.Position = Corner;
            Until(() => _thief.State == ThiefState.Looking);
            _rig.Shopkeeper.Position = _thief.Position + new Vector2(Catch + 0.01f, 0f);
            Tick();
            Assert.AreEqual((ThiefState.Looking, 0), (_thief.State, _caught.Count));
        }

        // AC-THIEF-06: two of the same count once.
        [TestCase(0, Units)]
        [TestCase(1, Units - 1)]
        [TestCase(2, Units - 1)]
        public void Guards_OnTheFloor_LookLongerAndTakeLess(int stools, int units)
        {
            Use(guards: new[] { LayoutRig.Stool });
            for (int i = 0; i < stools; i++) _rig.Layout.Put(LayoutRig.Stool, 5 + i, 5);
            Until(() => _thief.State == ThiefState.Looking);
            double began = _rig.Clock.GameTime;

            Until(() => _thief.State == ThiefState.Taking);
            float wanted = Look + (stools > 0 ? Guard : 0f);
            Assert.AreEqual(wanted, _rig.Clock.GameTime - began, 2 * CustomerRig.Frame);

            Until(() => _escaped.Count == 1);
            Assert.AreEqual(units, _escaped[0].Units);
        }

        // AC-THIEF-07
        [Test]
        public void Guards_AsManyAsUnits_TheThiefRunsWithNothing()
        {
            Use(units: 1, guards: new[] { LayoutRig.Stool });
            _rig.Layout.Put(LayoutRig.Stool, 5, 5);
            int before = OnShelves;

            Until(() => _escaped.Count == 1);

            Assert.AreEqual((0, before), (_escaped[0].Units, OnShelves));
            CollectionAssert.DoesNotContain(_states, ThiefState.Taking);
        }

        // AC-THIEF-08: goods in the sack are still goods on the shelf for the save.
        [Test]
        public void Capture_GoodsInTheSack_AreSavedOnTheShelf()
        {
            string full = _rig.Shelves.Capture();

            Until(() => _thief.State == ThiefState.Fleeing);

            Assert.AreEqual(full, _rig.Shelves.Capture());
        }

        [Test]
        public void Tick_ClockStands_NobodyMoves()
        {
            Until(() => _thief.State == ThiefState.Sneaking);
            Vector2 place = _thief.Position;
            _rig.Clock.AddPause(PauseReason.Decor);

            _rig.Shopkeeper.Position = place;
            Run(3);

            Assert.AreEqual((place, ThiefState.Sneaking), (_thief.Position, _thief.State));
        }

        // AC-THIEF-09
        [TestCase(ThiefState.Sneaking)]
        [TestCase(ThiefState.Fleeing)]
        public void Tick_ThiefWalks_AllocatesNothing(ThiefState state)
        {
            Until(() => _thief.State == state);
            Run(0.2f);
            TestDelegate frame = () => _thief.Tick();

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Pose_EveryState_IsFiniteAndStaysOnTheFloor()
        {
            foreach (ThiefState state in Enum.GetValues(typeof(ThiefState)))
            {
                for (double time = 0; time < 5; time += 0.05)
                {
                    HelperPose pose = ThiefMotion.At(state, time);
                    Assert.That(pose.Height, NUnit.Framework.Is.InRange(0f, 0.3f), state.ToString());
                    Assert.LessOrEqual(Math.Abs(pose.Turn) + Math.Abs(pose.Nod), 90f, state.ToString());
                }
            }
        }

        private void Use(int units = Units, params string[] guards)
        {
            _states.Clear();
            _caught.Clear();
            _escaped.Clear();
            _rig = new CustomerRig(timeOfDay: Evening);
            _rig.Shopkeeper.Position = Corner;
            _fallen = new FallenGoods(
                _rig.Shelves, _rig.Customers, _rig.Layout.Layout, _rig.Shopkeeper, _rig.Clock,
                new ScriptedRandom { Value = 0.99f }, Array.Empty<string>(),
                new FakeTuned<FallTuning>(new FallTuning(0f, 60f, 3, 0.9f, 0.9f, 5f)),
                new FakeTuned<ShelfTuning>(new ShelfTuning(12, 6, 3, 3)), _rig.Layout.Tuning);
            _thief = new Thief(
                _rig.Shelves, _fallen, _rig.Layout.Layout,
                new GridPathfinder(_rig.Layout.Layout, _rig.Layout.Tuning, _rig.Log), _rig.Decor, _rig.Shopkeeper, this,
                _rig.Wallet, _rig.Clock, _rig.Saves, _random,
                new FakeTuned<ThiefTuning>(new ThiefTuning(
                    From, Chance, 40f, units, 1.2f, 2.6f, Look, Guard, Take, Catch, Standing, Sorry, guards)));
            _thief.Caught += _caught.Add;
            _thief.Escaped += _escaped.Add;
        }

        private void Tick()
        {
            _rig.Tick();
            ThiefState before = _thief.State;
            _thief.Tick();
            _fallen.Tick();
            if (_thief.State != before) _states.Add(_thief.State);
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
    }
}
