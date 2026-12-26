using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Guests who eat in the shop. AC-EAT-01 to 07.</summary>
    public class EatInTests
    {
        private const float Chance = 0.5f, EatTime = 8f, Reach = 1.1f;
        private const int Pay = 4, TablePay = 8;

        private readonly ScriptedRandom _luck = new ScriptedRandom();
        private readonly List<EatenInfo> _meals = new List<EatenInfo>();
        private CustomerRig _rig;
        private EatIn _eatIn;

        [SetUp]
        public void SetUp()
        {
            _luck.Value = 0f;
            _meals.Clear();
            _rig = new CustomerRig(isAtCounter: true);
            _eatIn = new EatIn(
                _rig.Layout.Layout, LayoutRig.Catalog(),
                new GridPathfinder(_rig.Layout.Layout, _rig.Layout.Tuning, _rig.Log), _rig.Wallet, _luck,
                new FakeTuned<EatTuning>(new EatTuning(
                    LayoutRig.Stool, LayoutRig.Lamp, new[] { BoxRig.Noodle }, Chance, EatTime, Reach, Pay, TablePay)));
            _eatIn.Eaten += _meals.Add;
            _rig.Customers.LetEat(_eatIn);
        }

        // AC-EAT-01, 02 and 03
        [Test]
        public void Pay_NoodlesAndAFreeStool_SitsEatsPaysAndLeaves()
        {
            Vector2 seat = Put(LayoutRig.Stool, 9, 5);
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);

            _rig.Until(() => guest.Act == CustomerAct.Eat);
            Assert.AreEqual((BoxRig.Noodle, true, EatTime), (guest.FoodId, guest.HasBowl, guest.EatTime));
            _rig.Run(1);
            Assert.That(Vector2.Distance(seat, guest.Position), Is.LessThan(0.001f));
            Assert.IsFalse(guest.IsMoving);
            int money = _rig.Wallet.Balance;
            _rig.Until(() => _meals.Count == 1);

            Assert.AreEqual((money + Pay, 0), (_rig.Wallet.Balance, _eatIn.TakenCount));
            Assert.AreEqual((guest.Id, Pay, Pay), (_meals[0].CustomerId, _meals[0].Money, _meals[0].Added));
            _rig.Until(() => _rig.All.Count == 0);
        }

        [Test]
        public void Finish_TableBesideTheStool_BringsMore()
        {
            Put(LayoutRig.Stool, 9, 5);
            Put(LayoutRig.Lamp, 10, 5);
            _rig.Spawn(1, CustomerRig.Noodle);

            _rig.Until(() => _meals.Count == 1);

            Assert.AreEqual(TablePay, _meals[0].Money);
        }

        // AC-EAT-01
        [TestCase(CustomerRig.Soda, 0f, true)]
        [TestCase(CustomerRig.Noodle, Chance, true)]
        [TestCase(CustomerRig.Noodle, 0f, false)]
        public void Pay_NothingToEatNoLuckOrNoStool_GoesHome(int shelf, float luck, bool hasStool)
        {
            _luck.Value = luck;
            if (hasStool) Put(LayoutRig.Stool, 9, 5);
            _rig.Spawn(1, shelf);

            _rig.Until(() => _rig.All.Count == 0);

            CollectionAssert.IsEmpty(_meals);
        }

        // AC-EAT-04
        [Test]
        public void Pay_TwoGuestsOneStool_OnlyOneSits()
        {
            Put(LayoutRig.Stool, 9, 5);
            CustomerInfo first = _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => first.Hand.Count == 1);
            _rig.Spawn(1, CustomerRig.Noodle);
            int most = 0;

            _rig.Until(() =>
            {
                most = System.Math.Max(most, _eatIn.TakenCount);
                return _rig.All.Count == 0;
            });

            Assert.AreEqual(1, most);
            Assert.GreaterOrEqual(_meals.Count, 1);
        }

        // AC-EAT-05
        [Test]
        public void Decorate_StoolIsPutAway_TheGuestGetsUpAndLeaves()
        {
            int id = _rig.Layout.Put(LayoutRig.Stool, 9, 5);
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => guest.Act == CustomerAct.Eat);
            _rig.Run(1);

            _rig.Decorate(() => _rig.Layout.Layout.Stow(id));

            Assert.AreEqual((CustomerAct.None, 0), (guest.Act, _eatIn.TakenCount));
            _rig.Until(() => _rig.All.Count == 0);
            CollectionAssert.IsEmpty(_meals);
        }

        [Test]
        public void Check_WrongNumbers_AreReported()
        {
            var problems = new List<DataProblem>();

            EatTuning.Check(new EatTuning(null, "", new string[0], 2f, 0f, 0f, -1, -5), "eat", problems);

            Assert.AreEqual(6, problems.Count);
        }

        private Vector2 Put(string decor, int x, int z)
        {
            _rig.Layout.Put(decor, x, z);
            return _rig.Layout.Layout.CellCenter(new Cell(x, z));
        }
    }
}
