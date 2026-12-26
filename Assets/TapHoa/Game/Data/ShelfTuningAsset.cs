using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the shelves, edited in the Inspector. Rules: ADR-0003, section 1. Main thread only.
    /// </summary>
    /// <example><code>ShelfTuning numbers = shelfTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Shelf Tuning")]
    public sealed class ShelfTuningAsset : TuningAsset<ShelfTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(1, 48), Tooltip("Units that fit on a shelf. Change the model too. Units.")]
        private int _capacity = 18;

        [SerializeField, Range(1, 12), Tooltip("Units side by side on one board. Units.")]
        private int _slotsPerRow = 6;

        [SerializeField, Range(1, 12), Tooltip("Below this the small picture shows over the shelf. Units.")]
        private int _lowStock = 3;

        [SerializeField, Range(0, 12), Tooltip("Units on each shelf of a new shop. Units.")]
        private int _startStock = 3;

        [SerializeField, Range(0f, 1f), Tooltip("Ice box: a guest who has enough takes one more. Chance.")]
        private float _iceMore = 0.5f;

        [SerializeField, Range(1f, 5f), Tooltip("Hanging goods pull so many times as much. No unit.")]
        private float _hangPull = 1.5f;

        [SerializeField, Range(0f, 1f), Tooltip("Candy jars: a guest takes one on the way to the counter. Chance.")]
        private float _jarMore = 0.25f;

        [SerializeField, Range(0f, 1f), Tooltip("Freezer: a guest who has enough takes one more. Chance.")]
        private float _freezerMore = 0.6f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => ShelfTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override ShelfTuning Read() => new ShelfTuning(
            _capacity, _slotsPerRow, _lowStock, _startStock, _iceMore, _hangPull, _jarMore, _freezerMore);
    }
}
