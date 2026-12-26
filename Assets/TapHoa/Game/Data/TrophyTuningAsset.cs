using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>Numbers of the cups on the shelves. design/gdd/trophies.md, Tuning Knobs.</summary>
    /// <example><code>TrophyTuning numbers = trophyTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Trophy Tuning")]
    public sealed class TrophyTuningAsset : TuningAsset<TrophyTuning>
    {
        [SerializeField, Tooltip("Sold units for bronze, silver and gold.")]
        private int[] _units = { 50, 250, 1000 };

        [SerializeField, Tooltip("What bronze, silver and gold bring. Thousands of dong.")]
        private int[] _rewards = { 50, 150, 500 };

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => TrophyTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override TrophyTuning Read() => new TrophyTuning((int[])_units.Clone(), (int[])_rewards.Clone());
    }
}
