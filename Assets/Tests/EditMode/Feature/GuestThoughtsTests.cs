using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>A tap on a guest shows what he thinks. AC-THO-01 to 07.</summary>
    public class GuestThoughtsTests
    {
        private const float ShownTime = 3f, WaitLimit = 12f, TapTime = 0.3f, TapSlop = 12f, TapReach = 24f;
        private const float PixelsPerMetre = 100f;

        private CustomerRig _rig;
        private FingerCapture _finger;
        private FakeRealTime _time;
        private FakeScreen _screen;
        private GuestThoughts _thoughts;
        private int _asked;

        [SetUp]
        public void SetUp() => Begin(new CustomerRig());

        // AC-THO-01
        [Test]
        public void Tap_GuestOnTheWay_ShowsTheGoodAndASmile()
        {
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => Think(guest).Kind == ThoughtKind.Good);

            Tap(guest);

            Assert.IsTrue(_thoughts.TryGet(out CustomerInfo shown, out GuestThought thought));
            Assert.AreSame(guest, shown);
            Assert.AreEqual((ThoughtKind.Good, _rig.Shelves.All[CustomerRig.Noodle].GoodId, GuestMood.Happy), Parts(thought));
            Assert.AreEqual(1, _asked);
        }

        // AC-THO-02
        [Test]
        public void Think_EmptyShelves_TheFaceFallsAndTheGoodIsMissing()
        {
            for (int i = 0; i < _rig.Shelves.All.Count; i++) _rig.SetStock(i, 0);
            CustomerInfo guest = _rig.Spawn(2, CustomerRig.Noodle, 0);

            _rig.Until(() => guest.Act == CustomerAct.Shrug);
            Assert.AreEqual(
                (ThoughtKind.Missing, _rig.Shelves.All[CustomerRig.Noodle].GoodId, GuestMood.SoSo), Parts(Think(guest)));

            _rig.Until(() => guest.Act == CustomerAct.Wave);
            Assert.AreEqual(
                (ThoughtKind.Missing, _rig.Shelves.All[CustomerRig.Soda].GoodId, GuestMood.Sad), Parts(Think(guest)));

            _rig.Until(() => guest.IsMoving);
            Assert.AreEqual((ThoughtKind.Missing, GuestMood.Sad), (Think(guest).Kind, Think(guest).Mood));
        }

        [Test]
        public void Think_WaitsTooLongToPay_IsNotSoHappy()
        {
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => Think(guest).Kind == ThoughtKind.Pay);
            Assert.AreEqual(GuestMood.Happy, Think(guest).Mood);

            _rig.Run(WaitLimit + 1f);

            Assert.AreEqual((ThoughtKind.Pay, (string)null, GuestMood.SoSo), Parts(Think(guest)));
        }

        [Test]
        public void Think_HasPaid_OnlySmiles()
        {
            Begin(new CustomerRig(isAtCounter: true));
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);

            _rig.Until(() => guest.Act == CustomerAct.Happy);

            Assert.AreEqual((ThoughtKind.None, (string)null, GuestMood.Happy), Parts(Think(guest)));
        }

        // AC-THO-03
        [TestCase(0.1f, 0f, 0f, false, true)]
        [TestCase(0.1f, 11f, 0f, false, true)]
        [TestCase(0.1f, 13f, 0f, false, false)]
        [TestCase(0.4f, 0f, 0f, false, false)]
        [TestCase(0.1f, 0f, 23f, false, true)]
        [TestCase(0.1f, 0f, 25f, false, false)]
        [TestCase(0.1f, 0f, 0f, true, false)]
        public void Tap_OnlyAShortTouchOnTheBodyCounts(float held, float moved, float beside, bool isTakenAway, bool isShown)
        {
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);
            Vector2 place = MiddleOf(guest) + new Vector2(beside * _screen.PixelsPerDp, 0f);

            Tap(place, held, moved * _screen.PixelsPerDp, isTakenAway);

            Assert.AreEqual(isShown, _thoughts.TryGet(out _, out _));
        }

        // AC-THO-04
        [Test]
        public void Tap_TwoGuestsInReach_TakesTheNearerOne()
        {
            CustomerInfo first = _rig.Spawn(1);
            _rig.Run(0.2);
            CustomerInfo second = _rig.Spawn(1);

            Tap(Vector2.Lerp(MiddleOf(first), MiddleOf(second), 0.6f));

            Assert.IsTrue(_thoughts.TryGet(out CustomerInfo shown, out _));
            Assert.AreSame(second, shown);
        }

        // AC-THO-05
        [Test]
        public void Tap_TheTimeIsOver_TheBubbleGoes()
        {
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);
            Tap(guest);
            double startedAt = _thoughts.StartedAt;

            _rig.Run(ShownTime - 0.5f);
            Tap(guest);
            Assert.AreEqual(startedAt, _thoughts.StartedAt);
            _rig.Run(ShownTime - 0.5f);
            Assert.IsTrue(_thoughts.TryGet(out _, out _));
            _rig.Run(1);

            Assert.IsFalse(_thoughts.TryGet(out _, out _));
        }

        // AC-THO-06
        [Test]
        public void Tap_WhileDecorating_ShowsNothing()
        {
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);

            _rig.Decorate(() => Tap(guest));

            Assert.AreEqual((0, 0), (_asked, _thoughts.CustomerId));
        }

        // AC-THO-07
        [Test]
        public void Tick_TheBubbleIsUp_AllocatesNothing()
        {
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);
            Tap(guest);

            Assert.That(
                () =>
                {
                    _thoughts.Tick();
                    _thoughts.TryGet(out _, out _);
                },
                Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Check_WrongNumbers_AreReported()
        {
            var problems = new List<DataProblem>();

            ThoughtTuning.Check(new ThoughtTuning(0f, -1f, 0f, 0f, 0f), "thoughts", problems);

            Assert.AreEqual(5, problems.Count);
        }

        private static (ThoughtKind, string, GuestMood) Parts(GuestThought thought) =>
            (thought.Kind, thought.GoodId, thought.Mood);

        private void Begin(CustomerRig rig)
        {
            _rig = rig;
            _finger = new FingerCapture();
            _time = new FakeRealTime();
            _screen = new FakeScreen();
            _asked = 0;
            _thoughts = new GuestThoughts(
                rig.Customers, _finger, new FlatPlaces(), _screen, rig.Decor, rig.Clock, _time,
                new FakeTuned<ThoughtTuning>(new ThoughtTuning(ShownTime, WaitLimit, TapTime, TapSlop, TapReach)));
            _thoughts.Asked += () => _asked++;
        }

        private GuestThought Think(CustomerInfo guest)
        {
            Assert.IsTrue(_rig.Customers.TryGetThought(guest.Id, WaitLimit, out _, out GuestThought thought));
            return thought;
        }

        private void Tap(CustomerInfo guest) => Tap(MiddleOf(guest));

        private void Tap(Vector2 place, float held = 0.1f, float moved = 0f, bool isTakenAway = false)
        {
            _finger.TryPress(1, place - new Vector2(0f, moved));
            _thoughts.Tick();
            _time.RealTime += held;
            _finger.Release(1, place, isTakenAway);
            _thoughts.Tick();
        }

        private static Vector2 MiddleOf(CustomerInfo guest) => FlatPlaces.FeetOf(guest) + FlatPlaces.Up / 2f;

        // The shop seen from above, with everybody one metre tall.
        private sealed class FlatPlaces : IGuestPlaces
        {
            public static readonly Vector2 Up = new Vector2(0f, PixelsPerMetre);

            public static Vector2 FeetOf(CustomerInfo guest) => guest.Position * PixelsPerMetre;

            public void BodyOf(CustomerInfo guest, out Vector2 feet, out Vector2 head)
            {
                feet = FeetOf(guest);
                head = feet + Up;
            }
        }
    }
}
