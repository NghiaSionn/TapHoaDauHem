using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the regulars and the speech bubble, edited in the Inspector. Rules:
    /// design/gdd/regular-customers.md, Tuning Knobs. Main thread only.
    /// </summary>
    /// <example><code>RegularTuning numbers = regularTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Regular Tuning")]
    public sealed class RegularTuningAsset : TuningAsset<RegularTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(1, 20), Tooltip("Fewest customers from one regular to the next.")]
        private int _gapMin = 4;

        [SerializeField, Range(1, 20), Tooltip("Most customers from one regular to the next.")]
        private int _gapMax = 6;

        [SerializeField, Range(1, 20), Tooltip("In a new shop this customer is the first regular.")]
        private int _firstRegular = 3;

        [SerializeField, Range(0f, 10f), Tooltip("Standing before a piece of decor. Seconds.")]
        private float _stopTime = 3f;

        [SerializeField, Range(0f, 1f), Tooltip("Chance to talk about decor when none is new.")]
        private float _oldDecorChance = 0.5f;

        [SerializeField, Range(0.5f, 10f), Tooltip("How long a line stays. Seconds.")]
        private float _bubbleTime = 3.5f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => RegularTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override RegularTuning Read() =>
            new RegularTuning(_gapMin, _gapMax, _firstRegular, _stopTime, _oldDecorChance, _bubbleTime);
    }
}
