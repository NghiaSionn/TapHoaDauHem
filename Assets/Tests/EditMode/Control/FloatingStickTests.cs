using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Control
{
    /// <summary>AC-1, AC-3 and AC-4 of shopkeeper-control story 004: the joystick and the size of a dp.</summary>
    public class FloatingStickTests
    {
        // A phone with 440 dpi: the radius of 56 dp is 154 pixels.
        private const float PixelsPerDp = 2.75f;
        private const float RadiusPixels = 154f;

        private static readonly Vector2 Start = new Vector2(400f, 300f);

        private FingerCapture _finger;
        private FakeScreen _screen;
        private FakeTuned<ShopkeeperTuning> _tuning;
        private FloatingStick _stick;

        [SetUp]
        public void SetUp()
        {
            _finger = new FingerCapture();
            _screen = new FakeScreen { PixelsPerDp = PixelsPerDp };
            _tuning = new FakeTuned<ShopkeeperTuning>(ControlRig.Numbers());
            _stick = new FloatingStick(_finger, _screen, _tuning) { IsEnabled = true };
            _finger.TryPress(1, Start);
        }

        [Test]
        public void Drag_TwiceTheRadius_KeepsTheKnobOnTheEdgeAndTheMiddleInPlace()
        {
            _finger.Move(1, Start + new Vector2(0f, 2f * RadiusPixels));

            Assert.IsTrue(_stick.IsHeld);
            Assert.AreEqual(1f, _stick.Tilt);
            Assert.AreEqual(Vector2.UnitY, _stick.Direction);
            Assert.AreEqual(Start, _stick.Origin);
            Assert.AreEqual(Start.Y + RadiusPixels, _stick.Knob.Y, 0.01f);
            Assert.AreEqual(Start.X, _stick.Knob.X, 0.01f);
        }

        [Test]
        public void Drag_InsideTheRadius_PutsTheKnobUnderTheFinger()
        {
            var finger = new Vector2(430f, 260f);
            _finger.Move(1, finger);

            Assert.AreEqual(50f / RadiusPixels, _stick.Tilt, 0.001f);
            Assert.AreEqual(0f, Vector2.Distance(finger, _stick.Knob), 0.01f);
            Assert.AreEqual(1f, _stick.Direction.Length(), 0.0001f);
        }

        [Test]
        public void Press_WithoutDrag_HasNoDirection()
        {
            Assert.IsTrue(_stick.IsHeld);
            Assert.AreEqual(0f, _stick.Tilt);
            Assert.AreEqual(Vector2.Zero, _stick.Direction);
            Assert.AreEqual(Start, _stick.Knob);
        }

        [Test]
        public void Release_AfterADrag_GivesZeros()
        {
            _finger.Move(1, Start + Vector2.UnitX * 100f);
            _finger.Release(1, Start + Vector2.UnitX * 100f);

            AssertOff();
        }

        [Test]
        public void Disabled_WithAFinger_GivesZeros()
        {
            _finger.Move(1, Start + Vector2.UnitX * 100f);
            _stick.IsEnabled = false;

            AssertOff();
        }

        // AC-3

        [Test]
        public void Tilt_SeventySevenPixelsAt440Dpi_IsHalf()
        {
            _screen.PixelsPerDp = ScreenScale.PixelsPerDp(440f, 990f);
            _finger.Move(1, Start + new Vector2(77f, 0f));

            Assert.AreEqual(0.5f, _stick.Tilt, 0.01f);
        }

        [Test]
        public void Tilt_ScreenAndNumbersChangeDuringADrag_UsesTheNewOnes()
        {
            _finger.Move(1, Start + new Vector2(77f, 0f));
            _screen.PixelsPerDp = PixelsPerDp / 2f;
            Assert.AreEqual(1f, _stick.Tilt, 0.01f);

            _tuning.Value = ControlRig.Numbers(stickRadius: 80f);
            Assert.AreEqual(77f / 110f, _stick.Tilt, 0.01f);
        }

        [Test]
        public void Tilt_ScreenWithoutASize_IsZero()
        {
            _finger.Move(1, Start + new Vector2(77f, 0f));
            _screen.PixelsPerDp = 0f;

            Assert.AreEqual(0f, _stick.Tilt);
            Assert.AreEqual(Start, _stick.Knob);
        }

        [Test]
        public void Read_WhileDragging_AllocatesNothing()
        {
            float sum = 0f;
            Assert.That(
                () =>
                {
                    _finger.Move(1, Start + Vector2.One);
                    sum += _stick.Tilt + _stick.Direction.X + _stick.Knob.X;
                },
                Is.Not.AllocatingGCMemory());
        }

        // AC-4: the table in ADR-0006, section 6.

        [TestCase(420f, 1080f, 2.625f)]
        [TestCase(320f, 720f, 2f)]
        [TestCase(540f, 1080f, 3f)]
        [TestCase(240f, 1200f, 1.5f)]
        [TestCase(0f, 1080f, 3f)]
        public void PixelsPerDp_PhonesOfTheAdr_GiveTheirNumbers(float dpi, float safeHeight, float expected) =>
            Assert.AreEqual(expected, ScreenScale.PixelsPerDp(dpi, safeHeight), 0.0001f);

        private void AssertOff()
        {
            Assert.IsFalse(_stick.IsHeld);
            Assert.AreEqual(0f, _stick.Tilt);
            Assert.AreEqual(Vector2.Zero, _stick.Direction);
        }
    }
}
