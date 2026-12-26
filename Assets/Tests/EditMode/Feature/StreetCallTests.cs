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
    /// <summary>The loudspeaker. AC-CALL-01 to 05.</summary>
    public class StreetCallTests
    {
        private const float Radius = 1.2f, CallTime = 40f, Rest = 150f, More = 1.6f;

        private CustomerRig _rig;
        private StreetCall _call;
        private int _started;

        [SetUp]
        public void SetUp()
        {
            _started = 0;
            _rig = new CustomerRig();
            _call = Create();
            _call.Started += _ => _started++;
        }

        // AC-CALL-01 and 02
        [Test]
        public void Tick_ShopkeeperWalksPast_CallsThenRestsThenIsReady()
        {
            Tick();
            Assert.IsFalse(_call.IsReady);
            _rig.Layout.Put(LayoutRig.Lamp, 9, 5);
            Vector2 place = _rig.Layout.Layout.CellCenter(new Cell(9, 5));
            _rig.Shopkeeper.Position = place + new Vector2(Radius + 0.1f, 0f);
            Tick();
            Assert.AreEqual((true, false, 1f), (_call.IsReady, _call.IsCalling, _call.GuestFactor));
            Assert.AreEqual(place, _call.Place);

            _rig.Shopkeeper.Position = place + new Vector2(Radius - 0.1f, 0f);
            Tick();
            Assert.AreEqual((false, true, More), (_call.IsReady, _call.IsCalling, _call.GuestFactor));
            Run(CallTime - 1f);
            Assert.IsTrue(_call.IsCalling);
            Run(2f);
            Assert.AreEqual((false, false, 1f), (_call.IsReady, _call.IsCalling, _call.GuestFactor));
            Run(Rest - 5f);
            Assert.AreEqual(1, _started);
            Run(5f);

            Assert.AreEqual(2, _started);
        }

        // AC-CALL-03
        [Test]
        public void Tick_LoudspeakerIsPutAway_StopsAtOnce()
        {
            int id = _rig.Layout.Put(LayoutRig.Lamp, 9, 5);
            _rig.Shopkeeper.Position = _rig.Layout.Layout.CellCenter(new Cell(9, 5));
            Tick();

            _rig.Layout.Layout.Stow(id);
            Tick();

            Assert.AreEqual((false, false, 1f), (_call.IsReady, _call.IsCalling, _call.GuestFactor));
        }

        // AC-CALL-04
        [Test]
        public void Customers_WhileItCalls_ComeFaster()
        {
            double Gap(bool calls)
            {
                _rig = new CustomerRig(tuning: CustomerRig.Numbers(gapMin: 8f, gapMax: 8f));
                _call = Create();
                _rig.Customers.Hear(_call);
                _rig.Until(() => _rig.All.Count == 1);
                double first = _rig.Clock.GameTime;
                if (calls)
                {
                    _rig.Layout.Put(LayoutRig.Lamp, 9, 5);
                    _rig.Shopkeeper.Position = _rig.Layout.Layout.CellCenter(new Cell(9, 5));
                    _call.Tick();
                }

                _rig.Until(() => _rig.All.Count == 2);
                return _rig.Clock.GameTime - first;
            }

            Assert.AreEqual(8.0, Gap(false), 0.06);
            Assert.AreEqual(8.0 / More, Gap(true), 0.06);
        }

        [Test]
        public void Check_WrongNumbers_AreReported()
        {
            var problems = new List<DataProblem>();

            CallTuning.Check(new CallTuning(null, 0f, 0f, -1f, 0.5f), "call", problems);

            Assert.AreEqual(5, problems.Count);
        }

        private StreetCall Create() => new StreetCall(
            _rig.Layout.Layout, LayoutRig.Catalog(), _rig.Shopkeeper, _rig.Clock, _rig.Saves,
            new FakeTuned<CallTuning>(new CallTuning(LayoutRig.Lamp, Radius, CallTime, Rest, More)));

        private void Tick(float seconds = 0.1f)
        {
            _rig.Clock.Tick(seconds);
            _call.Tick();
        }

        private void Run(float seconds)
        {
            for (float time = 0f; time < seconds; time += 0.5f) Tick(0.5f);
        }
    }
}
