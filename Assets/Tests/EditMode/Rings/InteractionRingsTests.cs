using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Rings
{
    /// <summary>Story 001: going in and out, standing still, the order of the spots and the disc.</summary>
    public class InteractionRingsTests
    {
        private const string Counter = RingRig.Counter;
        private const string Computer = RingRig.Computer;
        private const string Delivery = RingRig.Delivery;
        private const string Noodle = RingRig.Noodle;
        private const string Soda = RingRig.Soda;

        private RingRig _rig;

        // The first frame after loading is special: story 002.
        [SetUp]
        public void SetUp()
        {
            _rig = new RingRig();
            _rig.Tick();
        }

        // AC-1

        [Test] // AC-RNG-01
        public void Counter_ComingIn_EntersAndActivatesInOneFrame()
        {
            _rig.Stand(Counter, 0.7f);
            Assert.IsEmpty(_rig.Take());

            _rig.Place(Counter, 0.55f);
            _rig.Tick(isMoving: true);

            CollectionAssert.AreEqual(new[] { "Entered " + Counter, "Activated " + Counter }, _rig.Take());
            Assert.IsTrue(_rig.Rings.IsActivated(Counter));
        }

        [Test] // AC-RNG-02
        public void Counter_GoingOut_LeavesOnlyPastTheMargin()
        {
            _rig.Stand(Counter, 0.5f);
            _rig.Take();

            _rig.Stand(Counter, 0.65f);
            Assert.IsEmpty(_rig.Take());
            CollectionAssert.AreEqual(new[] { Counter }, _rig.Rings.InsideSpots);

            _rig.Stand(Counter, 0.71f);
            CollectionAssert.AreEqual(new[] { "Exited " + Counter }, _rig.Take());
            Assert.IsEmpty(_rig.Rings.InsideSpots);
            Assert.IsFalse(_rig.Rings.IsActivated(Counter));
        }

        [Test]
        public void Counter_ExactlyAtTheRadius_IsStillOutside()
        {
            _rig.Stand(Counter, 0.6f);

            Assert.IsEmpty(_rig.Take());
        }

        [TestCase(Counter, 0.6f)]
        [TestCase(Computer, 0.55f)]
        [TestCase(Delivery, 0.95f)]
        [TestCase(Noodle, 1.1f)]
        public void Spot_EachKind_HasItsOwnRadius(string spot, float radius)
        {
            // To the left, away from the other shelf.
            _rig.Stand(spot, -radius - 0.01f);
            CollectionAssert.DoesNotContain(_rig.Rings.InsideSpots, spot);

            _rig.Stand(spot, -radius + 0.01f);
            CollectionAssert.Contains(_rig.Rings.InsideSpots, spot);
            Assert.AreEqual(radius, _rig.Rings.Radius(spot));
        }

        [Test] // AC-RNG-03
        public void Counter_ShakingAtTheEdge_EntersOnce()
        {
            for (int i = 0; i < 60; i++) _rig.Stand(Counter, i % 2 == 0 ? 0.65f : 0.55f);

            CollectionAssert.AreEqual(new[] { "Entered " + Counter, "Activated " + Counter }, _rig.Take());
        }

        [Test] // AC-RNG-08
        public void Counter_WalkingInside_StaysActivated()
        {
            _rig.Stand(Counter, 0f);
            _rig.Take();

            for (int i = 0; i < 20; i++)
            {
                _rig.Place(Counter, 0.5f - i * 0.05f);
                _rig.Tick(isMoving: true);
                Assert.IsTrue(_rig.Rings.IsActivated(Counter));
            }

            Assert.IsEmpty(_rig.Take());
        }

        // AC-RNG-10: the rings only know the shopkeeper, so a customer cannot set them off.
        [Test]
        public void Tick_ShopkeeperFarAway_RaisesNothing()
        {
            _rig.Tick(100);

            Assert.IsEmpty(_rig.Take());
        }

        [Test]
        public void Counter_ToComputerInOneFrame_LeavesFirst()
        {
            _rig.Stand(Counter, 0f);
            _rig.Take();

            _rig.Stand(Computer, 0f);

            CollectionAssert.AreEqual(new[] { "Exited " + Counter, "Entered " + Computer }, _rig.Take());
        }

        // AC-2

        [Test] // AC-RNG-04
        public void Computer_StandingStill_ActivatesOnceAfterItsTime()
        {
            _rig.Stand(Computer, 0f, frames: 3);
            CollectionAssert.AreEqual(new[] { "Entered " + Computer }, _rig.Take());
            Assert.IsFalse(_rig.Rings.IsActivated(Computer));

            _rig.Tick();
            CollectionAssert.AreEqual(new[] { "Activated " + Computer }, _rig.Take());
            Assert.IsTrue(_rig.Rings.IsActivated(Computer));
        }

        [Test] // AC-RNG-05
        public void Computer_OneStep_CountsFromZeroAgain()
        {
            _rig.Stand(Computer, 0f, frames: 3);
            _rig.Tick(isMoving: true);
            _rig.Tick(3);
            CollectionAssert.AreEqual(new[] { "Entered " + Computer }, _rig.Take());

            _rig.Tick();
            CollectionAssert.AreEqual(new[] { "Activated " + Computer }, _rig.Take());
        }

        [Test] // AC-RNG-06
        public void Computer_StayingLong_ActivatesAgainOnlyAfterLeaving()
        {
            _rig.Stand(Computer, 0f, frames: 4);
            _rig.Take();
            _rig.Tick(160);
            _rig.Tick(isMoving: true);
            _rig.Tick(10);
            Assert.IsEmpty(_rig.Take());

            // Both visits without a step, so only going in sets the time back.
            _rig.Stand(Computer, 2f);
            _rig.Stand(Computer, 0f, frames: 3);
            CollectionAssert.AreEqual(new[] { "Exited " + Computer, "Entered " + Computer }, _rig.Take());

            _rig.Tick();
            CollectionAssert.AreEqual(new[] { "Activated " + Computer }, _rig.Take());
        }

        [TestCase(1f / 30f)] // AC-RNG-07
        [TestCase(1f / 60f)]
        [TestCase(0.1f)]
        public void Computer_WalkingThrough_DoesNotActivate(float delta)
        {
            _rig.Shopkeeper.IsMoving = true;
            for (float x = -1.5f; x < 1.5f; x += 3.6f * delta)
            {
                _rig.Place(Computer, x);
                _rig.Rings.Tick(delta);
            }

            CollectionAssert.AreEqual(new[] { "Entered " + Computer, "Exited " + Computer }, _rig.Take());
        }

        [Test] // AC-RNG-15
        public void Computer_OneLongFrame_CountsAsATenthOfASecond()
        {
            _rig.Place(Computer, 0f);
            _rig.Rings.Tick(0.5f);
            _rig.Rings.Tick(0.5f);
            CollectionAssert.AreEqual(new[] { "Entered " + Computer }, _rig.Take());

            _rig.Rings.Tick(0.5f);
            CollectionAssert.AreEqual(new[] { "Activated " + Computer }, _rig.Take());
        }

        [Test]
        public void Computer_NegativeStep_DoesNotCountBackwards()
        {
            _rig.Stand(Computer, 0f, frames: 3);
            _rig.Rings.Tick(-1f);
            _rig.Take();

            _rig.Tick();

            CollectionAssert.AreEqual(new[] { "Activated " + Computer }, _rig.Take());
        }

        // Small steps add up to a hair less than the sum.
        [Test]
        public void Computer_SixtyFramesASecond_ActivatesOnFrameFifteen()
        {
            _rig.Place(Computer, 0f);
            for (int i = 0; i < 14; i++) _rig.Rings.Tick(1f / 60f);
            CollectionAssert.AreEqual(new[] { "Entered " + Computer }, _rig.Take());

            _rig.Rings.Tick(1f / 60f);

            CollectionAssert.AreEqual(new[] { "Activated " + Computer }, _rig.Take());
        }

        // AC-3

        [Test] // AC-RNG-09
        public void Shelves_InTwoAreas_ListsTheNearerFirst()
        {
            // 0.5 m from the noodles, 0.6 m from the soda.
            _rig.Stand(Noodle, 0.5f);

            CollectionAssert.AreEqual(new[] { Noodle, Soda }, _rig.Rings.InsideSpots);
            CollectionAssert.AreEqual(
                new[] { "Entered " + Noodle, "Activated " + Noodle, "Entered " + Soda, "Activated " + Soda },
                _rig.Take());

            // Nobody goes in or out, but the order changes.
            _rig.Stand(Noodle, 0.6f);
            CollectionAssert.AreEqual(new[] { Soda, Noodle }, _rig.Rings.InsideSpots);
            Assert.IsEmpty(_rig.Take());
        }

        // 0.5 m of 0.6 is farther in than 0.6 m of 1.1.
        [Test]
        public void InsideSpots_DifferentSizes_ComparesShareOfTheRadius()
        {
            var rig = new RingRig(
                true,
                new SpotDef("spot_a", SpotKind.Counter, new Vector2(-0.5f, 0f)),
                new SpotDef("spot_b", SpotKind.Shelf, new Vector2(0.6f, 0f)));
            rig.Shopkeeper.Position = Vector2.Zero;

            rig.Tick();

            CollectionAssert.AreEqual(new[] { "spot_b", "spot_a" }, rig.Rings.InsideSpots);
        }

        [Test]
        public void InsideSpots_SameShare_ComparesTheIds()
        {
            var rig = new RingRig(
                true,
                new SpotDef("spot_b", SpotKind.Shelf, new Vector2(0.5f, 0f)),
                new SpotDef("spot_a", SpotKind.Shelf, new Vector2(-0.5f, 0f)),
                new SpotDef("spot_B", SpotKind.Shelf, new Vector2(0f, 0.5f)));
            rig.Shopkeeper.Position = Vector2.Zero;

            rig.Tick();

            CollectionAssert.AreEqual(new[] { "spot_B", "spot_a", "spot_b" }, rig.Rings.InsideSpots);
        }

        // The order at the time of leaving, and the list no longer has either.
        [Test]
        public void Shelves_LeavingBoth_RaisesTheNearerFirst()
        {
            _rig.Stand(Noodle, 0.6f);
            _rig.Take();
            var left = new List<int>();
            _rig.Rings.Exited += _ => left.Add(_rig.Rings.InsideSpots.Count);

            _rig.Stand(Counter, 5f);

            CollectionAssert.AreEqual(new[] { "Exited " + Soda, "Exited " + Noodle }, _rig.Take());
            CollectionAssert.AreEqual(new[] { 0, 0 }, left);
        }

        // AC-4

        [TestCase(0f, 0f)]
        [TestCase(0.5f, 0.552f)]
        [TestCase(1f, 1.104f)]
        [TestCase(1.5f, 1.104f)] // AC-RNG-14
        [TestCase(-0.2f, 0f)]
        [TestCase(float.NaN, 0f)]
        public void Disc_ProgressOfTheCounter_HasTheWidthOfTheGdd(float progress, float diameter)
        {
            _rig.Rings.SetProgress(Counter, progress);

            Assert.AreEqual(diameter, _rig.Rings.DiscDiameter(Counter), 0.0001f);
            Assert.AreEqual(0f, _rig.Rings.DiscDiameter(Computer));
        }

        [Test]
        public void Numbers_ChangedWhilePlaying_WorkAtOnce()
        {
            _rig.Stand(Counter, 0.7f);
            _rig.Tuning.Value = RingRig.Numbers(counter: 0.8f, stillTime: 0f);

            _rig.Tick();
            Assert.AreEqual(0.8f, _rig.Rings.Radius(Counter));
            _rig.Stand(Computer, 0f);

            CollectionAssert.AreEqual(
                new[]
                {
                    "Entered " + Counter, "Activated " + Counter, "Exited " + Counter,
                    "Entered " + Computer, "Activated " + Computer,
                },
                _rig.Take());
        }

        [Test]
        public void AnyCall_UnknownSpot_LogsAnErrorAndDoesNothing()
        {
            Assert.IsFalse(_rig.Rings.IsActivated("spot_x"));
            Assert.AreEqual(0f, _rig.Rings.Radius("spot_x"));
            Assert.AreEqual(0f, _rig.Rings.DiscDiameter("spot_x"));
            _rig.Rings.SetProgress("spot_x", 1f);

            Assert.AreEqual(4, _rig.Log.Errors.Count(text => text.Contains("spot_x")));
        }

        [TestCase("spot_a", "spot_a")]
        [TestCase("spot_a", " ")]
        [TestCase("spot_a", null)]
        public void Create_NoIdOrTheSameTwice_Throws(string first, string second)
        {
            Assert.Throws<ArgumentException>(() => new RingRig(
                true, new SpotDef(first, SpotKind.Shelf, default), new SpotDef(second, SpotKind.Shelf, default)));
        }

        [Test]
        public void Spots_AfterCreation_AreAllThereInOrder()
        {
            CollectionAssert.AreEqual(RingRig.Defs.Select(def => def.Id), _rig.Rings.Spots.Select(spot => spot.Id));
            CollectionAssert.AreEqual(
                RingRig.Defs.Select(def => def.Center), _rig.Rings.Spots.Select(spot => spot.Center));
        }

        [Test]
        public void Tick_GoingInAndOut_AllocatesNothing()
        {
            var rings = new InteractionRings(
                RingRig.Defs, _rig.Shopkeeper, _rig.Clock, _rig.Saves, _rig.Tuning, _rig.Log);
            int events = 0;
            rings.Entered += _ => events++;
            rings.Exited += _ => events++;
            rings.Tick(RingRig.Step);

            Assert.That(
                () =>
                {
                    for (int i = 0; i < 50; i++)
                    {
                        _rig.Shopkeeper.Position = new Vector2(0.55f, i % 2 == 0 ? 10f : 0f);
                        rings.Tick(RingRig.Step);
                    }
                },
                Is.Not.AllocatingGCMemory());
            Assert.Greater(events, 100);
        }
    }
}
