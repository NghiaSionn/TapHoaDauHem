using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>Numbers of the loudspeaker. design/gdd/street-call.md, Tuning Knobs.</summary>
    /// <example><code>CallTuning numbers = callTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Call Tuning")]
    public sealed class CallTuningAsset : TuningAsset<CallTuning>
    {
        [SerializeField, Tooltip("The decor that calls.")]
        private string _decor = "decor_speaker";

        [SerializeField, Range(0.1f, 5f), Tooltip("How near the shopkeeper must come. Metres.")]
        private float _radius = 1.2f;

        [SerializeField, Range(1f, 600f), Tooltip("Seconds of play.")]
        private float _callTime = 40f;

        [SerializeField, Range(0f, 3600f), Tooltip("Seconds of play.")]
        private float _restTime = 150f;

        [SerializeField, Range(1f, 5f), Tooltip("So many times more guests while it calls.")]
        private float _guestFactor = 1.6f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => CallTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override CallTuning Read() => new CallTuning(_decor, _radius, _callTime, _restTime, _guestFactor);
    }
}
