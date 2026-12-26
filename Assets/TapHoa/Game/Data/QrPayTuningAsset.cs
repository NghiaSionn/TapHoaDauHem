using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>Numbers of the signs where guests pay by phone. design/gdd/qr-pay.md, Tuning Knobs.</summary>
    /// <example><code>QrPayTuning numbers = qrPayTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Qr Pay Tuning")]
    public sealed class QrPayTuningAsset : TuningAsset<QrPayTuning>
    {
        [SerializeField, Tooltip("The decor that is a sign to pay at.")]
        private string _signDecor = "decor_qr_sign";

        [SerializeField, Range(1, 20), Tooltip("A guest with more units goes to the counter. Units.")]
        private int _maxUnits = 3;

        [SerializeField, Range(0, 10), Tooltip("With fewer guests in the queue nobody pays alone. Guests.")]
        private int _minWaiting = 1;

        [SerializeField, Range(0f, 1f), Tooltip("How likely a guest uses a free sign.")]
        private float _chance = 0.8f;

        [SerializeField, Range(0f, 20f), Tooltip("How long a guest stands at the sign. Seconds of play.")]
        private float _payTime = 2.5f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => QrPayTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override QrPayTuning Read() => new QrPayTuning(_signDecor, _maxUnits, _minWaiting, _chance, _payTime);
    }
}
