using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the daily photo, edited in the Inspector. Rules: design/gdd/shop-photo.md, Tuning Knobs. Main thread
    /// only.
    /// </summary>
    /// <example><code>PhotoTuning numbers = photoTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Photo Tuning")]
    public sealed class PhotoTuningAsset : TuningAsset<PhotoTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(1, 60), Tooltip("Photos the game keeps.")]
        private int _keep = 7;

        [SerializeField, Range(1, 100), Tooltip("Quality of the JPG.")]
        private int _quality = 85;

        [SerializeField, Range(35f, 80f), Tooltip("How far the photo camera looks down. Degrees.")]
        private float _pitch = 50f;

        [SerializeField, Range(1f, 20f), Tooltip("How long the small photo stays in the corner. Seconds.")]
        private float _thumbTime = 6f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => PhotoTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override PhotoTuning Read() => new PhotoTuning(_keep, _quality, _pitch, _thumbTime);
    }
}
