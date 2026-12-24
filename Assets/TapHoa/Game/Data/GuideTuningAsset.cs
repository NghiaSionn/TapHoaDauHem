using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the guide arrow, for the designer. Values and safe ranges: design/gdd/guide-hints.md, Tuning Knobs.
    /// </summary>
    /// <example><code>GuideTuning numbers = guideTuning.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Guide Tuning")]
    public sealed class GuideTuningAsset : TuningAsset<GuideTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(0f, 12f), Tooltip("The arrow stays this long after its reason has gone. Seconds.")]
        private float _targetHold = 3f;

        [SerializeField, Range(1f, 120f), Tooltip("Standing still this long brings a hint. Seconds.")]
        private float _idleNudge = 20f;

        [SerializeField, Range(0f, 30f), Tooltip("How high the arrow hops. In dp.")]
        private float _bobHeight = 8f;

        [SerializeField, Range(0.2f, 3f), Tooltip("One hop. Seconds.")]
        private float _bobTime = 0.8f;

        [SerializeField, Range(10f, 80f), Tooltip("Width and height of the arrow. In dp.")]
        private float _arrowSize = 32f;

        [SerializeField, Range(0f, 80f), Tooltip("From the edge of the safe area to an arrow there. In dp.")]
        private float _edgeMargin = 24f;

        [SerializeField, Range(0f, 3f), Tooltip("Another box must be this much nearer to get the arrow. Metres.")]
        private float _boxSwitch = 0.5f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => GuideTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override GuideTuning Read() => new GuideTuning(
            _targetHold, _idleNudge, _bobHeight, _bobTime, _arrowSize, _edgeMargin, _boxSwitch);
    }
}
