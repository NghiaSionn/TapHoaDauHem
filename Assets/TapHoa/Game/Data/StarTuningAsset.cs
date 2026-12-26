using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of what the guests think of the shop, edited in the Inspector. Rules: design/gdd/shop-stars.md, Tuning
    /// Knobs. Main thread only.
    /// </summary>
    /// <example><code>StarTuning numbers = starTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Star Tuning")]
    public sealed class StarTuningAsset : TuningAsset<StarTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(1, LitterTuning.MaxCount), Tooltip("With so much litter the floor is as dirty as it gets.")]
        private int _dirtyCount = 4;

        [SerializeField, Range(1, 100), Tooltip("With so many points of decor the shop is as pretty as it gets.")]
        private int _prettyPoints = 16;

        [SerializeField, Range(0f, 60f), Tooltip("Nobody minds so short a wait. Seconds of play.")]
        private float _waitFine = 12f;

        [SerializeField, Range(1f, 120f), Tooltip("The worst wait. Seconds of play.")]
        private float _waitLong = 40f;

        [SerializeField, Range(0.01f, 1f), Tooltip("How much one guest moves the marks.")]
        private float _opinionWeight = 0.08f;

        [SerializeField, Range(0f, 1f), Tooltip("A guest with a lower mark shows why.")]
        private float _complaintBelow = 0.5f;

        [SerializeField, Range(0f, 60f), Tooltip("The least time between two such pictures. Seconds of play.")]
        private float _complaintGap = 12f;

        [SerializeField, Range(0.5f, 1f), Tooltip("How many guests come with one star. 1 is the usual number.")]
        private float _fewGuests = 0.85f;

        [SerializeField, Range(1f, 2f), Tooltip("How many guests come with five stars.")]
        private float _manyGuests = 1.2f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => StarTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override StarTuning Read() => new StarTuning(
            _dirtyCount, _prettyPoints, _waitFine, _waitLong, _opinionWeight, _complaintBelow, _complaintGap, _fewGuests,
            _manyGuests);
    }
}
