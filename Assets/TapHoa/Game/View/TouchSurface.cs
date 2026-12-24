using TapHoa.Logic.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using NVector2 = System.Numerics.Vector2;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Takes every touch that no button took, and gives it to the <see cref="FingerCapture"/>. Draws nothing. It lies
    /// on the lowest canvas, next to the buttons and never above them in the hierarchy, or it would take their drags.
    /// Switch <see cref="Graphic.raycastTarget"/> off to close it. Rules: ADR-0006, sections 1 and 2. Main thread only.
    /// </summary>
    /// <example><code>_surface.Bind(fingerCapture, screenMetrics);</code></example>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TouchSurface : Graphic, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler,
        IPointerUpHandler
    {
        private FingerCapture _finger;
        private IScreenMetrics _screen;

        /// <summary>Before this call every touch is ignored.</summary>
        public void Bind(FingerCapture finger, IScreenMetrics screen)
        {
            _finger = finger;
            _screen = screen;
        }

        /// <inheritdoc/>
        public void OnPointerDown(PointerEventData eventData)
        {
            // In the editor the other mouse buttons come with the same pointer ID.
            if (_finger == null || eventData.button != PointerEventData.InputButton.Left) return;

            _finger.TryPress(eventData.pointerId, ToLogic(eventData.position));
        }

        /// <summary>Lets a drag begin with the first movement, however small.</summary>
        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        /// <inheritdoc/>
        public void OnDrag(PointerEventData eventData)
        {
            if (_finger == null || eventData.button != PointerEventData.InputButton.Left) return;

            NVector2 position = ToLogic(eventData.position);
            if (!_finger.Move(eventData.pointerId, position)) return;

            // Leaving the screen counts as letting go. Only a mouse can do it.
            if (!new ScreenRect(NVector2.Zero, _screen.SizePixels).Contains(position)) _finger.Forget();
        }

        /// <inheritdoc/>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (_finger == null || eventData.button != PointerEventData.InputButton.Left) return;

            _finger.Release(eventData.pointerId, ToLogic(eventData.position), IsCancelled(eventData));
        }

        /// <summary>Lets go: a surface that is off hears nothing more about the finger.</summary>
        protected override void OnDisable()
        {
            _finger?.Forget();
            base.OnDisable();
        }

        /// <inheritdoc/>
        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();

        // The input module stops while the app has no focus, so the finger might never be reported as up.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) _finger?.Forget();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) _finger?.Forget();
        }

        // uGUI reports a touch that Android took away in the same way as a finger that went up.
        internal static bool IsCancelled(PointerEventData eventData)
        {
            if (!(eventData is ExtendedPointerEventData { device: Touchscreen touchscreen } extended)) return false;

            for (int i = 0; i < touchscreen.touches.Count; i++)
            {
                if (touchscreen.touches[i].touchId.ReadValue() == extended.touchId)
                {
                    return touchscreen.touches[i].phase.ReadValue() == TouchPhase.Canceled;
                }
            }

            return false;
        }

        private static NVector2 ToLogic(Vector2 position) => new NVector2(position.x, position.y);
    }
}
