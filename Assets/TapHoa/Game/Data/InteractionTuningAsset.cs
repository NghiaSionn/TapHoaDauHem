using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the spots, edited in the Inspector. Rules: design/gdd/interaction-ring.md, Tuning Knobs.
    /// Main thread only.
    /// </summary>
    /// <example><code>InteractionTuning numbers = interactionTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Interaction Tuning")]
    public sealed class InteractionTuningAsset : TuningAsset<InteractionTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(0.3f, 1.5f), Tooltip("Ring behind the counter. Metres.")]
        private float _counterRadius = 0.6f;

        [SerializeField, Range(0.3f, 1.5f), Tooltip("Ring at the computer. Metres.")]
        private float _computerRadius = 0.55f;

        [SerializeField, Range(0.3f, 1.5f), Tooltip("Ring at the delivery place. Metres.")]
        private float _deliveryRadius = 0.95f;

        [SerializeField, Range(0.3f, 1.5f), Tooltip("Area in front of a shelf. It is not drawn. Metres.")]
        private float _shelfRadius = 1.1f;

        [SerializeField, Range(0.01f, 0.5f), Tooltip("How much farther than the radius one goes to leave. Metres.")]
        private float _exitMargin = 0.1f;

        [SerializeField, Range(0f, 2f), Tooltip("Standing still this long opens the computer. Seconds.")]
        private float _computerStillTime = 0.25f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => InteractionTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override InteractionTuning Read() => new InteractionTuning(
            _counterRadius, _computerRadius, _deliveryRadius, _shelfRadius, _exitMargin, _computerStillTime);
    }
}
