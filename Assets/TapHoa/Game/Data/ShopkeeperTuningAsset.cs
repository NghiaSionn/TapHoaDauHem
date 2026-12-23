using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the shopkeeper and the joystick, edited in the Inspector. Rules:
    /// design/gdd/shopkeeper-control.md, Tuning Knobs. Main thread only.
    /// </summary>
    /// <example><code>ShopkeeperTuning numbers = shopkeeperTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Shopkeeper Tuning")]
    public sealed class ShopkeeperTuningAsset : TuningAsset<ShopkeeperTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [Header("Joystick")]
        [SerializeField, Range(40f, 80f), Tooltip("How far the knob goes from the middle. dp.")]
        private float _stickRadius = 56f;

        [SerializeField, Range(0f, 32f), Tooltip("Strip at the bottom of the screen that takes no touch. dp.")]
        private float _edgeGuard = 16f;

        [SerializeField, Range(0.05f, 0.25f), Tooltip("Stands still up to this tilt. 0 to 1.")]
        private float _deadZone = 0.1f;

        [SerializeField, Range(0f, 1f), Tooltip("Top speed from this tilt on. 0 to 1, at least the dead zone + 0.1.")]
        private float _fullTilt = 0.5f;

        [Header("Walking")]
        [SerializeField, Range(2.5f, 5f), Tooltip("Top speed. Metres per second.")]
        private float _maxSpeed = 3.6f;

        [SerializeField, Range(0f, 0.3f), Tooltip("From standing to top speed. Seconds.")]
        private float _accelTime = 0.08f;

        [SerializeField, Range(0f, 0.3f), Tooltip("From top speed to standing. Seconds.")]
        private float _stopTime = 0.06f;

        [SerializeField, Range(360f, 1440f), Tooltip("How fast the shopkeeper turns. Degrees per second.")]
        private float _turnRate = 720f;

        [SerializeField, Range(0.05f, 0.4f), Tooltip("Radius on the floor. Metres. More than 0.35 is an error.")]
        private float _bodyRadius = 0.3f;

        [Header("Steps")]
        [SerializeField, Range(1.5f, 3f), Tooltip("At the slowest walk. Steps per second.")]
        private float _stepHzMin = 2.2f;

        [SerializeField, Range(2.5f, 4.5f), Tooltip("At top speed. Steps per second.")]
        private float _stepHzMax = 3.4f;

        [SerializeField, Range(0f, 0.5f), Tooltip("How much lower the body gets when it stops. 0.08 is 8%.")]
        private float _squashAmount = 0.08f;

        [SerializeField, Range(0f, 1f), Tooltip("How long that takes. Seconds.")]
        private float _squashTime = 0.15f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) =>
            ShopkeeperTuning.Check(ReadAsTyped(), name, problems);

        /// <inheritdoc/>
        public override ShopkeeperTuning Read() => ShopkeeperTuning.Repair(ReadAsTyped());

        private ShopkeeperTuning ReadAsTyped() => new ShopkeeperTuning(
            _maxSpeed, _stickRadius, _edgeGuard, _deadZone, _fullTilt, _accelTime, _stopTime, _turnRate, _stepHzMin,
            _stepHzMax, _bodyRadius, _squashAmount, _squashTime);
    }
}
