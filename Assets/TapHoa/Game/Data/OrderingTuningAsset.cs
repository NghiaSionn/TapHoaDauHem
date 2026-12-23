using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of ordering and of the courier, edited in the Inspector. Rules: design/gdd/ordering.md,
    /// Tuning Knobs. Main thread only.
    /// </summary>
    /// <example><code>OrderingTuning numbers = orderingTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Ordering Tuning")]
    public sealed class OrderingTuningAsset : TuningAsset<OrderingTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(0.5f, 20f), Tooltip("From the order to the box at the door. Seconds.")]
        private float _deliveryTime = 3.5f;

        [SerializeField, Range(1, 12), Tooltip("On order and at the door together. Add box spots too. Boxes.")]
        private int _maxDoorBoxes = 6;

        [SerializeField, Range(0.5f, 5f), Tooltip("The courier rides from the alley to the door. Seconds.")]
        private float _rideIn = 1.5f;

        [SerializeField, Range(0f, 5f), Tooltip("Orders this close together share a trip. Seconds.")]
        private float _batchWindow = 1f;

        [SerializeField, Range(0f, 1f), Tooltip("Between two boxes of one trip on the ground. Seconds.")]
        private float _dropInterval = 0.15f;

        [SerializeField, Range(0f, 2f), Tooltip("From the last box until the courier turns back. Seconds.")]
        private float _leaveDelay = 0.3f;

        [SerializeField, Range(0f, 1f), Tooltip("A box falls from the seat to the ground. Seconds.")]
        private float _dropTime = 0.3f;

        [SerializeField, Range(0f, 2f), Tooltip("The courier turns around. Seconds.")]
        private float _turnTime = 0.3f;

        [SerializeField, Range(0.5f, 5f), Tooltip("The courier rides away after turning. Seconds.")]
        private float _rideOut = 1.2f;

        [SerializeField, Tooltip("ID of the goods in the box at the door of a new shop. No unit.")]
        private string _firstBoxGoodId = "good_noodle";

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => OrderingTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override OrderingTuning Read() => new OrderingTuning(
            _deliveryTime, _maxDoorBoxes, _rideIn, _batchWindow, _dropInterval, _leaveDelay, _dropTime, _turnTime,
            _rideOut, _firstBoxGoodId);
    }
}
