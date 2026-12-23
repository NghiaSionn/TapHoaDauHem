using System.Collections;
using NUnit.Framework;
using TapHoa.Game.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace TapHoa.Tests.PlayMode.Control
{
    /// <summary>
    /// Shopkeeper-control story 005: real touches on the way through the Input System and uGUI to the joystick.
    /// </summary>
    public class TouchTests
    {
        private const float OnePixel = 1f;

        private FakeInput _input;
        private TouchRig _rig;

        [SetUp]
        public void SetUp()
        {
            _input = new FakeInput();
            _rig = new TouchRig();
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
            _input.Dispose();
        }

        // AC-1

        [UnityTest]
        public IEnumerator Press_FreePlace_ShowsTheJoystickUnderTheFinger()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);

            Assert.IsTrue(_rig.Stick.IsHeld);
            Assert.IsTrue(_rig.Base.enabled && _rig.Knob.enabled);
            AssertNear(_rig.Free, _rig.Base.transform.position);
            AssertNear(_rig.Free, _rig.Knob.transform.position);
            Assert.AreEqual(112f, _rig.Base.rectTransform.sizeDelta.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator Drag_OnePixel_MovesTheKnobAtOnce()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            yield return Touch(1, TouchPhase.Moved, _rig.Free + Vector2.right * 2f);

            Assert.Greater(_rig.Stick.Tilt, 0f);
            AssertNear(_rig.Free + Vector2.right * 2f, _rig.Knob.transform.position);
            AssertNear(_rig.Free, _rig.Base.transform.position);
        }

        [UnityTest]
        public IEnumerator Drag_FarAway_StopsTheKnobAtTheEdge()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            yield return Touch(1, TouchPhase.Moved, _rig.Free + Vector2.up * (Screen.height * 0.45f));

            float radius = 56f * _rig.Metrics.PixelsPerDp;
            Assert.AreEqual(1f, _rig.Stick.Tilt);
            AssertNear(_rig.Free + Vector2.up * radius, _rig.Knob.transform.position);
        }

        [UnityTest]
        public IEnumerator Tap_Button_ClicksWithoutAJoystick()
        {
            yield return Touch(1, TouchPhase.Began, _rig.OnButton);
            Assert.IsFalse(_rig.Finger.IsHeld);
            yield return Touch(1, TouchPhase.Ended, _rig.OnButton);

            Assert.AreEqual(1, _rig.Clicks);
            Assert.AreEqual(0, _rig.Finger.PressCount);
        }

        [UnityTest]
        public IEnumerator Press_ButtonOnADisabledCanvas_GoesToTheJoystick()
        {
            _rig.ButtonCanvas.enabled = false;
            yield return Touch(1, TouchPhase.Began, _rig.OnButton);
            yield return Touch(1, TouchPhase.Moved, _rig.OnButton + Vector2.up * 5f);

            Assert.IsTrue(_rig.Stick.IsHeld);
            Assert.Greater(_rig.Stick.Tilt, 0f);
            yield return Touch(1, TouchPhase.Ended, _rig.OnButton);
            Assert.AreEqual(0, _rig.Clicks);
        }

        // AC-2

        [UnityTest]
        public IEnumerator SecondFinger_OnAButton_ClicksWhileTheFirstSteers()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            yield return Touch(1, TouchPhase.Moved, _rig.Free + Vector2.up * 20f);
            yield return Touch(2, TouchPhase.Began, _rig.OnButton);
            yield return Touch(2, TouchPhase.Ended, _rig.OnButton);

            Assert.AreEqual(1, _rig.Clicks);
            Assert.IsTrue(_rig.Stick.IsHeld);
            AssertNear(_rig.Free + Vector2.up * 20f, _rig.Knob.transform.position);
        }

        [UnityTest]
        public IEnumerator SecondFinger_OnAFreePlace_ChangesNothing()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            Vector2 other = _rig.Free + new Vector2(80f, 40f);
            yield return Touch(2, TouchPhase.Began, other);
            yield return Touch(2, TouchPhase.Moved, other + Vector2.up * 30f);

            Assert.AreEqual(0f, _rig.Stick.Tilt);
            AssertNear(_rig.Free, _rig.Base.transform.position);

            yield return Touch(1, TouchPhase.Ended, _rig.Free);
            Assert.IsFalse(_rig.Stick.IsHeld);
        }

        [UnityTest]
        public IEnumerator Drag_FromAButtonToAFreePlace_DoesNothing()
        {
            yield return Touch(1, TouchPhase.Began, _rig.OnButton);
            yield return Touch(1, TouchPhase.Moved, _rig.Free);
            Assert.IsFalse(_rig.Stick.IsHeld);
            yield return Touch(1, TouchPhase.Ended, _rig.Free);

            Assert.AreEqual(0, _rig.Clicks);
            Assert.AreEqual(0, _rig.Finger.PressCount);
        }

        [UnityTest]
        public IEnumerator Drag_FromAFreePlaceToAButton_OnlySteers()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            yield return Touch(1, TouchPhase.Moved, _rig.OnButton);
            Assert.AreEqual(1f, _rig.Stick.Tilt);
            yield return Touch(1, TouchPhase.Ended, _rig.OnButton);

            Assert.AreEqual(0, _rig.Clicks);
            Assert.AreEqual(1, _rig.Finger.ReleaseCount);
            Assert.IsFalse(_rig.Finger.LastReleaseCancelled);
        }

        // AC-3

        [UnityTest]
        public IEnumerator Press_InTheStripAtTheLowerEdge_IsIgnored()
        {
            float bottom = _rig.Metrics.SafeBottomPixels;
            float scale = _rig.Metrics.PixelsPerDp;
            yield return Touch(1, TouchPhase.Began, new Vector2(_rig.Free.x, bottom + 15f * scale));
            Assert.IsFalse(_rig.Finger.IsHeld);
            yield return Touch(1, TouchPhase.Ended, new Vector2(_rig.Free.x, bottom + 15f * scale));

            yield return Touch(2, TouchPhase.Began, new Vector2(_rig.Free.x, bottom + 17f * scale));
            Assert.IsTrue(_rig.Finger.IsHeld);
        }

        [UnityTest]
        public IEnumerator Drag_OffTheScreen_LetsGo([Values(0, 1, 2, 3)] int side)
        {
            Vector2 outside = _rig.Free;
            if (side < 2) outside.x = side == 0 ? -5f : Screen.width + 5f;
            else outside.y = side == 2 ? -5f : Screen.height + 5f;
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            yield return Touch(1, TouchPhase.Moved, outside);
            Assert.IsFalse(_rig.Finger.IsHeld);
            Assert.IsTrue(_rig.Finger.LastReleaseCancelled);

            yield return Touch(1, TouchPhase.Moved, _rig.Free);
            Assert.IsFalse(_rig.Finger.IsHeld);
        }

        [UnityTest]
        public IEnumerator Drag_OffTheScreenWithAnotherPointer_KeepsTheFinger()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            yield return Touch(2, TouchPhase.Began, _rig.Free + Vector2.up * 60f);
            yield return Touch(2, TouchPhase.Moved, new Vector2(-5f, _rig.Free.y));

            Assert.IsTrue(_rig.Finger.IsHeld);
        }

        [UnityTest]
        public IEnumerator Press_WithInsets_WorksOnlyInTheSafeArea()
        {
            _rig.Dispose();
            _rig = new TouchRig(hasInsets: true);
            float left = Screen.width * 0.1f;
            float bottom = Screen.height * 0.1f;
            float guard = 16f * _rig.Metrics.PixelsPerDp;
            Assert.AreEqual(Screen.height * 0.9f / 360f, _rig.Metrics.PixelsPerDp, 0.001f);

            yield return AssertTap(1, new Vector2(left - 3f, _rig.Free.y), false);
            yield return AssertTap(2, new Vector2(left + 3f, _rig.Free.y), true);
            yield return AssertTap(3, new Vector2(_rig.Free.x, bottom + guard - 3f), false);
            yield return AssertTap(4, new Vector2(_rig.Free.x, bottom + guard + 3f), true);
        }

        [UnityTest]
        public IEnumerator Press_AtTheEdgeOfTheScreen_KeepsTheMiddleUnderTheFinger()
        {
            var edge = new Vector2(5f, _rig.Free.y);
            yield return Touch(1, TouchPhase.Began, edge);

            AssertNear(edge, _rig.Base.transform.position);
        }

        // The system takes the touch away after a loss of focus, then reports the same finger again.
        [UnityTest]
        public IEnumerator SameFinger_AfterFocusLossAndCancel_IsIgnoredUntilItGoesUp()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            _rig.Surface.SendMessage("OnApplicationFocus", false);
            yield return Touch(1, TouchPhase.Canceled, _rig.Free);
            yield return Touch(1, TouchPhase.Moved, _rig.Free + Vector2.up * 20f);

            Assert.IsFalse(_rig.Finger.IsHeld);
        }

        [UnityTest]
        public IEnumerator SwitchOff_WhileHeld_LetsGo()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);

            _rig.Surface.gameObject.SetActive(false);

            Assert.IsFalse(_rig.Finger.IsHeld);
        }

        [UnityTest]
        public IEnumerator Cancel_BySystem_LetsGoAsCancelled()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            yield return Touch(1, TouchPhase.Canceled, _rig.Free);

            Assert.IsFalse(_rig.Finger.IsHeld);
            Assert.IsTrue(_rig.Finger.LastReleaseCancelled);

            yield return Touch(2, TouchPhase.Began, _rig.Free);
            Assert.IsTrue(_rig.Finger.IsHeld);
        }

        [UnityTest]
        public IEnumerator Cancel_SecondFinger_KeepsTheFirst()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            yield return Touch(2, TouchPhase.Began, _rig.Free + Vector2.up * 60f);
            yield return Touch(2, TouchPhase.Canceled, _rig.Free + Vector2.up * 60f);

            Assert.IsTrue(_rig.Finger.IsHeld);
        }

        [UnityTest]
        public IEnumerator LoseFocusOrPause_WhileHeld_LetsGo(
            [Values("OnApplicationFocus", "OnApplicationPause")] string message)
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);

            // Getting the focus back or going on changes nothing.
            _rig.Surface.SendMessage(message, message == "OnApplicationFocus");
            Assert.IsTrue(_rig.Finger.IsHeld);

            _rig.Surface.SendMessage(message, message == "OnApplicationPause");
            Assert.IsFalse(_rig.Finger.IsHeld);
            Assert.IsTrue(_rig.Finger.LastReleaseCancelled);
        }

        [Test]
        public void MouseButtons_OtherThanTheLeft_AreIgnored()
        {
            var right = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Right, position = _rig.Free,
            };
            _rig.Surface.OnPointerDown(right);
            Assert.IsFalse(_rig.Finger.IsHeld);

            var left = new PointerEventData(EventSystem.current) { position = _rig.Free };
            _rig.Surface.OnPointerDown(left);
            _rig.Surface.OnPointerUp(right);
            Assert.IsTrue(_rig.Finger.IsHeld);
        }

        [Test]
        public void Metrics_OfThisScreen_FillTheCanvas()
        {
            ScreenMetrics metrics = _rig.Metrics;

            Assert.AreEqual(Screen.safeArea.height / 360f, metrics.PixelsPerDp, 0.001f);
            Assert.AreEqual(metrics.PixelsPerDp, metrics.GetComponent<Canvas>().scaleFactor, 0.001f);
            Assert.AreEqual(Screen.width, metrics.SizePixels.X);
            Assert.AreEqual(Screen.safeArea.xMax, metrics.SafeAreaPixels.Max.X);
        }

        // AC-4

        [UnityTest]
        public IEnumerator Release_AfterHolding_SquashesAndVanishesInATenthOfASecond()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            yield return Touch(1, TouchPhase.Ended, _rig.Free);
            Assert.IsTrue(_rig.Base.enabled);

            _rig.Time.Advance(0.05f);
            _rig.View.LateTick();
            Assert.AreEqual(0.5f, _rig.Base.transform.localScale.y, 0.01f);
            Assert.Greater(_rig.Base.transform.localScale.x, 1f);
            Assert.AreEqual(_rig.Base.transform.localScale, _rig.Knob.transform.localScale);

            _rig.Time.Advance(0.051f);
            _rig.View.LateTick();
            Assert.IsFalse(_rig.Base.enabled || _rig.Knob.enabled);

            yield return Touch(2, TouchPhase.Began, _rig.Free);
            Assert.AreEqual(Vector3.one, _rig.Base.transform.localScale);
        }

        // The way into the game.

        [UnityTest]
        public IEnumerator Press_BeforeTheGameIsLoaded_IsIgnored()
        {
            _rig.Dispose();
            _rig = new TouchRig(isLoaded: false);
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            Assert.IsFalse(_rig.Finger.IsHeld);
            Assert.IsFalse(_rig.Base.enabled);

            _rig.Saves.FinishLoading();
            yield return Touch(1, TouchPhase.Ended, _rig.Free);
            yield return Touch(2, TouchPhase.Began, _rig.Free);
            Assert.IsTrue(_rig.Stick.IsHeld);
        }

        [UnityTest]
        public IEnumerator Decorate_WhileHeld_DropsTheFingerAndTurnsTheJoystickOff()
        {
            yield return Touch(1, TouchPhase.Began, _rig.Free);
            _rig.Decor.Enter();
            Assert.IsFalse(_rig.Finger.IsHeld);
            yield return Touch(1, TouchPhase.Ended, _rig.Free);

            // The decorate mode uses the same finger, without a joystick.
            yield return Touch(2, TouchPhase.Began, _rig.Free);
            Assert.IsTrue(_rig.Finger.IsHeld);
            Assert.IsFalse(_rig.Stick.IsHeld);

            _rig.Decor.Exit();
            Assert.IsFalse(_rig.Finger.IsHeld);
            Assert.IsFalse(_rig.Stick.IsHeld);
            Assert.IsTrue(_rig.Stick.IsEnabled);
        }

        [Test]
        public void Unbind_Twice_LeavesNoListener()
        {
            Assert.AreEqual(1, _rig.Saves.ListenerCount);

            _rig.View.Unbind();
            _rig.View.Unbind();

            Assert.AreEqual(0, _rig.Saves.ListenerCount);
            _rig.Finger.TryPress(1, default);
            _rig.Decor.Enter();
            Assert.IsTrue(_rig.Finger.IsHeld);
        }

        private IEnumerator Touch(int finger, TouchPhase phase, Vector2 pixels)
        {
            _input.Touch(finger, phase, pixels);
            yield return null;
            yield return null;
            _rig.View.LateTick();
        }

        private IEnumerator AssertTap(int finger, Vector2 pixels, bool isTaken)
        {
            yield return Touch(finger, TouchPhase.Began, pixels);
            Assert.AreEqual(isTaken, _rig.Finger.IsHeld, pixels.ToString());
            yield return Touch(finger, TouchPhase.Ended, pixels);
        }

        private static void AssertNear(Vector2 expected, Vector3 actual) =>
            Assert.LessOrEqual(Vector2.Distance(expected, actual), OnePixel, $"{expected} and {actual}");
    }
}
