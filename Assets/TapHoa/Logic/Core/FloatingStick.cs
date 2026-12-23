using System;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The joystick that appears under the finger. Its middle stays where the finger came down. Rules:
    /// design/gdd/shopkeeper-control.md, core rules 1 to 5; ADR-0006, section 3. Main thread only.
    /// </summary>
    /// <example><code>
    /// var stick = new FloatingStick(capture, screenMetrics, tuning) { IsEnabled = true };
    /// </code></example>
    public sealed class FloatingStick : IStickInput
    {
        private readonly FingerCapture _finger;
        private readonly IScreenMetrics _screen;
        private readonly ITuned<ShopkeeperTuning> _tuning;

        /// <summary>Creates a joystick that is off.</summary>
        public FloatingStick(FingerCapture finger, IScreenMetrics screen, ITuned<ShopkeeperTuning> tuning)
        {
            _finger = finger;
            _screen = screen;
            _tuning = tuning;
        }

        /// <summary>False while the game loads and while the player decorates.</summary>
        public bool IsEnabled { get; set; }

        /// <inheritdoc/>
        public bool IsHeld => IsEnabled && _finger.IsHeld;

        /// <summary>The middle of the joystick, in pixels. Keeps its last value after the finger is up.</summary>
        public Vector2 Origin => _finger.PressPosition;

        /// <summary>The middle of the knob, in pixels, never farther out than the radius.</summary>
        public Vector2 Knob => Origin + Direction * (Tilt * RadiusPixels);

        /// <inheritdoc/>
        public Vector2 Direction => IsHeld ? FloorMath.SafeNormalize(_finger.Position - Origin) : Vector2.Zero;

        /// <inheritdoc/>
        public float Tilt
        {
            get
            {
                float radius = RadiusPixels;

                // The screen has no size for a moment while the app starts.
                if (!IsHeld || radius <= 0f) return 0f;

                return Math.Min(Vector2.Distance(_finger.Position, Origin), radius) / radius;
            }
        }

        private float RadiusPixels => _tuning.Value.StickRadius * _screen.PixelsPerDp;
    }
}
