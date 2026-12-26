using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the thief, edited in the Inspector. Rules: design/gdd/thief.md, Tuning Knobs. Main thread only.
    /// </summary>
    /// <example><code>ThiefTuning numbers = thiefTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Thief Tuning")]
    public sealed class ThiefTuningAsset : TuningAsset<ThiefTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(1, 100), Tooltip("From this level of the shop on a thief may come.")]
        private int _level = 6;

        [SerializeField, Range(0f, 1f), Tooltip("How likely one comes in a night.")]
        private float _chance = 0.6f;

        [SerializeField, Range(0f, 80f), Tooltip("The latest moment, from the beginning of the night. Seconds of play.")]
        private float _latest = 40f;

        [SerializeField, Range(1, ThiefTuning.MaxUnits), Tooltip("Units wanted when nothing watches the shop.")]
        private int _units = 3;

        [SerializeField, Range(0.1f, 5f), Tooltip("On the way in. Metres per second.")]
        private float _sneakSpeed = 1.2f;

        [SerializeField, Range(0.1f, 5f), Tooltip("On the way out. The shopkeeper must be faster. Metres per second.")]
        private float _runSpeed = 2.6f;

        [SerializeField, Range(0f, 10f), Tooltip("Looks around so long before the first unit. Seconds of play.")]
        private float _lookTime = 1.5f;

        [SerializeField, Range(0f, 10f), Tooltip("Each guard makes that so much longer. Seconds of play.")]
        private float _guardTime = 1.5f;

        [SerializeField, Range(0.1f, 10f), Tooltip("For each unit. Seconds of play.")]
        private float _takeTime = 0.8f;

        [SerializeField, Range(0.1f, 3f), Tooltip("How near the shopkeeper must come. Metres.")]
        private float _catchRadius = 0.8f;

        [SerializeField, Range(0.1f, 10f), Tooltip("A caught thief says sorry for so long. Seconds of play.")]
        private float _caughtTime = 1.6f;

        [SerializeField, Range(0, 200), Tooltip("What a caught thief leaves. Thousands of dong.")]
        private int _sorryMoney = 15;

        [SerializeField, Tooltip("The decor that watches the shop.")]
        private DecorAsset[] _guards = System.Array.Empty<DecorAsset>();

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => ThiefTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override ThiefTuning Read() => new ThiefTuning(
            _level, _chance, _latest, _units, _sneakSpeed, _runSpeed, _lookTime, _guardTime, _takeTime, _catchRadius,
            _caughtTime, _sorryMoney,
            System.Array.ConvertAll(_guards, guard => guard == null ? string.Empty : guard.ToSource().Id));
    }
}
