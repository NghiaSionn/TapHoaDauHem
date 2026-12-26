using TapHoa.Game.Data;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The sheet over the whole screen while the shop is built again or starts over. Rules: design/gdd/shop-tier.md, core
    /// rule 4, and design/gdd/settings.md, rule 6. Main thread only.
    /// </summary>
    /// <example><code>
    /// coverView.Bind(tierShop, settingsScreen);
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
        private SettingsScreen _settings;
        private ShelfMovers _movers;
        private float _shown = -1f;
        private UiTextId? _wordsShown;

        /// <summary>True when the scene sets everything. The scene check asks.</summary>
        public bool HasAllParts => _canvas != null && _group != null && _words != null && _texts != null;

        /// <summary>Connects the view.</summary>
        /// <param name="tiers">Says how much is covered while the shop grows.</param>
        /// <param name="settings">Says how much is covered while the shop starts over.</param>
        public void Bind(TierShop tiers, SettingsScreen settings, ShelfMovers movers = null)
        {
            _movers = movers;
            _tiers = tiers;
            _settings = settings;
            LateTick();
        }

        /// <inheritdoc/>
        public override void Unbind() => _tiers = null;

        /// <summary>Draws the sheet. Call it once per frame.</summary>
        public void LateTick()
        {
            bool isLeaving = _settings.Page == SettingsPage.Leaving;
            float moving = _movers?.CoverAmount ?? 0f;
            bool isMoving = !isLeaving && moving > _tiers.CoverAmount;
            float amount = isLeaving ? _settings.CoverAmount : isMoving ? moving : _tiers.CoverAmount;
            if (amount == _shown) return;

            UiTextId words = isLeaving ? UiTextId.StartOverWork : isMoving ? UiTextId.ShelfWork : UiTextId.TierWork;
            if (_wordsShown != words)
            {
                _wordsShown = words;
                _words.text = _texts.Get(words);
            }

            _shown = amount;
            _canvas.enabled = amount > 0f;
            _group.alpha = Ease.Smooth(amount);

            // While it is there no finger reaches the shop.
            _group.blocksRaycasts = amount > 0f;
        }
    }
}
