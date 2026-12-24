using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the computer panel, edited in the Inspector. Rules: design/gdd/computer-panel.md, Tuning
    /// Knobs. Main thread only.
    /// </summary>
    /// <example><code>PanelTuning numbers = panelTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Panel Tuning")]
    public sealed class PanelTuningAsset : TuningAsset<PanelTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(0.3f, 1f), Tooltip("Part of the safe area that the panel takes. 0.6 is 60%.")]
        private float _widthShare = 0.6f;

        [SerializeField, Range(48f, 200f), Tooltip("Width of a cell. dp.")]
        private float _tileWidth = 104f;

        [SerializeField, Range(48f, 200f), Tooltip("Height of a cell. dp.")]
        private float _tileHeight = 112f;

        [SerializeField, Range(0f, 2f), Tooltip("A cell of decor ignores touches after it was bought. Seconds.")]
        private float _buyCooldown = 0.4f;

        [SerializeField, Range(0f, 1f), Tooltip("The panel opens. Seconds.")]
        private float _openTime = 0.2f;

        [SerializeField, Range(0f, 1f), Tooltip("The panel closes. Seconds.")]
        private float _closeTime = 0.15f;

        [SerializeField, Range(0f, 2f), Tooltip("A bought piece flies to the decorate button. Seconds.")]
        private float _flightTime = 0.45f;

        [SerializeField, Range(0f, 1f), Tooltip("A refused cell shakes. Seconds.")]
        private float _shakeTime = 0.25f;

        [SerializeField, Range(0f, 1f), Tooltip("Opacity of the picture of a cell that cannot be bought.")]
        private float _dimmedAlpha = 0.45f;

        [SerializeField, Range(0f, 1f), Tooltip("Opacity of the dark sheet behind the panel.")]
        private float _backAlpha = 0.4f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => PanelTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override PanelTuning Read() => new PanelTuning(
            _widthShare, _tileWidth, _tileHeight, _buyCooldown, _openTime, _closeTime, _flightTime, _shakeTime,
            _dimmedAlpha, _backAlpha);
    }
}
