using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the riders on the road, edited in the Inspector. Rules: design/quick-specs/alley-life.md. Main
    /// thread only.
    /// </summary>
    /// <example><code>AlleyTuning numbers = alleyTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Alley Tuning")]
    public sealed class AlleyTuningAsset : TuningAsset<AlleyTuning>
    {
        // The sliders are wider than the safe ranges, so the check can warn.
        [SerializeField, Range(0f, 60f), Tooltip("The shortest empty road between two riders. Seconds of the game.")]
        private float _gapMin = 9f;

        [SerializeField, Range(0f, 120f), Tooltip("The longest empty road between two riders. Seconds of the game.")]
        private float _gapMax = 20f;

        [SerializeField, Range(0.1f, 8f), Tooltip("The bicycle with flowers. Metres per second.")]
        private float _flowerSpeed = 1.9f;

        [SerializeField, Range(0.1f, 8f), Tooltip("The motorbike with crates. Metres per second.")]
        private float _crateSpeed = 3.4f;

        [SerializeField, Range(0.1f, 8f), Tooltip("The cyclo. Metres per second.")]
        private float _cycloSpeed = 1.6f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => AlleyTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override AlleyTuning Read() => new AlleyTuning(_gapMin, _gapMax, _flowerSpeed, _crateSpeed, _cycloSpeed);
    }
}
