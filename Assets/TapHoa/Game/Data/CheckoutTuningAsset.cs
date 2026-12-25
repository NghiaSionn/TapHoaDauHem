using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the checkout, edited in the Inspector. Rules: design/gdd/checkout.md, Tuning Knobs. Main
    /// thread only.
    /// </summary>
    /// <example><code>CheckoutTuning numbers = checkoutTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Checkout Tuning")]
    public sealed class CheckoutTuningAsset : TuningAsset<CheckoutTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(0.05f, 1f), Tooltip("To scan one unit. Seconds.")]
        private float _scanTime = 0.2f;

        [SerializeField, Range(0f, 1f), Tooltip("From the last unit to the payment. Seconds.")]
        private float _closeTime = 0.15f;

        [SerializeField, Range(0f, 10f), Tooltip("Payments this close together make the sound rise. Seconds.")]
        private float _streakWindow = 1.5f;

        [SerializeField, Range(0, 7), Tooltip("The sound rises this many steps at most. Steps of the scale.")]
        private int _streakCap = 4;

        [SerializeField, Range(1f, 100f), Tooltip("With this many points of decor every second guest tips. Points.")]
        private float _tipHalfPoints = 20f;

        [SerializeField, Range(0f, 1f), Tooltip("How big a tip is. Part of the bill.")]
        private float _tipShare = 0.3f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => CheckoutTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override CheckoutTuning Read() => new CheckoutTuning(
            _scanTime, _closeTime, _streakWindow, _streakCap, _tipHalfPoints, _tipShare);
    }
}
