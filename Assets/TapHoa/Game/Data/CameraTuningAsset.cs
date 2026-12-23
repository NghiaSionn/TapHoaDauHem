using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the camera, edited in the Inspector. Rules: design/gdd/camera-hud.md, Tuning Knobs. Main thread
    /// only.
    /// </summary>
    /// <example><code>CameraTuning numbers = cameraTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Camera Tuning")]
    public sealed class CameraTuningAsset : TuningAsset<CameraTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [Header("Playing")]
        [SerializeField, Range(30f, 80f), Tooltip("How far the camera looks down. Degrees.")]
        private float _pitch = 50f;

        [SerializeField, Range(1f, 20f), Tooltip("Height above the floor. Metres. Change it together with Back.")]
        private float _height = 6.6f;

        [SerializeField, Range(0.5f, 20f), Tooltip("How far it stands back from the shopkeeper. Metres.")]
        private float _back = 5.4f;

        [SerializeField, Range(30f, 65f), Tooltip("Vertical field of view on a 16:9 screen. Degrees.")]
        private float _baseFov = 60f;

        [SerializeField, Range(0.5f, 30f), Tooltip("How fast it catches up. Per second.")]
        private float _followRate = 5f;

        [Header("Decorating")]
        [SerializeField, Range(50f, 80f), Tooltip("How far the camera looks down. Degrees.")]
        private float _decorPitch = 64f;

        [SerializeField, Range(0f, 0.2f), Tooltip("Free strip around the map. 0.04 is 4% of the screen.")]
        private float _decorFitMargin = 0.04f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => CameraTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override CameraTuning Read() => new CameraTuning(
            _pitch, _height, _back, _baseFov, _followRate, _decorPitch, _decorFitMargin);
    }
}
