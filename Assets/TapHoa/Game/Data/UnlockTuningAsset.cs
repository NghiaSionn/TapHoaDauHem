using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of changing what a shelf sells, edited in the Inspector. Rules: design/gdd/unlocks.md, Tuning
    /// Knobs. Main thread only.
    /// </summary>
    /// <example><code>UnlockTuning numbers = unlockTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Unlock Tuning")]
    public sealed class UnlockTuningAsset : TuningAsset<UnlockTuning>
    {
        // The slider is wider than the safe range of the GDD, so the check can warn.
        [SerializeField, Range(0.1f, 3f), Tooltip("Standing still before a bare shelf sells other goods. Seconds.")]
        private float _swapHold = 0.8f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => UnlockTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override UnlockTuning Read() => new UnlockTuning(_swapHold);
    }
}
