using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using UnityEngine.UI;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The joystick on the screen and the surface that feeds it. Opens the surface when the game is loaded, drops the
    /// finger when the decorate mode starts or ends, and draws the joystick where the finger is. Rules:
    /// design/gdd/shopkeeper-control.md, UI Requirements; ADR-0006, sections 1 to 3. Main thread only.
    /// </summary>
    /// <example><code>
    /// _touchView.Bind(finger, stick, decorSession, saveService, screenMetrics, tuning, this); // before loading ends
    /// _touchView.LateTick();                                                                  // every LateUpdate
    /// </code></example>
    public sealed class TouchView : GameView
    {
        // The look of the joystick, from the UI Requirements of the GDD.
        private const float KnobSize = 0.45f;

        // The picture of the knob has room for its shadow around it.
        private const float KnobPicture = 256f / 224f;

        private const float VanishTime = 0.1f;
        private const float VanishWidening = 0.15f;

        [SerializeField, Tooltip("Takes the touches. Fills the safe area.")]
        private TouchSurface _surface;

        [SerializeField, Tooltip("The round base of the joystick.")]
        private Image _base;

        [SerializeField, Tooltip("The knob, drawn over the base.")]
        private Image _knob;

        private FingerCapture _finger;
        private FloatingStick _stick;
        private IDecorSession _decor;
        private ISaveService _saveService;
        private ITuned<ShopkeeperTuning> _tuning;
        private IRealTime _time;
        private IReadOnlyList<IOverlayScreen> _overlays;

        private TimedMotion _vanish;
        private bool _isStickShown;

        /// <summary>Connects the view. The joystick stays off until <see cref="ISaveService.Loaded"/>.</summary>
        public void Bind(
            FingerCapture finger, FloatingStick stick, IDecorSession decor, ISaveService saveService,
            IScreenMetrics screen, ITuned<ShopkeeperTuning> tuning, IRealTime time,
            IReadOnlyList<IOverlayScreen> overlays)
        {
            _finger = finger;
            _stick = stick;
            _decor = decor;
            _saveService = saveService;
            _tuning = tuning;
            _time = time;
            _overlays = overlays;
            _surface.Bind(finger, screen);
            _surface.raycastTarget = false;
            Show(false);

            _saveService.Loaded += OnLoaded;
            _decor.Entered += OnScreenChanged;
            _decor.Exited += OnScreenChanged;
            foreach (IOverlayScreen overlay in _overlays) overlay.OpenChanged += OnScreenChanged;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_saveService == null) return;

            _saveService.Loaded -= OnLoaded;
            _decor.Entered -= OnScreenChanged;
            _decor.Exited -= OnScreenChanged;
            foreach (IOverlayScreen overlay in _overlays) overlay.OpenChanged -= OnScreenChanged;
            _saveService = null;
        }

        /// <summary>Draws the joystick. Call it once per frame, after the rules.</summary>
        public void LateTick()
        {
            // The swipe to the home screen starts at the lower edge. Units of the canvas are dp.
            var edge = new Vector2(0f, _tuning.Value.EdgeGuard);
            if (_surface.rectTransform.offsetMin != edge) _surface.rectTransform.offsetMin = edge;

            if (_stick.IsHeld)
            {
                DrawHeld();
            }
            else if (_base.enabled)
            {
                DrawVanishing();
            }
        }

        private void DrawHeld()
        {
            Show(true);
            _isStickShown = true;
            float size = 2f * _tuning.Value.StickRadius;
            Place(_base.rectTransform, _stick.Origin, size);
            Place(_knob.rectTransform, _stick.Knob, size * KnobSize * KnobPicture);
        }

        private void DrawVanishing()
        {
            if (_isStickShown)
            {
                _isStickShown = false;
                _vanish = new TimedMotion(_time.RealTime, VanishTime);
            }

            float progress = _vanish.Progress(_time.RealTime);
            var scale = new Vector3(1f + VanishWidening * progress, 1f - progress, 1f);
            _base.rectTransform.localScale = scale;
            _knob.rectTransform.localScale = scale;
            if (progress >= 1f) Show(false);
        }

        // Neither decorating nor looking at another screen.
        private bool IsFree
        {
            get
            {
                foreach (IOverlayScreen overlay in _overlays)
                {
                    if (overlay.IsOpen) return false;
                }

                return !_decor.IsActive;
            }
        }

        private void OnLoaded()
        {
            _stick.IsEnabled = IsFree;
            _surface.raycastTarget = true;
        }

        private void OnScreenChanged()
        {
            _finger.Forget();
            _stick.IsEnabled = IsFree;
        }

        private void Show(bool isShown)
        {
            _base.enabled = isShown;
            _knob.enabled = isShown;
        }

        // On an overlay canvas a world position is a point in pixels.
        private static void Place(RectTransform part, NVector2 pixels, float size)
        {
            part.position = new Vector3(pixels.X, pixels.Y, 0f);
            part.sizeDelta = new Vector2(size, size);
            part.localScale = Vector3.one;
        }
    }
}
