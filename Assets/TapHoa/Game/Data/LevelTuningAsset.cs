using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the shop level, edited in the Inspector. The level that each pack needs is in the pack. Rules:
    /// design/gdd/shop-level.md. Main thread only.
    /// </summary>
    /// <example><code>LevelTuning numbers = levelTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Level Tuning")]
    public sealed class LevelTuningAsset : TuningAsset<LevelTuning>
    {
        [SerializeField, Range(0, 100), Tooltip("For each unit that is scanned. Points.")]
        private int _pointsPerUnit = 1;

        [SerializeField, Range(0, 1000), Tooltip("For each favour that is done. Points.")]
        private int _pointsPerErrand = 10;

        [SerializeField, Range(1, 10000), Tooltip("Each level takes so many more than the one before. Points.")]
        private int _pointStep = 50;

        [SerializeField, Range(1, 100000), Tooltip("No level takes more than this. Points.")]
        private int _pointCap = 500;

        [SerializeField, Range(1, 100), Tooltip("The highest level.")]
        private int _lastLevel = 12;

        [SerializeField, Range(1, 100), Tooltip("The first helper comes at this level.")]
        private int _helperLevel = 5;

        [SerializeField, Range(1, 100), Tooltip("From this level on people knock.")]
        private int _knockLevel = 6;

        [SerializeField, Range(1, 100000), Tooltip("At the last level: for each ticket of the gift machine. Points.")]
        private int _pointsPerTicket = 500;

        [SerializeField, Tooltip("Each of these levels gives one old box.")]
        private int[] _boxLevels = { 2, 3, 7, 9, 10, 11 };

        [SerializeField, Range(1, 100), Tooltip("From this level on somebody may fill the shelves.")]
        private int _shelvesLevel = 7;

        [SerializeField, Range(1, 100), Tooltip("From this level on somebody may order goods.")]
        private int _ordersLevel = 9;

        [SerializeField, Range(1, 100), Tooltip("From this level on guests drop litter.")]
        private int _litterLevel = 3;

        [SerializeField, Range(1, 100), Tooltip("From this level on somebody may sweep the floor.")]
        private int _cleanerLevel = 8;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => LevelTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override LevelTuning Read() => new LevelTuning(
            _pointsPerUnit, _pointsPerErrand, _pointStep, _pointCap, _lastLevel, _helperLevel, _knockLevel,
            _pointsPerTicket, (int[])_boxLevels.Clone(), _shelvesLevel, _ordersLevel,
            _litterLevel, _cleanerLevel);
    }
}
