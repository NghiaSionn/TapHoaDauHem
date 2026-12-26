using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the litter on the floor, edited in the Inspector. Rules: design/gdd/litter.md, Tuning Knobs. Main
    /// thread only.
    /// </summary>
    /// <example><code>LitterTuning numbers = litterTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Litter Tuning")]
    public sealed class LitterTuningAsset : TuningAsset<LitterTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(0f, 1f), Tooltip("How likely a guest who paid drops something.")]
        private float _chance = 0.25f;

        [SerializeField, Range(0, LitterTuning.MaxCount), Tooltip("With so many pieces the guests keep theirs.")]
        private int _max = 6;

        [SerializeField, Range(0.1f, 3f), Tooltip("How near the shopkeeper must come to sweep a piece. Metres.")]
        private float _sweepRadius = 0.6f;

        [SerializeField, Range(0f, 10f), Tooltip("A guest so near to a bin uses it. Metres.")]
        private float _binRadius = 2.5f;

        [SerializeField, Range(0.1f, 10f), Tooltip("The helper needs so long for a piece. Seconds of play.")]
        private float _cleanTime = 1.2f;

        [SerializeField, Range(0f, 1f), Tooltip("Each piece takes this part of the chance for a tip.")]
        private float _tipCut = 0.1f;

        [SerializeField, Tooltip("The decor that takes litter.")]
        private DecorAsset[] _bins = System.Array.Empty<DecorAsset>();

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => LitterTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override LitterTuning Read() => new LitterTuning(
            _chance, _max, _sweepRadius, _binRadius, _cleanTime, _tipCut,
            System.Array.ConvertAll(_bins, bin => bin == null ? string.Empty : bin.ToSource().Id));
    }
}
