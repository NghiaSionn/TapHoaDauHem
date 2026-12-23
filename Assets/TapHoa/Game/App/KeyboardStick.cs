#if UNITY_EDITOR || DEVELOPMENT_BUILD
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEngine.InputSystem;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.App
{
    /// <summary>
    /// Adds WASD and the arrow keys to the joystick, always at full tilt. A finger goes first. This file is left out of
    /// a release build. Rules: design/gdd/shopkeeper-control.md, core rule 19. Main thread only.
    /// </summary>
    /// <example><code>IStickInput stick = new KeyboardStick(floatingStick);</code></example>
    internal sealed class KeyboardStick : IStickInput
    {
        private readonly FloatingStick _touch;

        /// <summary>The keys work only while <paramref name="touch"/> is enabled.</summary>
        public KeyboardStick(FloatingStick touch)
        {
            _touch = touch;
        }

        /// <inheritdoc/>
        public bool IsHeld => _touch.IsHeld || ReadKeys() != NVector2.Zero;

        /// <inheritdoc/>
        public NVector2 Direction => _touch.IsHeld ? _touch.Direction : FloorMath.SafeNormalize(ReadKeys());

        /// <inheritdoc/>
        public float Tilt => _touch.IsHeld ? _touch.Tilt : ReadKeys() == NVector2.Zero ? 0f : 1f;

        private NVector2 ReadKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !_touch.IsEnabled) return NVector2.Zero;

            NVector2 keys = NVector2.Zero;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) keys.Y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) keys.Y -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) keys.X += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) keys.X -= 1f;
            return keys;
        }
    }
}
#endif
