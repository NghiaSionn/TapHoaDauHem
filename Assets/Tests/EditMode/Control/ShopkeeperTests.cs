using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Control
{
    /// <summary>Shopkeeper-control story 003: speed, facing, steps and standing still.</summary>
    public class ShopkeeperTests
    {
        private const float MaxSpeed = 3.6f;
        private const float Frame = ControlRig.Frame;

        // AC-1

        [TestCase(0.05f, 0f)]
        [TestCase(0.1f, 0f)]
        [TestCase(0.3f, 1.8f)]
        [TestCase(0.5f, MaxSpeed)]
        [TestCase(1f, MaxSpeed)]
        public void Tick_SteadyTilt_GivesTheSpeedOfTheGdd(float tilt, float speed)
        {
            var rig = new ControlRig();
            rig.Steer(new Vector2(1f, 1f), tilt);
            rig.Run(0.5f);

            Assert.AreEqual(speed, rig.RunFrameAndMeasure(), 0.05f);
            Assert.AreEqual(speed / MaxSpeed, rig.Shopkeeper.SpeedFactor, 0.001f);
            Assert.AreEqual(speed > 0f, rig.Shopkeeper.IsMoving);
        }

        [Test]
        public void Tick_FullTiltThenRelease_StartsAndStopsInTime()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 1f);
            float[] speeds = Enumerable.Range(0, 5).Select(_ => rig.RunFrameAndMeasure()).ToArray();

            Assert.AreEqual(1.5f, speeds[0], 0.01f);
            Assert.AreEqual(3f, speeds[1], 0.01f);
            Assert.AreEqual(MaxSpeed, speeds[3], 0.01f);

            Vector2 released = rig.Shopkeeper.Position;
            rig.Release();
            rig.Run(2f * Frame);

            Assert.AreEqual(0f, rig.RunFrameAndMeasure());
            Assert.Less(Vector2.Distance(released, rig.Shopkeeper.Position), 0.15f);
            Assert.Greater(Vector2.Distance(released, rig.Shopkeeper.Position), 0.01f);
        }

        [Test]
        public void Tick_SlowingDownToAWalk_UsesTheStopTime()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 1f);
            rig.Run(0.5f);

            rig.Steer(Vector2.UnitX, 0.2f);

            // 3.6 - 3.6 / 0.06 / 30 is 1.6. With the start time it would be 2.1.
            Assert.AreEqual(1.6f, rig.RunFrameAndMeasure(), 0.01f);
        }

        [TestCase(0f, 0f, 1f)]
        [TestCase(90f, 1f, 0f)]
        [TestCase(180f, 0f, -1f)]
        [TestCase(270f, -1f, 0f)]
        public void Tick_SteerUp_GoesWhereTheCameraLooks(float yaw, float x, float z)
        {
            var rig = new ControlRig();
            rig.Camera.YawDegrees = yaw;
            Vector2 start = rig.Shopkeeper.Position;

            rig.Steer(Vector2.UnitY, 1f);
            rig.Run(1f);

            Vector2 way = Vector2.Normalize(rig.Shopkeeper.Position - start);
            Assert.AreEqual(x, way.X, 0.001f);
            Assert.AreEqual(z, way.Y, 0.001f);
        }

        [Test]
        public void Tick_LongFrame_CountsAsATenthOfASecond()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 1f);
            rig.Run(0.5f);
            Vector2 before = rig.Shopkeeper.Position;

            rig.Shopkeeper.Tick(5f);

            Assert.AreEqual(0.36f, rig.Shopkeeper.Position.X - before.X, 0.001f);
        }

        [Test]
        public void Tick_AwayFromAWall_IsAtFullSpeedAtOnce()
        {
            ShopMapSource room = ControlRig.WideRoom();
            room.CounterSpot = new Vector2(0.4f, 15f);
            var rig = new ControlRig(room);
            rig.Steer(new Vector2(-1f, 1f), 1f);
            rig.Run(0.5f);
            Assert.AreEqual(0.3f, rig.Shopkeeper.Position.X, 0.001f);
            Assert.AreEqual(315f, rig.Shopkeeper.FacingDegrees, 0.01f);

            rig.Steer(new Vector2(0f, 1f), 1f);
            rig.Shopkeeper.Tick(Frame);

            Assert.Greater(rig.RunFrameAndMeasure(), 3.5f);
        }

        // AC-2

        [Test]
        public void Tick_SteerBackwards_TurnsAroundInAQuarterOfASecond()
        {
            var rig = new ControlRig();
            rig.Steer(-Vector2.UnitY, 1f);
            int frames = 0;
            while (rig.Shopkeeper.FacingDegrees != 180f && frames < 100)
            {
                rig.Shopkeeper.Tick(Frame);
                frames++;
            }

            Assert.AreEqual(0.25f, frames * Frame, 0.04f);
        }

        [Test]
        public void Tick_AcrossZeroDegrees_TurnsTheShortWay()
        {
            var rig = new ControlRig();
            rig.Shopkeeper.PlaceAt(rig.Shopkeeper.Position, 350f);
            rig.Steer(new Vector2(1f, 1f), 1f);

            rig.Shopkeeper.Tick(Frame);
            Assert.AreEqual(14f, rig.Shopkeeper.FacingDegrees, 0.01f);

            rig.Shopkeeper.PlaceAt(rig.Shopkeeper.Position, 10f);
            rig.Steer(new Vector2(-1f, 1f), 1f);
            rig.Shopkeeper.Tick(Frame);
            Assert.AreEqual(346f, rig.Shopkeeper.FacingDegrees, 0.01f);
        }

        [Test]
        public void Tick_AlmostStanding_DoesNotTurn()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 0.105f); // 0.045 m/s

            rig.Run(1f);

            Assert.IsTrue(rig.Shopkeeper.IsMoving);
            Assert.AreEqual(0f, rig.Shopkeeper.FacingDegrees);

            rig.Steer(Vector2.UnitX, 0.12f); // 0.18 m/s
            rig.Run(0.5f);
            Assert.AreEqual(90f, rig.Shopkeeper.FacingDegrees, 0.01f);
        }

        // AC-3

        [TestCase(0.3f, 14)]
        [TestCase(1f, 17)]
        public void Tick_FiveSeconds_MakesTheStepsOfTheGdd(float tilt, int steps)
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, tilt);
            for (int i = 0; i < 150; i++)
            {
                // Around in a circle, so no wall is reached.
                rig.Stick.Direction = new Vector2(MathF.Cos(i * 0.1f), MathF.Sin(i * 0.1f));
                rig.Shopkeeper.Tick(Frame);
            }

            Assert.AreEqual(steps, rig.Footsteps, 1);
            Assert.AreEqual((int)rig.Shopkeeper.StepPhase, rig.Footsteps);
        }

        [Test]
        public void Tick_NewWalk_StartsTheStepsAgain()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 1f);
            rig.Run(0.5f);
            rig.Release();
            rig.Run(0.2f);
            Assert.Greater(rig.Shopkeeper.StepPhase, 1f);
            int footsteps = rig.Footsteps;

            rig.Steer(Vector2.UnitX, 1f);
            rig.Shopkeeper.Tick(Frame);

            Assert.AreEqual(3.4f * Frame, rig.Shopkeeper.StepPhase, 0.001f);
            Assert.AreEqual(footsteps, rig.Footsteps);
        }

        // AC-4

        [Test]
        public void Tick_WhileDecorating_StandsStillAtOnceAndStopsOnce()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 1f);
            rig.Run(0.5f);
            Vector2 before = rig.Shopkeeper.Position;
            int footsteps = rig.Footsteps;

            rig.Decor.Enter();
            rig.Run(1f);

            Assert.AreEqual(before, rig.Shopkeeper.Position);
            Assert.AreEqual(1, rig.Stops);
            Assert.IsFalse(rig.WasMovingInStopped);
            Assert.IsFalse(rig.Shopkeeper.IsMoving);
            Assert.AreEqual(0f, rig.Shopkeeper.SpeedFactor);
            Assert.AreEqual(footsteps, rig.Footsteps);

            // Only half the way to top speed: nothing of the old speed is left.
            rig.Decor.Exit();
            Assert.AreEqual(1.5f, rig.RunFrameAndMeasure(), 0.01f);
        }

        [Test]
        public void Tick_DecoratingWhileStanding_RaisesNothing()
        {
            var rig = new ControlRig();
            rig.Decor.Enter();
            rig.Run(0.2f);

            Assert.AreEqual(0, rig.Stops);
        }

        [Test]
        public void Tick_FingerUp_StopsOnceWhileStillSliding()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 1f);
            rig.Run(0.5f);
            rig.Release();

            Assert.Greater(rig.RunFrameAndMeasure(), 1f);
            Assert.IsFalse(rig.Shopkeeper.IsMoving);
            rig.Run(0.5f);

            Assert.AreEqual(1, rig.Stops);
        }

        [Test]
        public void Halt_WhileWalking_LeavesNoSlide()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 1f);
            rig.Run(0.5f);
            rig.Release();
            rig.Shopkeeper.Halt();
            Vector2 place = rig.Shopkeeper.Position;

            rig.Run(0.2f);

            Assert.AreEqual(place, rig.Shopkeeper.Position);
            Assert.AreEqual(1, rig.Stops);
        }

        [Test]
        public void Tick_BeforePlaceAt_DoesNothing()
        {
            var rig = new ControlRig(isPlaced: false);
            rig.Steer(Vector2.UnitX, 1f);

            rig.Run(0.5f);

            Assert.AreEqual(Vector2.Zero, rig.Shopkeeper.Position);
            Assert.IsFalse(rig.Shopkeeper.IsMoving);
        }

        [Test]
        public void PlaceAt_WhileWalking_StandsThereWithoutAnEvent()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 1f);
            rig.Run(0.5f);
            Vector2 place = rig.Layout.CellCenter(new Cell(5, 5));

            rig.Release();
            rig.Shopkeeper.PlaceAt(place, -90f);
            rig.Shopkeeper.Tick(Frame);

            Assert.AreEqual(place, rig.Shopkeeper.Position);
            Assert.AreEqual(270f, rig.Shopkeeper.FacingDegrees);
            Assert.AreEqual(0f, rig.Shopkeeper.StepPhase);
            Assert.AreEqual(0, rig.Stops);
            Assert.IsEmpty(rig.Log.Errors);
        }

        [Test]
        public void PlaceAt_NotOnAnAisleCell_TakesTheNearestOneAndLogsIt()
        {
            var rig = new ControlRig(MapSamples.Tier1());
            Vector2 floor = rig.Layout.CellCenter(new Cell(6, 1));

            rig.Shopkeeper.PlaceAt(rig.Layout.CellCenter(new Cell(0, 0)), 0f);
            Assert.AreEqual(1, rig.Log.Errors.Count);
            Assert.AreEqual(rig.Layout.CellCenter(new Cell(1, 0)), rig.Shopkeeper.Position);

            rig.Shopkeeper.PlaceAt(floor, 0f);
            Assert.AreEqual(2, rig.Log.Errors.Count);
            Assert.AreEqual(rig.Layout.CellCenter(new Cell(5, 1)), rig.Shopkeeper.Position);
        }

        [Test]
        public void PlaceAt_CounterOfTier1_KeepsThePlace()
        {
            var rig = new ControlRig(MapSamples.Tier1());

            rig.Shopkeeper.Tick(Frame);

            Assert.AreEqual(new Vector2(-1.2f, -2.6f), rig.Shopkeeper.Position);
            Assert.AreEqual(67.5f, rig.Shopkeeper.FacingDegrees);
            Assert.IsEmpty(rig.Log.Errors);
            Assert.IsEmpty(rig.Log.Warnings);
        }

        [Test]
        public void Tick_Walking_AllocatesNothing()
        {
            var rig = new ControlRig();
            rig.Steer(Vector2.UnitX, 1f);
            rig.Shopkeeper.Tick(Frame);

            Assert.That(
                () =>
                {
                    for (int i = 0; i < 100; i++) rig.Shopkeeper.Tick(Frame);
                },
                Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void DecorSession_EnterAndExitTwice_RaisesEachOnceAfterTheChange()
        {
            var session = new DecorSession();
            var events = new List<string>();
            session.Entered += () => events.Add("in " + session.IsActive);
            session.Exited += () => events.Add("out " + session.IsActive);

            session.Exit();
            session.Enter();
            session.Enter();
            session.Exit();
            session.Exit();

            CollectionAssert.AreEqual(new[] { "in True", "out False" }, events);
        }
    }
}
