using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the funny guests, edited in the Inspector. Rules: design/gdd/funny-customers.md, Tuning
    /// Knobs. Main thread only.
    /// </summary>
    /// <example><code>FunnyTuning numbers = funnyTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Funny Tuning")]
    public sealed class FunnyTuningAsset : TuningAsset<FunnyTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(1, 100), Tooltip("Fewest customers from one funny guest to the next.")]
        private int _gapMin = 24;

        [SerializeField, Range(1, 100), Tooltip("Most customers from one funny guest to the next.")]
        private int _gapMax = 34;

        [SerializeField, Range(1, 100), Tooltip("In a new shop this customer is the first funny guest.")]
        private int _firstFunny = 15;

        [SerializeField, Range(0.5f, 10f), Tooltip("How long a trick takes. Seconds.")]
        private float _trickTime = 2.5f;

        [SerializeField, Range(1f, 30f), Tooltip("At the counter, from the start of a trick to the next. Seconds.")]
        private float _trickRepeat = 6f;

        [SerializeField, Range(0f, 5f), Tooltip("From the door into the shop, to the place of the first trick. Metres.")]
        private float _stageDepth = 1.5f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => FunnyTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override FunnyTuning Read() =>
            new FunnyTuning(_gapMin, _gapMax, _firstFunny, _trickTime, _trickRepeat, _stageDepth);
    }
}
