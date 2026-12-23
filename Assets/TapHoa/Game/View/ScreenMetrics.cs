using TapHoa.Logic.Core;
using UnityEngine;
using UnityEngine.UI;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Sits on the root canvas of the UI. The only place that reads the density and the safe area of the screen. Makes
    /// one unit of the canvas one dp and keeps the safe area object in place. Needs no Bind and runs before the
    /// EventSystem (-1000), so it is right even when GameRoot could not start. Rules: ADR-0006, sections 6 and 7.
    /// Main thread only.
    /// </summary>
    /// <example><code>float pixels = 48f * _screenMetrics.PixelsPerDp;</code></example>
    [DefaultExecutionOrder(-1100)]
    [RequireComponent(typeof(CanvasScaler))]
    public class ScreenMetrics : MonoBehaviour, IScreenMetrics
    {
        [SerializeField, Tooltip("Holds everything that can be touched. Its anchors are set from code.")]
        private RectTransform _safeArea;

        private CanvasScaler _scaler;
        private Rect _safeRect;
        private Vector2Int _size;
        private float _dpi = -1f;

        /// <inheritdoc/>
        public float PixelsPerDp { get; private set; }

        /// <inheritdoc/>
        public NVector2 SizePixels => new NVector2(_size.x, _size.y);

        /// <inheritdoc/>
        public float SafeBottomPixels => _safeRect.yMin;

        /// <inheritdoc/>
        public ScreenRect SafeAreaPixels => new ScreenRect(
            new NVector2(_safeRect.xMin, _safeRect.yMin), new NVector2(_safeRect.xMax, _safeRect.yMax));

        /// <summary>The safe area as the system gives it, in pixels. A test may override it.</summary>
        protected virtual Rect SystemSafeArea => Screen.safeArea;

        private void Awake()
        {
            _scaler = GetComponent<CanvasScaler>();
            Measure();
        }

        // Every frame: turning the phone around changes the safe area and nothing else.
        private void Update() => Measure();

        private void Measure()
        {
            // The density of a computer screen says nothing about the size of the Game window.
            float dpi = Application.isEditor ? 0f : Screen.dpi;
            var size = new Vector2Int(Screen.width, Screen.height);
            Rect safeRect = SystemSafeArea;
            if (dpi == _dpi && size == _size && safeRect == _safeRect) return;

            // The app has no screen for a moment while it starts or folds.
            if (size.x <= 0 || size.y <= 0 || safeRect.height <= 0f) return;

            _dpi = dpi;
            _size = size;
            _safeRect = safeRect;
            PixelsPerDp = ScreenScale.PixelsPerDp(dpi, safeRect.height);
            _scaler.scaleFactor = PixelsPerDp;
            _safeArea.anchorMin = safeRect.min / size;
            _safeArea.anchorMax = safeRect.max / size;
        }
    }
}
