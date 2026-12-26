using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the bigger shop, edited in the Inspector. Rules: design/gdd/shop-tier.md, Tuning Knobs. Main thread
    /// only.
    /// </summary>
    /// <example><code>TierTuning numbers = tierTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Tier Tuning")]
    public sealed class TierTuningAsset : TuningAsset<TierTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(1, 5000), Tooltip("What the bigger shop costs. Coins.")]
        private int _price = 600;

        [SerializeField, Range(0, 5), Tooltip("Packs that must be open first.")]
        private int _packsNeeded = 2;

        [SerializeField, Range(1f, 3f), Tooltip("Customers come this many times as often.")]
        private float _guestFactor = 1.25f;

        [SerializeField, Range(0.05f, 3f), Tooltip("Until the screen is covered, and again until it is uncovered. Seconds.")]
        private float _coverTime = 0.6f;

        [SerializeField, Range(0f, 0.5f), Tooltip("Customers come this much more often for each shelf the player added.")]
        private float _extraShelfGuests = 0.05f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => TierTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override TierTuning Read() => new TierTuning(
            _price, _packsNeeded, _guestFactor, _coverTime, _extraShelfGuests);
    }
}
