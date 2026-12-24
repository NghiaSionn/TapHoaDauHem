using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers that two or more systems read, edited in the Inspector. Rules: ADR-0003, section 1. Main
    /// thread only.
    /// </summary>
    /// <example><code>SharedTuning numbers = sharedTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Shared Tuning")]
    public sealed class SharedTuningAsset : TuningAsset<SharedTuning>
    {
        // The sliders are wider than the safe ranges of the GDDs, so the check can warn.
        [SerializeField, Range(1, 30), Tooltip("Hearts customers may give a piece that was just placed. Hearts.")]
        private int _newHearts = 10;

        [SerializeField, Range(1, 8), Tooltip("A piece moved this far is new again. Cells.")]
        private int _heartMoveCells = 2;

        [SerializeField, Range(0, 20), Tooltip("Extra cost of walking through standing decor. Cells.")]
        private int _decorPathCost = 3;

        [SerializeField, Range(0f, 0.75f), Tooltip("Width of the free strip a straight walk needs. Metres.")]
        private float _pathClearance = 0.5f;

        [SerializeField, Range(1, 400), Tooltip("The most decor the player may own. Pieces.")]
        private int _maxOwnedDecor = 150;

        [SerializeField, Range(0f, 2f), Tooltip("The camera and the light change to decorating and back. Seconds.")]
        private float _decorTransitionTime = 0.5f;

        [SerializeField, Range(0f, 200f), Tooltip("Height of the tray at the bottom while decorating. dp.")]
        private float _trayHeight = 112f;

        [SerializeField, Range(0f, 2f), Tooltip("One unit flies from a box to its slot on a shelf. Seconds.")]
        private float _flyTime = 0.25f;

        [SerializeField, Range(1f, 40f), Tooltip("A finger that went farther drags, one that did not taps. dp.")]
        private float _dragThreshold = 12f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => SharedTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override SharedTuning Read() => new SharedTuning(
            _newHearts, _heartMoveCells, _decorPathCost, _pathClearance, _maxOwnedDecor, _decorTransitionTime,
            _trayHeight, _flyTime, _dragThreshold);
    }
}
