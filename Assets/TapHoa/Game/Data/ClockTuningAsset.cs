using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the game clock, edited in the Inspector. Rules: design/gdd/day-night-clock.md, Tuning
    /// Knobs. Main thread only.
    /// </summary>
    /// <example><code>ClockTuning numbers = clockTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Clock Tuning")]
    public sealed class ClockTuningAsset : TuningAsset<ClockTuning>
    {
        // The sliders cover the ranges of the GDD's formulas, wider than the safe ranges, so the check can warn.
        [SerializeField, Range(20f, 200f), Tooltip("Seconds the morning light stays the same.")]
        private float _morningHold = 80f;

        [SerializeField, Range(20f, 200f), Tooltip("Seconds the afternoon light stays the same.")]
        private float _afternoonHold = 50f;

        [SerializeField, Range(20f, 200f), Tooltip("Seconds the night light stays the same.")]
        private float _nightHold = 50f;

        [SerializeField, Range(1f, 60f), Tooltip("Seconds each of the three turns between phases takes.")]
        private float _blendLength = 20f;

        [SerializeField, Range(1f, 120f), Tooltip("Minutes away after which the player comes back to a new morning.")]
        private float _awayResetMinutes = 10f;

        [SerializeField, Range(0.1f, 0.5f), Tooltip("Longest real time one frame may add, in seconds.")]
        private float _maxDelta = 0.25f;

        [SerializeField, Range(0.1f, 10f), Tooltip("Speed of the clock, times. 1 in real play, others only to test.")]
        private float _timeScale = 1f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => ClockTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override ClockTuning Read() => new ClockTuning(
            _morningHold, _afternoonHold, _nightHold, _blendLength, _awayResetMinutes, _maxDelta, _timeScale);
    }
}
