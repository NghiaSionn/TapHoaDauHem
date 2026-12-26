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

        [SerializeField, Range(0f, 10f), Tooltip("Units sold in each minute the game is closed.")]
        private float _offlineRate = 0.5f;

        [SerializeField, Range(0f, 10f), Tooltip("Units more in each such minute, for every helper with work.")]
        private float _offlineHelperRate = 0.25f;

        [SerializeField, Range(0f, 1440f), Tooltip("Minutes away that count at most.")]
        private float _offlineCapMinutes = 120f;

        [SerializeField, Range(0f, 0.95f), Tooltip("Share of its price that decor from the tray brings back. No unit.")]
        private float _resellRate = 0.5f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => MoneyTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override MoneyTuning Read() =>
            new MoneyTuning(_startMoney, _offlineRate, _offlineCapMinutes, _resellRate, _offlineHelperRate);
    }
}
