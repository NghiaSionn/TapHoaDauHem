using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;
using UnityEditor;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Goods that fall from a shelf: when, where, and how they get back. AC-FALL-01 to 08.</summary>
    public class FallenGoodsTests
    {
        private const float Gap = 60f, Radius = 0.9f, Patience = 30f;

        private readonly ScriptedRandom _random = new ScriptedRandom();
        private readonly List<string> _heard = new List<string>();
        private CustomerRig _rig;
        private FallenGoods _fallen;

        private ShelfInfo Noodle => _rig.Shelves.All[CustomerRig.Noodle];

        [SetUp]
        public void SetUp()
        {
            _random.Value = 0f;
            _heard.Clear();
        }

        // AC-FALL-01
        [Test]
        public void Take_EnoughGoodsAndLuck_ThreeUnitsLeaveTheShelfAndKeepTheirRoom()
        {
            Create(stock: 7);

            TakeOne();

            Assert.AreEqual(3, Noodle.OnShelf);
            Assert.AreEqual(4, Noodle.Held);
            Assert.AreEqual(3, Count(FallState.Falling));
            CollectionAssert.AreEquivalent(
                new[] { 5, 4, 3 }, Active().Select(unit => unit.Slot));
        }

        [Test]
        public void Take_NoLuck_NothingFalls()
        {
            Create(stock: 12);
            _random.Value = 0.12f;

            TakeOne();

            Assert.IsEmpty(Active());
        }

        // AC-FALL-02
        [Test]
        public void Take_ShelfWouldRunLow_NothingFalls()
        {
            Create(stock: 6);

            TakeOne();

            Assert.IsEmpty(Active());
            Assert.AreEqual(5, Noodle.OnShelf);
        }

        // AC-FALL-03
        [Test]
        public void Take_SoonAfterTheStartOrTheLastFall_NothingFalls()
        {
            Create(stock: 12, wait: Gap - 1f);
            TakeOne();
            Assert.IsEmpty(Active());

            Run(2f);
            TakeOne();
            Assert.AreEqual(3, Active().Length);

            Run(Patience + 2f);
            Assert.IsEmpty(Active());
            TakeOne();
            Assert.IsEmpty(Active());
        }

        // AC-FALL-04
        [Test]
        public void Take_FunnyGuestWithoutLuck_AlwaysFalls()
        {
            const string Guest = "fun_chicken";
            var never = new ScriptedRandom { Value = 0.99f };
            var rig = new CustomerRig(makeFunny: made => new FunnyGuests(
                new[] { new FunnyGuest(new SpecialGuest(Guest, 1f), Trick.Look, new string[FunnyGuest.LineCount]) },
                made.Bubble, made.Layout.Layout, made.Clock, _random,
                new FakeTuned<FunnyTuning>(new FunnyTuning(24, 34, 15, 2.5f, 6f, 1.5f)), new FakeTuned<RegularTuning>(new RegularTuning(4, 6, 3, 3f, 0.5f, 1f)),
                made.Layout.Json, made.Log));
            Assert.IsTrue(rig.Funny.TryRestore("{\"v\":1,\"wait\":1}", new LoadReport()));
            var fallen = Create(rig, never, new[] { Guest });
            fallen.Tick();
            for (int i = 0; i < 70; i++) Step(rig, fallen, 1f);

            CustomerInfo guest = rig.Spawn(1, CustomerRig.Noodle);
            for (int i = 0; i < 1200 && guest.Hand.Count == 0; i++) Step(rig, fallen, 0.05f);

            Assert.AreEqual(Guest, guest.GuestId);
            Assert.AreEqual(1, guest.Hand.Count);
            Assert.AreEqual(3, fallen.Units.Count(unit => unit.State == FallState.Falling));
        }

        // AC-FALL-05
        [Test]
        public void Tick_ShopkeeperComesNear_OnlyThatUnitFliesBack()
        {
            Create(stock: 7);
            TakeOne();
            FallenUnit nearest = _fallen.Units[0];

            // Not while it is in the air.
            _rig.Shopkeeper.Position = nearest.Place - new Vector2(Radius - 0.05f, 0f);
            Run(0.8f);
            Assert.AreEqual(FallState.Falling, nearest.State);
            Run(0.4f);

            FallenUnit[] far = Active().Where(
                unit => Vector2.Distance(unit.Place, _rig.Shopkeeper.Position) > Radius).ToArray();
            Assert.IsNotEmpty(far);
            Assert.IsTrue(far.All(unit => unit.State == FallState.Lying));
            Run(0.3f);
            Assert.AreEqual(FallState.None, nearest.State);
            Assert.AreEqual(3 + 3 - far.Length, Noodle.OnShelf);
        }

        // AC-FALL-06
        [Test]
        public void Tick_NobodyComes_EverythingGoesBackAlone()
        {
            Create(stock: 7);
            string before = _rig.Shelves.Capture();
            TakeOne();

            Run(Patience);
            Assert.AreEqual(3, Count(FallState.Lying));
            Run(2f);

            Assert.IsEmpty(Active());
            Assert.AreEqual(6, Noodle.OnShelf);
            Assert.AreEqual(1, Noodle.Held);
            Assert.AreEqual(before, _rig.Shelves.Capture());
            Assert.AreEqual(3, _heard.Count(line => line == "landed good_noodle"));
            Assert.AreEqual(3, _heard.Count(line => line == "picked good_noodle"));
        }

        // AC-FALL-07
        [Test]
        public void Capture_UnitsOnTheFloor_AreSavedAsOnTheShelf()
        {
            Create(stock: 7);
            string before = _rig.Shelves.Capture();

            TakeOne();

            Assert.AreEqual(before, _rig.Shelves.Capture());
        }

        // AC-FALL-08
        [Test]
        public void Take_StandingDecorAroundTheShelf_UnitsLieBesideIt()
        {
            Create(stock: 7);
            TakeOne();
            Vector2 first = _fallen.Units[0].Place;
            Cell cell = _rig.Layout.Layout.WorldToCell(first);

            Create(stock: 7);
            if (_rig.Layout.Layout.IsValid(LayoutRig.Stool, cell, Facing.Deg0))
            {
                _rig.Layout.Put(LayoutRig.Stool, cell.X, cell.Z);
            }

            TakeOne();

            IShopLayoutRead layout = _rig.Layout.Layout;
            foreach (FallenUnit unit in Active())
            {
                Cell under = layout.WorldToCell(unit.Place);
                Assert.IsTrue(unit.Place == Noodle.PickSpot
                    || (layout.KindAt(under).IsWalkable() && layout.KindAt(under) != CellKind.Alley
                        && !layout.HasStandingDecor(under)), $"{unit.Place}");
            }
        }

        [Test]
        public void Tick_ClockStandsStill_NothingMoves()
        {
            Create(stock: 7);
            TakeOne();
            Run(0.3f);
            _rig.Clock.AddPause(PauseReason.Decor);

            Run(5f);

            Assert.AreEqual(3, Count(FallState.Falling));
        }

        [Test]
        public void Height_WholeFall_TouchesTheFloorAndNeverGoesUnderIt()
        {
            Assert.AreEqual(0.7f, FallMath.Height(0.7f, 0f), 0.001f);
            Assert.AreEqual(0f, FallMath.Height(0.7f, FallMath.FirstTouch), 0.001f);
            Assert.AreEqual(0f, FallMath.Height(0.7f, 1f), 0.001f);
            Assert.AreEqual(0.22f, Enumerable.Range(45, 56).Max(i => FallMath.Height(0.7f, i / 100f)), 0.005f);
            Assert.IsTrue(Enumerable.Range(0, 101).All(i => FallMath.Height(0.7f, i / 100f) >= 0f));
            Assert.AreEqual(1f, FallMath.Along(1f));
        }

        [Test]
        public void Read_AssetOfTheGame_HasTheNumbersOfTheGddWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<FallTuningAsset>("Assets/TapHoa/Data/FallTuning.asset");
            Assert.IsNotNull(asset);
            var problems = new List<DataProblem>();
            asset.Check(problems);

            Assert.IsEmpty(problems);
            FallTuning numbers = asset.Read();
            CollectionAssert.AreEqual(
                new[] { 0.12f, Gap, 3f, 0.9f, Radius, Patience },
                new[]
                {
                    numbers.Chance, numbers.Gap, numbers.Count, numbers.FallTime, numbers.PickRadius, numbers.Patience,
                });
        }

        private void Create(int stock, float wait = Gap + 1f)
        {
            _rig = new CustomerRig(stock);
            _fallen = Create(_rig, _random, new string[0]);
            _fallen.Landed += unit => _heard.Add("landed " + unit.GoodId);
            _fallen.PickedUp += unit => _heard.Add("picked " + unit.GoodId);
            _fallen.Tick();
            Run(wait);
        }

        private static FallenGoods Create(CustomerRig rig, IRandom random, string[] clumsy) => new FallenGoods(
            rig.Shelves, rig.Customers, rig.Layout.Layout, rig.Shopkeeper, rig.Clock, random, clumsy,
            new FakeTuned<FallTuning>(new FallTuning(0.12f, Gap, 3, 0.9f, Radius, Patience)),
            new FakeTuned<ShelfTuning>(new ShelfTuning(12, 6, 3, 3)), rig.Layout.Tuning);

        // As a customer does it.
        private void TakeOne()
        {
            Assert.IsTrue(_rig.Shelves.TryTake(Noodle.Id, out _));
            _fallen.Tick();
        }

        private void Run(float seconds)
        {
            for (int i = 0; i < seconds / 0.05f; i++) Step(_rig, _fallen, 0.05f);
        }

        private static void Step(CustomerRig rig, FallenGoods fallen, float seconds)
        {
            rig.Tick(seconds);
            fallen.Tick();
        }

        private FallenUnit[] Active() => _fallen.Units.Where(unit => unit.State != FallState.None).ToArray();

        private int Count(FallState state) => _fallen.Units.Count(unit => unit.State == state);
    }
}
