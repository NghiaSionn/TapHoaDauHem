using System;
using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>Numbers of eating in the shop. design/gdd/eat-in.md, Tuning Knobs.</summary>
    /// <example><code>EatTuning numbers = eatTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Eat Tuning")]
    public sealed class EatTuningAsset : TuningAsset<EatTuning>
    {
        [SerializeField, Tooltip("A guest sits on it.")]
        private string _seatDecor = "decor_plastic_stool";

        [SerializeField, Tooltip("Beside it a seat brings more.")]
        private string _tableDecor = "decor_plastic_table";

        [SerializeField, Tooltip("IDs of goods to eat at once. The first one comes in a bowl.")]
        private string[] _food = { "good_noodle", "good_bread", "good_ice_cream", "good_coffee", "good_soda" };

        [SerializeField, Range(0f, 1f), Tooltip("How likely a guest with food takes a free seat.")]
        private float _chance = 0.5f;

        [SerializeField, Range(1f, 60f), Tooltip("Seconds of play.")]
        private float _eatTime = 8f;

        [SerializeField, Range(0.1f, 5f), Tooltip("From the middle of the seat to the middle of the table. Metres.")]
        private float _tableReach = 1.1f;

        [SerializeField, Range(0, 100), Tooltip("Thousands of dong.")]
        private int _pay = 4;

        [SerializeField, Range(0, 100), Tooltip("Thousands of dong.")]
        private int _tablePay = 8;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => EatTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override EatTuning Read() => new EatTuning(
            _seatDecor, _tableDecor, (string[])(_food ?? Array.Empty<string>()).Clone(), _chance, _eatTime, _tableReach,
            _pay, _tablePay);
    }
}
