using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>Numbers of what a guest thinks. design/gdd/guest-thoughts.md, Tuning Knobs.</summary>
    /// <example><code>ThoughtTuning numbers = thoughtTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Thought Tuning")]
    public sealed class ThoughtTuningAsset : TuningAsset<ThoughtTuning>
    {
        [SerializeField, Range(0.5f, 30f), Tooltip("How long the bubble stays. Seconds of play.")]
        private float _shownTime = 3f;

        [SerializeField, Range(0f, 600f), Tooltip("Who waits longer than this to pay is less happy. Seconds of play.")]
        private float _waitLimit = 12f;

        [SerializeField, Range(0.05f, 2f), Tooltip("A finger that is up again within this time was a tap. Real seconds.")]
        private float _tapTime = 0.3f;

        [SerializeField, Range(1f, 60f), Tooltip("A finger that went further than this was no tap. In dp.")]
        private float _tapSlop = 12f;

        [SerializeField, Range(1f, 100f), Tooltip("How far from the body a tap still counts. In dp.")]
        private float _tapReach = 24f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => ThoughtTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override ThoughtTuning Read() =>
            new ThoughtTuning(_shownTime, _waitLimit, _tapTime, _tapSlop, _tapReach);
    }
}
