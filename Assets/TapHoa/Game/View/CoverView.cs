using TapHoa.Game.Data;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The sheet over the whole screen while the shop is built again. Rules: design/gdd/shop-tier.md, core rule 4. Main
    /// thread only.
    /// </summary>
    /// <example><code>
    /// coverView.Bind(tierShop);
    /// coverView.LateTick(); // once per frame, after every other screen
    /// </code></example>
    public sealed class CoverView : GameView
    {
        [SerializeField, Tooltip("Over every other screen. Off while there is nothing to cover.")]
        private Canvas _canvas;

        [SerializeField, Tooltip("On the canvas. Fades the sheet and its words.")]
        private CanvasGroup _group;

        [SerializeField, Tooltip("What is going on.")]
        private TMP_Text _words;

        [SerializeField, Tooltip("Every text of the game.")]
        private UiTextAsset _texts;

        private TierShop _tiers;
        private float _shown = -1f;

        /// <summary>True when the scene sets everything. The scene check asks.</summary>
        public bool HasAllParts => _canvas != null && _group != null && _words != null && _texts != null;

        /// <summary>Connects the view.</summary>
        /// <param name="tiers">Says how much is covered.</param>
        public void Bind(TierShop tiers)
        {
            _tiers = tiers;
            _words.text = _texts.Get(UiTextId.TierWork);
            LateTick();
        }

        /// <inheritdoc/>
        public override void Unbind() => _tiers = null;

        /// <summary>Draws the sheet. Call it once per frame.</summary>
        public void LateTick()
        {
            float amount = _tiers.CoverAmount;
            if (amount == _shown) return;

            _shown = amount;
            _canvas.enabled = amount > 0f;
            _group.alpha = Ease.Smooth(amount);

            // While it is there no finger reaches the shop.
            _group.blocksRaycasts = amount > 0f;
        }
    }
}
