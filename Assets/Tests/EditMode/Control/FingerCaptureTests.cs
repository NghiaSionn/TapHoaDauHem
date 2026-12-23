using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;

namespace TapHoa.Tests.EditMode.Control
{
    /// <summary>AC-2 of shopkeeper-control story 004: one finger at a time.</summary>
    public class FingerCaptureTests
    {
        private static readonly Vector2 Start = new Vector2(400f, 300f);
        private static readonly Vector2 Other = new Vector2(900f, 200f);

        private FingerCapture _finger;

        [SetUp]
        public void SetUp()
        {
            _finger = new FingerCapture();
            Assert.IsTrue(_finger.TryPress(1, Start));
        }

        [Test]
        public void Press_FirstFinger_IsHeldWhereItCameDown()
        {
            Assert.IsTrue(_finger.IsHeld);
            Assert.AreEqual(Start, _finger.PressPosition);
            Assert.AreEqual(Start, _finger.Position);
            Assert.AreEqual(1, _finger.PressCount);
            Assert.AreEqual(0, _finger.ReleaseCount);
        }

        [Test]
        public void SecondFinger_PressMoveRelease_ChangesNothing()
        {
            Assert.IsFalse(_finger.TryPress(2, Other));
            Assert.IsFalse(_finger.Move(2, Other));
            _finger.Release(2, Other);

            Assert.IsTrue(_finger.IsHeld);
            Assert.AreEqual(Start, _finger.Position);
            Assert.AreEqual(1, _finger.PressCount);
            Assert.AreEqual(0, _finger.ReleaseCount);
        }

        [Test]
        public void Release_FirstFinger_DoesNotHandOverToTheSecond()
        {
            _finger.TryPress(2, Other);
            _finger.Release(1, Start);
            _finger.Move(2, Other);

            Assert.IsFalse(_finger.IsHeld);
            Assert.AreEqual(Start, _finger.Position);

            // A third one works at once, although the second is still down.
            Assert.IsTrue(_finger.TryPress(3, Other));
            Assert.AreEqual(2, _finger.PressCount);
        }

        [Test]
        public void Release_AfterAMove_RemembersWhereAndThatThePlayerDidIt()
        {
            _finger.Move(1, Other);
            var end = new Vector2(901f, 201f);
            _finger.Release(1, end);

            Assert.AreEqual(1, _finger.ReleaseCount);
            Assert.AreEqual(end, _finger.LastReleasePosition);
            Assert.IsFalse(_finger.LastReleaseCancelled);
            Assert.AreEqual(Start, _finger.PressPosition);
        }

        [Test]
        public void Release_Cancelled_AllowsTheNumberAgainAtOnce()
        {
            _finger.Release(1, Other, true);

            Assert.IsTrue(_finger.LastReleaseCancelled);
            Assert.IsTrue(_finger.TryPress(1, Start));
        }

        [Test]
        public void Forget_HeldFinger_IsRefusedUntilItGoesUp()
        {
            _finger.Move(1, Other);
            _finger.Forget();

            Assert.IsFalse(_finger.IsHeld);
            Assert.IsTrue(_finger.LastReleaseCancelled);
            Assert.AreEqual(Other, _finger.LastReleasePosition);
            Assert.AreEqual(1, _finger.ReleaseCount);
            Assert.IsFalse(_finger.TryPress(1, Start));

            // Going up now is not a second end.
            _finger.Release(1, Start);
            Assert.AreEqual(1, _finger.ReleaseCount);
            Assert.IsTrue(_finger.TryPress(1, Start));
        }

        // The system may take away a touch after a loss of focus and then report the same finger once more.
        [Test]
        public void Forget_ThenCancelledBySystem_IsStillRefused()
        {
            _finger.Forget();
            _finger.Release(1, Start, true);
            Assert.IsFalse(_finger.TryPress(1, Start));

            _finger.Release(1, Start);
            Assert.IsTrue(_finger.TryPress(1, Start));
        }

        [Test]
        public void Forget_TwoFingersInARow_RefusesBoth()
        {
            _finger.Forget();
            Assert.IsTrue(_finger.TryPress(2, Other));
            _finger.Forget();

            Assert.IsFalse(_finger.TryPress(1, Start));
            Assert.IsFalse(_finger.TryPress(2, Start));
            Assert.IsTrue(_finger.TryPress(3, Start));
        }

        [Test]
        public void Forget_NoFinger_ChangesNothing()
        {
            _finger.Release(1, Start);
            _finger.Forget();

            Assert.AreEqual(1, _finger.ReleaseCount);
            Assert.IsFalse(_finger.LastReleaseCancelled);
            Assert.IsTrue(_finger.TryPress(1, Start));
        }
    }
}
