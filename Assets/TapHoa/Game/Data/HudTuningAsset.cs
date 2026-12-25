using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the HUD, for the designer. Values and safe ranges: design/gdd/camera-hud.md, Tuning Knobs.
    /// </summary>
    /// <example><code>HudTuning numbers = hudTuning.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Hud Tuning")]
    public sealed class HudTuningAsset : TuningAsset<HudTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(0f, 2f), Tooltip("The money counts up. Seconds.")]
        private float _countTime = 0.4f;

        [SerializeField, Range(0f, 2f), Tooltip("A \"+N\" stands over the customer. Seconds.")]
        private float _standTime = 0.3f;

        [SerializeField, Range(0f, 2f), Tooltip("A \"+N\" flies to the money. Seconds.")]
        private float _flyTime = 0.5f;

        [SerializeField, Range(0f, 1f), Tooltip("Shortest time between two \"+N\". Seconds.")]
        private float _plusGap = 0.1f;

        [SerializeField, Range(0f, 1f)]
        [Tooltip("How far the way of a \"+N\" bends up. 0.2 is 20% of the screen height.")]
        private float _arcLift = 0.2f;

        [SerializeField, Range(0f, 0.5f), Tooltip("The money pill grows when money arrives. 0.12 is 12%.")]
        private float _pillBounce = 0.12f;

        [SerializeField, Range(0f, 0.5f), Tooltip("The money pill shrinks when money is spent. 0.05 is 5%.")]
        private float _pillShrink = 0.05f;

        [SerializeField, Range(0f, 1f), Tooltip("The decorate button moves out of the way of the panel. Seconds.")]
        private float _buttonMoveTime = 0.2f;

        [SerializeField, Range(0f, 1f), Tooltip("The HUD and a notice pop up. Seconds.")]
        private float _revealTime = 0.2f;

        [SerializeField, Range(1f, 20f), Tooltip("A notice stays on the screen. Seconds.")]
        private float _noticeTime = 6f;

        [SerializeField, Range(0.3f, 1f), Tooltip("Widest notice. 0.7 is 70% of the screen.")]
        private float _noticeWidth = 0.7f;

        [SerializeField, Range(1f, 2f), Tooltip("The big interface is this many times as big.")]
        private float _bigUiFactor = 1.3f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => HudTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override HudTuning Read() => new HudTuning(
            _countTime, _standTime, _flyTime, _plusGap, _arcLift, _pillBounce, _pillShrink, _buttonMoveTime,
            _revealTime, _noticeTime, _noticeWidth, _bigUiFactor);
    }
}
