using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the wallet, edited in the Inspector. Rules: design/gdd/money.md, Tuning Knobs.
    /// Main thread only.
    /// </summary>
    /// <example><code>MoneyTuning numbers = moneyTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Money Tuning")]
    public sealed class MoneyTuningAsset : TuningAsset<MoneyTuning>
    {
        // Wider than the safe range of 30 to 120, so the check can warn.
        [SerializeField, Range(0, 500), Tooltip("Money of a new shop, in thousands of đồng.")]
        private int _startMoney = 60;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => MoneyTuning.Check(_startMoney, name, problems);

        /// <inheritdoc/>
        public override MoneyTuning Read() => new MoneyTuning(_startMoney);
    }
}
