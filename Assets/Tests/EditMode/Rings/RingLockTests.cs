using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Rings
{
    /// <summary>Story 002: nothing works while the game loads or the clock is stopped.</summary>
    public class RingLockTests
    {
        private const string Counter = RingRig.Counter;
        private const string Computer = RingRig.Computer;
        private const string Delivery = RingRig.Delivery;

        // AC-1

        [Test] // AC-RNG-23
        public void Loading_StandingInTheCounter_StartsInTheFirstFrameAfterIt()
        {
            var rig = new RingRig(isLoaded: false);
            rig.Stand(Counter, 0f, frames: 30);
            Assert.IsEmpty(rig.Take());
            Assert.IsTrue(rig.Rings.IsLocked);

            rig.Saves.IsLoaded = true;
            Assert.IsFalse(rig.Rings.IsLocked);
            rig.Tick();

            CollectionAssert.AreEqual(
                new[] { $"Entered {Counter} by lock", $"Activated {Counter} by lock" }, rig.Take());
        }

        [Test]
        public void Loading_NobodyInside_LaterVisitIsWalkedIn()
        {
            var rig = new RingRig();
            rig.Tick();

            rig.Stand(Counter, 0f);

            CollectionAssert.AreEqual(new[] { "Entered " + Counter, "Activated " + Counter }, rig.Take());
        }

        // AC-2

        [TestCase(PauseReason.Decor)] // AC-RNG-11
        [TestCase(PauseReason.Background)]
        public void Clock_StopsAndGoesOn_LeavesAndComesBack(PauseReason reason)
        {
            RingRig rig = StandIn(Counter);

            rig.Clock.AddPause(reason);
            Assert.IsTrue(rig.Rings.IsLocked);
            rig.Tick(5);
            CollectionAssert.AreEqual(new[] { $"Exited {Counter} by lock" }, rig.Take());
            Assert.IsEmpty(rig.Rings.InsideSpots);

            rig.Clock.RemovePause(reason);
            rig.Tick(5);
            CollectionAssert.AreEqual(
                new[] { $"Entered {Counter} by lock", $"Activated {Counter} by lock" }, rig.Take());
        }

        [Test] // AC-RNG-12
        public void Clock_Stopped_WalkingInRaisesNothing()
        {
            var rig = new RingRig();
            rig.Tick();
            rig.Clock.AddPause(PauseReason.Background);

            rig.Stand(Counter, 0f, frames: 10);
            rig.Stand(Counter, 5f, frames: 10);

            Assert.IsEmpty(rig.Take());
        }

        // Android can send the way out and the return between two frames.
        [Test]
        public void Clock_StopsAndGoesOnBetweenTwoFrames_LeavesAndComesBack()
        {
            RingRig rig = StandIn(Counter);

            rig.Clock.AddPause(PauseReason.Background);
            rig.Clock.RemovePause(PauseReason.Background);
            rig.Tick();

            CollectionAssert.AreEqual(
                new[]
                {
                    $"Exited {Counter} by lock", $"Entered {Counter} by lock", $"Activated {Counter} by lock",
                },
                rig.Take());
        }

        // Decorating, then the app goes away and comes back, then the decorating ends.
        [Test]
        public void Clock_TwoReasons_CountAsOneStop()
        {
            RingRig rig = StandIn(Delivery, 1f);

            rig.Clock.AddPause(PauseReason.Decor);
            rig.Tick();
            rig.Clock.AddPause(PauseReason.Background);
            rig.Tick();
            rig.Clock.RemovePause(PauseReason.Background);
            rig.Tick();
            CollectionAssert.AreEqual(new[] { $"Exited {Delivery} by lock" }, rig.Take());

            rig.Clock.RemovePause(PauseReason.Decor);
            rig.Tick();

            CollectionAssert.AreEqual(
                new[] { $"Entered {Delivery} by lock", $"Activated {Delivery} by lock" }, rig.Take());
        }

        // AC-3

        [Test] // AC-RNG-21
        public void Computer_AfterAStop_IsActivatedWithoutTheEvent()
        {
            RingRig rig = StandIn(Computer);

            rig.LockAndUnlock();
            CollectionAssert.AreEqual(
                new[] { $"Exited {Computer} by lock", $"Entered {Computer} by lock" }, rig.Take());
            Assert.IsTrue(rig.Rings.IsActivated(Computer));
            rig.Tick(20);
            Assert.IsEmpty(rig.Take());

            rig.Stand(Computer, 2f);
            rig.Stand(Computer, 0f, frames: 4);
            CollectionAssert.AreEqual(
                new[] { "Exited " + Computer, "Entered " + Computer, "Activated " + Computer }, rig.Take());
        }

        // Rule 7: also when the shopkeeper had not stood long enough before the stop.
        [Test]
        public void Computer_StopBeforeItWasActivated_IsActivatedWithoutTheEvent()
        {
            var rig = new RingRig();
            rig.Tick();
            rig.Stand(Computer, 0f, frames: 2);
            rig.Take();

            rig.LockAndUnlock();
            Assert.IsTrue(rig.Rings.IsActivated(Computer));
            rig.Tick(20);

            CollectionAssert.AreEqual(
                new[] { $"Exited {Computer} by lock", $"Entered {Computer} by lock" }, rig.Take());
        }

        // AC-4

        [Test] // AC-RNG-22
        public void Delivery_StopThenWalk_OnlyTheStopIsFlagged()
        {
            RingRig rig = StandIn(Delivery);

            rig.LockAndUnlock();
            string[] events = rig.Take();
            Assert.AreEqual(3, events.Length);
            Assert.IsTrue(events.All(text => text.EndsWith("by lock")));

            rig.Stand(Delivery, 2f);
            rig.Stand(Delivery, 0f);
            CollectionAssert.AreEqual(
                new[] { "Exited " + Delivery, "Entered " + Delivery, "Activated " + Delivery }, rig.Take());
        }

        [Test] // AC-RNG-24
        public void Delivery_StopBetweenRadiusAndMargin_IsStillInside()
        {
            RingRig rig = StandIn(Delivery, 1f);

            rig.LockAndUnlock();
            CollectionAssert.AreEqual(
                new[]
                {
                    $"Exited {Delivery} by lock", $"Entered {Delivery} by lock", $"Activated {Delivery} by lock",
                },
                rig.Take());

            rig.Stand(Delivery, 1.06f, frames: 3);
            CollectionAssert.AreEqual(new[] { "Exited " + Delivery }, rig.Take());
        }

        // What was remembered counts for one frame only.
        [Test]
        public void Delivery_MovedOutDuringTheStop_IsForgotten()
        {
            RingRig rig = StandIn(Delivery, 1f);
            rig.Clock.AddPause(PauseReason.Decor);
            rig.Tick();
            rig.Place(Delivery, 2f);
            rig.Clock.RemovePause(PauseReason.Decor);
            rig.Tick();
            rig.Take();

            rig.Stand(Delivery, 1f);

            Assert.IsEmpty(rig.Take());
        }

        // The events of one frame are a list. A listener may stop the clock in the middle of it.
        [Test]
        public void Listener_StopsTheClockOnExited_NothingIsEnteredInThatFrame()
        {
            RingRig rig = StandIn(Counter);
            rig.Rings.Exited += spot =>
            {
                if (!spot.CausedByLock) rig.Clock.AddPause(PauseReason.Decor);
            };

            rig.Stand(Delivery, 0f, frames: 3);
            CollectionAssert.AreEqual(new[] { "Exited " + Counter }, rig.Take());

            rig.Clock.RemovePause(PauseReason.Decor);
            rig.Tick();
            CollectionAssert.AreEqual(
                new[] { $"Entered {Delivery} by lock", $"Activated {Delivery} by lock" }, rig.Take());
        }

        [Test]
        public void Listener_StopsTheClockOnEntered_NothingIsActivatedInThatFrame()
        {
            var rig = new RingRig();
            rig.Tick();
            rig.Rings.Entered += spot =>
            {
                if (!spot.CausedByLock) rig.Clock.AddPause(PauseReason.Decor);
            };

            rig.Stand(Counter, 0f, frames: 3);
            CollectionAssert.AreEqual(new[] { "Entered " + Counter, $"Exited {Counter} by lock" }, rig.Take());

            rig.Clock.RemovePause(PauseReason.Decor);
            rig.Tick();
            CollectionAssert.AreEqual(
                new[] { $"Entered {Counter} by lock", $"Activated {Counter} by lock" }, rig.Take());
        }

        // Inside by walking. The distance may be between the radius and the margin.
        private static RingRig StandIn(string spotId, float distance = 0f)
        {
            var rig = new RingRig();
            rig.Tick();
            rig.Stand(spotId, 0f, frames: 5);
            rig.Stand(spotId, distance);
            rig.Take();
            CollectionAssert.AreEqual(new[] { spotId }, rig.Rings.InsideSpots);
            return rig;
        }
    }
}
