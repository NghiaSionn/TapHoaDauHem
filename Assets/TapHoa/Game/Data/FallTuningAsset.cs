using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the goods that fall from a shelf, edited in the Inspector. Rules: design/gdd/falling-goods.md, Tuning
    /// Knobs. Main thread only.
    /// </summary>
    /// <example><code>FallTuning numbers = fallTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Fall Tuning")]
    public sealed class FallTuningAsset : TuningAsset<FallTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(0f, 1f), Tooltip("How likely goods fall when a customer takes a unit.")]
        private float _chance = 0.12f;

        [SerializeField, Range(0f, 600f), Tooltip("Between two falls. Seconds of play.")]
        private float _gap = 60f;

        [SerializeField, Range(1, FallTuning.MaxCount), Tooltip("Units that fall together.")]
        private int _count = 3;

        [SerializeField, Range(0.1f, 3f), Tooltip("From the shelf until a unit lies still. Seconds.")]
        private float _fallTime = 0.9f;

        [SerializeField, Range(0.1f, 3f), Tooltip("How near the shopkeeper must come to pick up a unit. Metres.")]
        private float _pickRadius = 0.9f;

        [SerializeField, Range(1f, 300f), Tooltip("After this time a unit goes back alone. Seconds of play.")]
        private float _patience = 30f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => FallTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override FallTuning Read() => new FallTuning(_chance, _gap, _count, _fallTime, _pickRadius, _patience);
    }
}
