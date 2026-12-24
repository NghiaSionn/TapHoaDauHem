using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the decorate mode, edited in the Inspector. Rules: design/gdd/decorate-mode.md, Tuning
    /// Knobs. Main thread only.
    /// </summary>
    /// <example><code>DecorateTuning numbers = decorateTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Decorate Tuning")]
    public sealed class DecorateTuningAsset : TuningAsset<DecorateTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(0f, 120f), Tooltip("A dragged piece is this much higher than the finger. dp.")]
        private float _fingerOffset = 56f;

        [SerializeField, Range(0.1f, 1f), Tooltip("A finger that is up within this time taps. Seconds.")]
        private float _tapMaxTime = 0.35f;

        [SerializeField, Range(0f, 90f), Tooltip("A drag on the tray takes a piece up to this far off straight up. Degrees.")]
        private float _takeAngle = 45f;

        [SerializeField, Range(0f, 100f), Tooltip("Smallest width and height of the area that touches a piece. dp.")]
        private float _minTouch = 48f;

        [SerializeField, Range(40f, 120f), Tooltip("Diameter of a slot of the tray. dp.")]
        private float _slotSize = 72f;

        [SerializeField, Range(0f, 40f), Tooltip("Empty space at both ends of the tray. dp.")]
        private float _trayMargin = 16f;

        [SerializeField, Range(0f, 1f), Tooltip("The tray and the buttons come and go. Seconds.")]
        private float _uiTime = 0.25f;

        [SerializeField, Range(0f, 1f), Tooltip("A piece goes back to where it was. Seconds.")]
        private float _flyBackTime = 0.2f;

        [SerializeField, Range(0f, 1f), Tooltip("A piece goes into the tray. Seconds.")]
        private float _stowTime = 0.3f;

        [SerializeField, Range(0f, 0.5f), Tooltip("A piece grows this much when it is selected. 0.1 is 10%.")]
        private float _selectBounce = 0.1f;

        [SerializeField, Range(0f, 1f), Tooltip("A dragged piece is this far above the floor. Metres.")]
        private float _ghostLift = 0.15f;

        [SerializeField, Range(0f, 1f), Tooltip("Opacity of the green and red cells.")]
        private float _tintAlpha = 0.55f;

        [SerializeField, Range(0f, 1f), Tooltip("Opacity of the grid.")]
        private float _gridAlpha = 0.35f;

        [SerializeField, Range(0f, 1f), Tooltip("Opacity of the grid during a drag.")]
        private float _gridDragAlpha = 0.6f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => DecorateTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override DecorateTuning Read() => new DecorateTuning(
            _fingerOffset, _tapMaxTime, _takeAngle, _minTouch, _slotSize, _trayMargin, _uiTime, _flyBackTime, _stowTime,
            _selectBounce, _ghostLift, _tintAlpha, _gridAlpha, _gridDragAlpha);
    }
}
