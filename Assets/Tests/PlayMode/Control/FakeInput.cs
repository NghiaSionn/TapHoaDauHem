using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace TapHoa.Tests.PlayMode.Control
{
    /// <summary>
    /// A touch screen and a keyboard that the test moves. The input takes effect in the next frame, also when the
    /// editor has no focus. Losing the focus during a touch still drops the finger, as in the game. Dispose it to give the settings back.
    /// </summary>
    /// <example><code>
    /// _input.Touch(1, TouchPhase.Began, new Vector2(200f, 100f));
    /// yield return null;
    /// </code></example>
    internal sealed class FakeInput : IDisposable
    {
        private readonly InputSettings.BackgroundBehavior _background;
        private readonly InputSettings.EditorInputBehaviorInPlayMode _editor;
        private readonly Touchscreen _screen;
        private readonly Keyboard _keyboard;

        public FakeInput()
        {
            _background = InputSystem.settings.backgroundBehavior;
            _editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _screen = InputSystem.AddDevice<Touchscreen>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public void Touch(int finger, TouchPhase phase, Vector2 pixels) => InputSystem.QueueStateEvent(
            _screen, new TouchState { touchId = finger, phase = phase, position = pixels });

        /// <summary>Holds these keys and lets go of all others.</summary>
        public void HoldKeys(params Key[] keys)
        {
            // Someone may have typed on the real keyboard since.
            _keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
        }

        public void Dispose()
        {
            InputSystem.RemoveDevice(_screen);
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
        }
    }
}
