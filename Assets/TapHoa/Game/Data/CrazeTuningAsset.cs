using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>Numbers of the craze for one good. design/gdd/craze.md, Tuning Knobs.</summary>
    /// <example><code>CrazeTuning numbers = crazeTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Craze Tuning")]
    public sealed class CrazeTuningAsset : TuningAsset<CrazeTuning>
    {
        [SerializeField, Range(0f, 1f), Tooltip("How likely a part of the day has a craze.")]
        private float _chance = 0.6f;

        [SerializeField, Range(0f, 60f), Tooltip("So long after the part of the day began. Seconds of play.")]
        private float _delay = 8f;

        [SerializeField, Range(1f, 240f), Tooltip("How long it lasts. Seconds of play.")]
        private float _length = 40f;

        [SerializeField, Range(1f, 20f), Tooltip("The shelf draws so many times more guests than a plain one.")]
        private float _pull = 5f;

        [SerializeField, Range(1, 100), Tooltip("The first level of the shop that has a craze.")]
        private int _level = 3;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => CrazeTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override CrazeTuning Read() => new CrazeTuning(_chance, _delay, _length, _pull, _level);
    }
}
