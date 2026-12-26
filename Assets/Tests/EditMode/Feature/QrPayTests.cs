using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Guests who pay alone at a sign with a code. AC-QR-01 to 06.</summary>
    public class QrPayTests
    {
        private const float Chance = 0.8f, PayTime = 2.5f;
        private const int MaxUnits = 2, NoodlePrice = 5;

        private readonly ScriptedRandom _luck = new ScriptedRandom();
        private readonly List<PaidInfo> _paid = new List<PaidInfo>();
        private CustomerRig _rig;
        private QrPay _qrPay;

        [SetUp]
        public void SetUp()
        {
            _luck.Value = 0f;
            _paid.Clear();
            Begin(minWaiting: 0);
        }

        // AC-QR-01
        [Test]
        public void Buy_FreeSign_PaysWithoutTheShopkeeper()
        {
            Put(9);
            int before = _rig.Wallet.Balance;
            var units = new List<ItemScannedInfo>();
            _rig.Checkout.ItemScanned += units.Add;
            CustomerInfo guest = _rig.Spawn(2, CustomerRig.Noodle, CustomerRig.Noodle);

            _rig.Until(() => _paid.Count > 0);

            Assert.AreEqual(before + 2 * NoodlePrice, _rig.Wallet.Balance);
            Assert.AreEqual((true, 1, 0), (_paid[0].IsBySign, _paid[0].Streak, _paid[0].Tip));
            Assert.AreEqual(2, units.Count(unit => unit.IsBySign && !unit.IsByHelper && unit.GoodId == "good_noodle"));
            Assert.AreEqual((0, 2, CustomerAct.Happy), (guest.Hand.Count, guest.BagCount, guest.Act));
            Assert.AreEqual((0, 0), (_qrPay.UsedCount, _rig.Customers.WaitingCount));
            _rig.Until(() => _rig.All.Count == 0);
            Assert.AreEqual(1, _paid.Count);
        }

        // AC-QR-02
        [TestCase(MaxUnits, true)]
        [TestCase(MaxUnits + 1, false)]
        public void Buy_ManyUnits_GoToTheCounter(int units, bool isAlone)
        {
            Put(9);
            CustomerInfo guest = Spawn(units);

            _rig.Until(() => _qrPay.UsedCount > 0 || _rig.Customers.WaitingCount > 0);

            Assert.AreEqual(units, guest.Hand.Count);
            Assert.AreEqual(isAlone, _qrPay.UsedCount == 1);
        }

        // AC-QR-02
        [Test]
        public void Buy_NobodyWaits_GoesToTheCounterUntilThereIsAQueue()
        {
            Begin(minWaiting: 1);
            Put(9);
            _rig.SpawnBuyer();
            Assert.AreEqual((1, 0), (_rig.Customers.WaitingCount, _qrPay.UsedCount));

            _rig.Spawn(1, CustomerRig.Noodle);

            _rig.Until(() => _qrPay.UsedCount == 1);
            Assert.AreEqual(1, _rig.Customers.WaitingCount);
        }

        // AC-QR-03
        [TestCase(0f, false)]
        [TestCase(Chance, true)]
        public void Buy_NoSignOrNoLuck_GoesToTheCounter(float luck, bool hasSign)
        {
            _luck.Value = luck;
            if (hasSign) Put(9);

            _rig.SpawnBuyer();

            Assert.AreEqual((1, 0), (_rig.Customers.WaitingCount, _qrPay.UsedCount));
        }

        // AC-QR-04
        [Test]
        public void Buy_SignInUse_TheNextGuestGoesToTheCounter()
        {
            Begin(minWaiting: 0, payTime: 60f);
            Put(9);
            _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => _qrPay.UsedCount == 1);

            _rig.Spawn(1, CustomerRig.Noodle);

            _rig.Until(() => _rig.Customers.WaitingCount == 1);
            Assert.AreEqual(1, _qrPay.UsedCount);
        }

        // AC-QR-05
        [TestCase(false)]
        [TestCase(true)]
        public void Decorate_SignIsPutAway_TheGuestPaysAtTheCounter(bool isAtTheSign)
        {
            int id = Put(9);
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => _qrPay.UsedCount == 1 && guest.IsMoving != isAtTheSign);

            _rig.Decorate(() => _rig.Layout.Layout.Stow(id));

            Assert.AreEqual((0, 1, 1), (_qrPay.UsedCount, _rig.Customers.WaitingCount, guest.Hand.Count));
            _rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            _rig.Until(() => _paid.Count == 1);
            Assert.IsFalse(_paid[0].IsBySign);
        }

        [Test]
        public void Check_WrongNumbers_AreReported()
        {
            var problems = new List<DataProblem>();

            QrPayTuning.Check(new QrPayTuning("", 0, -1, 2f, -1f), "sign", problems);

            Assert.AreEqual(5, problems.Count);
        }

        private int Put(int x) => _rig.Layout.Put(LayoutRig.Stool, x, 5);

        private CustomerInfo Spawn(int wants) =>
            _rig.Spawn(wants, Enumerable.Repeat(CustomerRig.Noodle, wants).ToArray());

        private void Begin(int minWaiting, float payTime = PayTime)
        {
            _rig = new CustomerRig();
            _qrPay = new QrPay(
                _rig.Layout.Layout, LayoutRig.Catalog(),
                new GridPathfinder(_rig.Layout.Layout, _rig.Layout.Tuning, _rig.Log), _rig.Checkout, _luck,
                new FakeTuned<QrPayTuning>(
                    new QrPayTuning(LayoutRig.Stool, MaxUnits, minWaiting, Chance, payTime)));
            _rig.Customers.LetPayAlone(_qrPay);
            _rig.Checkout.Paid += _paid.Add;
        }
    }
}
