using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Cameras
{
    /// <summary>Camera story 002: the camera follows, and goes to the decorate view and back.</summary>
    public class CameraRigTests
    {
        private const float Frame = 1f / 60f;

        private readonly FakeShopkeeper _shopkeeper = new FakeShopkeeper();
        private readonly FakeTime _time = new FakeTime();
        private readonly FakeComfort _comfort = new FakeComfort();
        private FakeScreen _screen;
        private DecorSession _decor;
        private FakeTuned<CameraTuning> _tuning;
        private FakeTuned<SharedTuning> _shared;
        private CameraRig _rig;

        [SetUp]
        public void SetUp()
        {
            _shopkeeper.Position = Vector2.Zero;
            _time.RealTime = 0;
            _comfort.IsCalm = false;
            _screen = new FakeScreen { SizePixels = new Vector2(1920f, 1080f), PixelsPerDp = 3f };
            _decor = new DecorSession();
            _tuning = new FakeTuned<CameraTuning>(CameraSamples.Numbers());
            _shared = new FakeTuned<SharedTuning>(LayoutRig.Numbers());
            _rig = new CameraRig(
                _shopkeeper, new LayoutRig().Layout, _decor, _screen, _time, _tuning, _shared, _comfort);
        }

        // AC-1

        [Test]
        public void LateTick_First_IsAtItsPlaceAtOnce()
        {
            _shopkeeper.Position = new Vector2(-1.2f, -2.6f);
            _rig.LateTick(0.02f);

            AssertPose(-1.2f, 6.6f, -8f, 50f);
            Assert.AreEqual(60f, _rig.Pose.VerticalFov);
            Assert.IsTrue(_rig.IsSettled);
        }

        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        public void Follow_OneMetreAwayFor600Milliseconds_LeavesFiveCentimetres(float frame)
        {
            _rig.LateTick(frame);
            _shopkeeper.Position = Vector2.UnitX;

            Run(0.6f, frame);

            Assert.AreEqual(0.0498f, 1f - _rig.Pose.Floor.X, 0.001f);
        }

        [Test]
        public void Follow_LongFrame_CountsAsATenthOfASecond()
        {
            _rig.LateTick(0f);
            _shopkeeper.Position = Vector2.UnitX;

            _rig.LateTick(2f);

            Assert.AreEqual(1f - MathF.Exp(-0.5f), _rig.Pose.Floor.X, 0.0001f);
        }

        [Test]
        public void Follow_BeyondTheFrame_StopsAtItsEdge()
        {
            _rig.LateTick(Frame);
            _shopkeeper.Position = new Vector2(7.9f, 3f);

            Run(5f);

            AssertPose(5f, 6.6f, 1.8f - 5.4f, 50f);
        }

        // AC-2

        // AC-SET-05
        [Test]
        public void Decor_WhileCalm_IsThereAtOnceAndBackAtOnce()
        {
            _comfort.IsCalm = true;
            _rig.LateTick(Frame);
            CameraPose play = _rig.Pose;

            _decor.Enter();
            _rig.LateTick(Frame);
            Assert.IsTrue(_rig.IsSettled);
            Assert.Greater(_rig.Pose.PitchDegrees, play.PitchDegrees + 5f);

            _decor.Exit();
            _rig.LateTick(Frame);
            Assert.IsTrue(_rig.IsSettled);
            Assert.AreEqual(play.Height, _rig.Pose.Height, 0.0001f);
        }

        [Test]
        public void Decor_Entered_ArrivesAfterHalfASecondOnASmoothWay()
        {
            _rig.LateTick(Frame);
            CameraPose start = _rig.Pose;
            _decor.Enter();
            Assert.IsFalse(_rig.IsSettled, "Before the first LateTick");
            _rig.LateTick(Frame);
            Assert.AreEqual(start.Height, _rig.Pose.Height, 0.0001f);

            Run(0.125f, 0.125f);
            float quarter = _rig.Pose.PitchDegrees;
            Run(0.125f, 0.125f);
            float half = _rig.Pose.PitchDegrees;
            Run(0.2f, 0.1f);
            Assert.IsFalse(_rig.IsSettled);
            Run(0.05f, 0.05f);

            Assert.AreEqual(50f + 14f * 0.15625f, quarter, 0.001f);
            Assert.AreEqual(57f, half, 0.001f);
            Assert.IsTrue(_rig.IsSettled);
            AssertPose(2f, 6.2f, -5.3f, 64f, 0.1f);
        }

        [Test]
        public void Decor_ScreenWithABottomStrip_IsHigher()
        {
            _decor.Enter();
            Arrive();
            float height = _rig.Pose.Height;

            _screen.SafeBottomPixels = 72f; // 24 dp
            _rig.LateTick(Frame);

            Assert.AreEqual(6.75f, _rig.Pose.Height, 0.1f);
            Assert.Greater(_rig.Pose.Height, height);
        }

        [Test]
        public void Decor_AlreadyOnInTheFirstFrame_StartsThere()
        {
            _decor.Enter();
            _rig.LateTick(Frame);

            Assert.IsTrue(_rig.IsSettled);
            AssertPose(2f, 6.2f, -5.3f, 64f, 0.1f);

            _decor.Exit();
            _rig.LateTick(0f);
            Assert.IsFalse(_rig.IsSettled);
            Arrive();
            Assert.AreEqual(50f, _rig.Pose.PitchDegrees);
        }

        [Test]
        public void Decor_TimeAndTrayOfTheTuning_AreUsed()
        {
            _shared.Value = LayoutRig.Numbers(decorTransitionTime: 0.8f, trayHeight: 150f);
            _rig.LateTick(Frame);
            _decor.Enter();
            _rig.LateTick(Frame);

            Run(0.75f, 0.05f);
            Assert.IsFalse(_rig.IsSettled);
            Run(0.1f, 0.05f);

            Assert.IsTrue(_rig.IsSettled);
            Assert.Greater(_rig.Pose.Height, 6.5f);
        }

        // AC-3

        [Test]
        public void Decor_LeftAfter200Milliseconds_IsBackIn200Milliseconds()
        {
            _rig.LateTick(Frame);
            CameraPose start = _rig.Pose;
            _decor.Enter();
            _rig.LateTick(Frame);
            Run(0.2f, 0.05f);
            CameraPose top = _rig.Pose;
            Assert.Greater(top.PitchDegrees, 54f);

            _decor.Exit();
            Assert.IsFalse(_rig.IsSettled);
            _rig.LateTick(0f);
            AssertPose(top.Floor.X, top.Height, top.Floor.Y, top.PitchDegrees);
            Run(0.1f, 0.05f);
            Assert.AreEqual((top.PitchDegrees + 50f) / 2f, _rig.Pose.PitchDegrees, 0.001f);
            Run(0.09f, 0.03f);
            Assert.IsFalse(_rig.IsSettled);
            Run(0.02f, 0.02f);

            Assert.IsTrue(_rig.IsSettled);
            Assert.AreEqual(start.Height, _rig.Pose.Height, 0.0001f);
            Assert.AreEqual(50f, _rig.Pose.PitchDegrees);
        }

        [Test]
        public void Decor_LeftAndEnteredAgain_TakesTheTimeOfTheWayThatIsLeft()
        {
            _rig.LateTick(Frame);
            _decor.Enter();
            _rig.LateTick(0f);
            Run(0.4f, 0.1f);
            _decor.Exit();
            _rig.LateTick(0f);
            Run(0.1f, 0.05f);
            _decor.Enter(); // 0.3 of the 0.5 seconds are done
            _rig.LateTick(0f);

            Run(0.15f, 0.05f);
            Assert.IsFalse(_rig.IsSettled);
            Run(0.06f, 0.03f);

            Assert.IsTrue(_rig.IsSettled);
            Assert.AreEqual(64f, _rig.Pose.PitchDegrees);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(5)]
        [TestCase(13)]
        public void Decor_SwitchedOverAndOver_NeverMovesFasterThanTwoOrdinaryChanges(int framesEach)
        {
            _rig.LateTick(Frame);
            var pitches = new List<float>();
            Vector2 last = _rig.Pose.Floor;
            float farthest = 0f;
            for (int i = 0; i < 300; i++)
            {
                if (i % framesEach == 0)
                {
                    if (_decor.IsActive) _decor.Exit();
                    else _decor.Enter();
                }

                Run(Frame);
                pitches.Add(_rig.Pose.PitchDegrees);
                farthest = MathF.Max(farthest, Vector2.Distance(last, _rig.Pose.Floor));
                last = _rig.Pose.Floor;
            }

            // Smoothstep is at most 1.5 times as fast as its average, over 14 degrees in half a second.
            float fastest = 2f * 1.5f / 0.5f * Frame;
            Assert.Less(Steps(pitches).Max(), 14f * fastest);
            Assert.Less(farthest, 2.1f * fastest); // the two views are 2 m apart
        }

        // AC-4

        [Test]
        public void Decor_LeftWhileWalking_EndsWithoutAJolt()
        {
            _rig.LateTick(Frame);
            _decor.Enter();
            Arrive();
            _decor.Exit();
            var places = new List<float>();
            for (int i = 0; i < 60; i++)
            {
                _shopkeeper.Position += new Vector2(3.6f * Frame, 0f);
                Run(Frame);
                places.Add(_rig.Pose.Floor.X);
            }

            // The change of speed between two frames, in metres per second. A camera that aimed at the shopkeeper
            // himself would have to stop for the 0.7 m it runs behind.
            float[] speeds = places.Skip(1).Zip(places, (next, now) => (next - now) / Frame).ToArray();
            float[] jolts = Steps(speeds.Skip(20)).ToArray(); // the last 0.15 seconds and what comes after
            Assert.Less(jolts.Max(), 0.6f);
        }

        [Test]
        public void Screen_FoldedOnTheWay_ArrivesAtTheNewPlace()
        {
            _rig.LateTick(Frame);
            _decor.Enter();
            _rig.LateTick(Frame);
            Run(0.25f, 0.05f);

            _screen.SizePixels = new Vector2(3072f, 2304f); // 1024 x 768 dp
            Arrive();

            AssertPose(2f, 7.1f, -3.5f, 64f, 0.1f);
            Assert.AreEqual(75.2f, _rig.Pose.VerticalFov, 0.2f);
        }

        [Test]
        public void Screen_WithoutASize_KeepsThePose(
            [Values(0, 1, 2)] int missing)
        {
            _rig.LateTick(Frame);
            CameraPose before = _rig.Pose;
            _screen.SizePixels = new Vector2(missing == 0 ? 0f : 1920f, missing == 1 ? 0f : 1080f);
            if (missing == 2) _screen.PixelsPerDp = 0f;
            _shopkeeper.Position = Vector2.UnitX;
            _decor.Enter();

            Run(1f);

            Assert.AreEqual(before, _rig.Pose);
            Assert.IsFalse(_rig.IsSettled);
        }

        [Test]
        public void Screen_WithoutASizeAtTheStart_HasNoPoseYet()
        {
            _screen.SizePixels = Vector2.Zero;
            _rig.LateTick(Frame);
            Assert.AreEqual(0f, _rig.Pose.VerticalFov);

            _shopkeeper.Position = Vector2.One;
            _screen.SizePixels = new Vector2(1920f, 1080f);
            _rig.LateTick(Frame);

            AssertPose(1f, 6.6f, -4.4f, 50f);
        }

        private void Arrive()
        {
            _rig.LateTick(0f);
            Run(0.6f);
        }

        private void Run(float seconds, float frame = Frame)
        {
            int frames = (int)MathF.Round(seconds / frame);
            for (int i = 0; i < frames; i++)
            {
                _time.RealTime += frame;
                _rig.LateTick(frame);
            }
        }

        private static IEnumerable<float> Steps(IEnumerable<float> values)
        {
            float[] all = values.ToArray();
            return all.Skip(1).Zip(all, (next, now) => MathF.Abs(next - now));
        }

        private void AssertPose(float x, float height, float z, float pitch, float tolerance = 0.0001f)
        {
            Assert.AreEqual(x, _rig.Pose.Floor.X, tolerance);
            Assert.AreEqual(height, _rig.Pose.Height, tolerance);
            Assert.AreEqual(z, _rig.Pose.Floor.Y, tolerance);
            Assert.AreEqual(pitch, _rig.Pose.PitchDegrees);
        }

        private sealed class FakeTime : IRealTime
        {
            public float RealDelta => Frame;

            public double RealTime { get; set; }
        }
    }
}
