using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The whole alley wants one good. AC-CRZ-01 to 05 and 07.</summary>
    public class CrazeTests
    {
        private const float Chance = 0.6f, Delay = 8f, Length = 40f, Pull = 5f;
        private const int FirstLevel = 3;

        // The afternoon begins at 80 and the morning at 220, in seconds of the day.
        private const double BeforeAfternoon = 79, BeforeMorning = 219;

        private readonly ScriptedRandom _luck = new ScriptedRandom();
        private readonly List<string> _started = new List<string>();
        private CustomerRig _rig;
        private Craze _craze;
        private int _level;

        [SetUp]
        public void SetUp()
        {
            _luck.Value = 0f;
            _luck.Picks.Clear();
            _started.Clear();
            _level = FirstLevel;
            Begin(BeforeAfternoon);
        }

        // AC-CRZ-01 and 04
        [Test]
        public void Phase_WithLuck_OneGoodIsWantedForAWhile()
        {
            _luck.Picks.Enqueue(CustomerRig.Snack);

            Run(1 + Delay - 0.5);
            Assert.IsNull(_craze.GoodId);
            Run(1);
            Assert.AreEqual(BoxRig.Snack, _craze.GoodId);
            Assert.IsTrue(_craze.Is(BoxRig.Snack) && !_craze.Is(BoxRig.Soda) && !_craze.Is(null));
            Run(Length - 2);
            Assert.AreEqual(BoxRig.Snack, _craze.GoodId);
            Run(2);

            Assert.IsNull(_craze.GoodId);
            CollectionAssert.AreEqual(new[] { BoxRig.Snack }, _started);
        }

        // AC-CRZ-05
        [TestCase(Chance, FirstLevel)]
        [TestCase(0f, FirstLevel - 1)]
        public void Phase_NoLuckOrANewShop_NothingHappens(float luck, int level)
        {
            _luck.Value = luck;
            _level = level;

            Run(1 + Delay + 1);

            Assert.IsNull(_craze.GoodId);
        }

        // AC-CRZ-02
        [Test]
        public void Choose_TheGoodOfTheTimeAndTheLastOne_AreLeftOut()
        {
            Begin(BeforeMorning, BoxRig.CreateCatalog(BoxRig.Noodle, Array.Empty<DecorSource>()));

            Run(1 + Delay + 1);
            Assert.AreEqual(BoxRig.Soda, _craze.GoodId);
            Run(110);

            CollectionAssert.AreEqual(new[] { BoxRig.Soda, BoxRig.Noodle }, _started);
        }

        // AC-CRZ-03
        [Test]
        public void Guest_WhileItLasts_GoesThereAndTakesOneMore()
        {
            _rig.Customers.Crave(_craze);
            _luck.Picks.Enqueue(CustomerRig.Candy);
            Run(1 + Delay + 1);

            // Half of the pulls 1, 1, 1 and 5 is in the last shelf.
            _rig.Random.Value = 0.5f;
            CustomerInfo guest = _rig.Spawn(1);
            _rig.Until(() => guest.Hand.Count == 2);

            Assert.IsTrue(guest.Hand[0].GoodId == BoxRig.Candy && guest.Hand[1].GoodId == BoxRig.Candy);
        }

        // AC-CRZ-04
        [Test]
        public void Shelf_SellsSomethingElseNow_TheCrazeIsOver()
        {
            Run(1 + Delay + 1);
            Assert.AreEqual(BoxRig.Noodle, _craze.GoodId);

            _rig.SetStock(CustomerRig.Noodle, 0);
            Assert.IsTrue(_rig.Shelves.TrySetGood(_rig.Shelves.All[CustomerRig.Noodle].Id, BoxRig.Coffee));
            Run(0.1);

            Assert.AreEqual(((string)null, BoxRig.Noodle), (_craze.GoodId, _craze.LastGoodId));
        }

        // AC-CRZ-07
        [Test]
        public void Tick_WhileItLasts_AllocatesNothing()
        {
            Run(1 + Delay + 1);

            Assert.That(() => _craze.Tick(), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Check_WrongNumbers_AreReported()
        {
            var problems = new List<DataProblem>();

            CrazeTuning.Check(new CrazeTuning(2f, -1f, 0f, 0f, 0), "craze", problems);

            Assert.AreEqual(5, problems.Count);
        }

        private void Begin(double timeOfDay, IItemCatalog catalog = null)
        {
            _rig = new CustomerRig(timeOfDay: timeOfDay);
            _craze = new Craze(
                _rig.Shelves, catalog ?? _rig.Catalog, _rig.Clock, _rig.Saves, _luck, () => _level,
                new FakeTuned<CrazeTuning>(new CrazeTuning(Chance, Delay, Length, Pull, FirstLevel)));
            _craze.Started += _started.Add;
        }

        private void Run(double seconds)
        {
            for (int i = (int)Math.Round(seconds / CustomerRig.Frame); i > 0; i--)
            {
                _rig.Tick();
                _craze.Tick();
            }
        }
    }
}
