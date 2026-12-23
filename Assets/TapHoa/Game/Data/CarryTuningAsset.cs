using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of carrying boxes, edited in the Inspector. Rules: design/gdd/carry-stock.md, Tuning Knobs.
    /// Main thread only.
    /// </summary>
    /// <example><code>CarryTuning numbers = carryTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Carry Tuning")]
    public sealed class CarryTuningAsset : TuningAsset<CarryTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(1, 5), Tooltip("In the hands at once. Boxes.")]
        private int _maxCarry = 2;

        [SerializeField, Range(0.1f, 1f), Tooltip("A box nearer than this is picked up. Metres.")]
        private float _pickRadius = 0.45f;

        [SerializeField, Range(0.02f, 0.5f), Tooltip("Between two units that go to a shelf. Seconds.")]
        private float _stockInterval = 0.15f;

        [SerializeField, Range(0.02f, 0.5f), Tooltip("Between two boxes that go back to the door. Seconds.")]
        private float _returnInterval = 0.15f;

        [SerializeField, Range(0f, 1f), Tooltip("An empty box folds and disappears. Seconds.")]
        private float _foldTime = 0.3f;

        [SerializeField, Range(0.2f, 1f), Tooltip("Bottom of the lowest box in the hands. Metres.")]
        private float _carryHeight = 0.55f;

        [SerializeField, Range(0.1f, 0.8f), Tooltip("Part of the box that gets lower with each unit. Metres.")]
        private float _boxFullHeight = 0.36f;

        [SerializeField, Range(0.005f, 0.2f), Tooltip("Part of the box that stays until it is empty. Metres.")]
        private float _boxBase = 0.04f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => CarryTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override CarryTuning Read() => new CarryTuning(
            _maxCarry, _pickRadius, _stockInterval, _returnInterval, _foldTime, _carryHeight, _boxFullHeight, _boxBase);
    }
}
