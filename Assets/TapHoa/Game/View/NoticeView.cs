using System;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The short line at the top of the screen. A tap takes it away. <see cref="HudView"/> owns it and connects it.
    /// Rules: design/gdd/camera-hud.md, H5; ADR-0012, section 4. Main thread only.
    /// </summary>
    /// <example><code>_notice.LateTick(isHudUp, time.RealTime);</code></example>
    public sealed class NoticeView : MonoBehaviour
    {
        // In dp. At the top edge, between the level and the corner of the photo, where only roofs are behind it.
        private const float TopMargin = 14f;
        private const float LeftOfIt = 232f;
        private const float RightOfIt = 144f;
        private const float SidePadding = 20f;
        private const float EndPadding = 10f;
        private const float LeastHeight = 48f;
        private const float PictureSize = 40f;

        [SerializeField, Tooltip("The pill behind the words. Takes the tap.")]
        private Button _pill;

        [SerializeField, Tooltip("The words.")]
        private TMP_Text _words;

        [SerializeField, Tooltip("Every text of the game.")]
        private UiTextAsset _texts;

        [SerializeField, Tooltip("Before the words, for a few lines only.")]
        private Image _picture;

        private NoticeQueue _notices;
        private IScreenMetrics _screen;
        private ITuned<HudTuning> _tuning;
        private ICommandRunner _commands;
        private double _drawnAt = double.NegativeInfinity;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _pill != null && _words != null && _texts != null && _picture != null;

        /// <summary>The picture of a line, or null for words only.</summary>
        public Func<NoticeId, Sprite> PictureOf { get; set; }

        /// <summary>Connects the view.</summary>
        public void Bind(
            NoticeQueue notices, IScreenMetrics screen, ITuned<HudTuning> tuning, ICommandRunner commands)
        {
            _notices = notices;
            _screen = screen;
            _tuning = tuning;
            _commands = commands;
            _pill.onClick.AddListener(OnTap);
            UiParts.Show(_pill.gameObject, false);
        }

        /// <summary>Lets go of everything.</summary>
        public void Unbind() => _pill.onClick.RemoveListener(OnTap);

        /// <summary>Moves the queue on and draws its line. Call it once per frame.</summary>
        /// <param name="canShow">False while something covers the place or the HUD is not there yet.</param>
        /// <param name="realTime">The real time.</param>
        public void LateTick(bool canShow, double realTime)
        {
            _notices.Tick(canShow, realTime);
            bool isShown = _notices.TryGetCurrent(out NoticeId id, out double shownAt);
            UiParts.Show(_pill.gameObject, isShown);
            if (!isShown) return;

            if (shownAt != _drawnAt)
            {
                _drawnAt = shownAt;
                Write(_texts.Get(TextOf(id)), PictureOf?.Invoke(id));
            }

            float progress = new TimedMotion(shownAt, _tuning.Value.RevealTime).Progress(realTime);
            UiParts.Scale(_pill.transform, Ease.OutBack(progress));
        }

        private static UiTextId TextOf(NoticeId id) => id switch
        {
            NoticeId.SaveBroken => UiTextId.SaveBroken,
            NoticeId.SaveFromNewerVersion => UiTextId.SaveFromNewerVersion,
            NoticeId.ShopGrew => UiTextId.ShopGrew,
            NoticeId.SoldWhileAway => UiTextId.SoldWhileAway,
            NoticeId.NewGoods => UiTextId.NewGoods,
            NoticeId.HelperCame => UiTextId.HelperCame,
            NoticeId.SomebodyKnocks => UiTextId.SomebodyKnocks,
            NoticeId.OldBox => UiTextId.OldBox,
            NoticeId.TicketEarned => UiTextId.TicketEarned,
            NoticeId.ShelvesWork => UiTextId.ShelvesWork,
            NoticeId.OrdersWork => UiTextId.OrdersWork,
            NoticeId.LitterBegins => UiTextId.LitterBegins,
            NoticeId.CleanerWorks => UiTextId.CleanerWorks,
            NoticeId.ThiefCame => UiTextId.ThiefCame,
            NoticeId.ThiefCaught => UiTextId.ThiefCaught,
            NoticeId.ThiefEscaped => UiTextId.ThiefEscaped,
            NoticeId.HelperGotBetter => UiTextId.HelperGotBetter,
            NoticeId.CupWon => UiTextId.CupWon,
            NoticeId.TetCame => UiTextId.TetCame,
            NoticeId.MidAutumnCame => UiTextId.MidAutumnCame,
            NoticeId.CrazeBegan => UiTextId.CrazeBegan,
            _ => UiTextId.ShopGrewStowed,
        };

        // One row when it fits, two when it does not.
        private void Write(string words, Sprite picture)
        {
            float side = picture == null ? 0f : PictureSize;
            UiParts.Show(_picture.gameObject, picture != null);
            if (picture != null) _picture.sprite = picture;
            ScreenRect safe = _screen.SafeAreaPixels;
            float wide = (safe.Max.X - safe.Min.X) / _screen.PixelsPerDp;
            float most = Mathf.Min(wide * _tuning.Value.NoticeWidth, wide - LeftOfIt - RightOfIt) - 2f * SidePadding - side;
            _words.text = words;
            _words.rectTransform.offsetMin = new Vector2(SidePadding + side, _words.rectTransform.offsetMin.y);
            Vector2 size = _words.GetPreferredValues(words, most, float.PositiveInfinity);
            var pill = (RectTransform)_pill.transform;
            pill.sizeDelta = new Vector2(
                Mathf.Min(Mathf.Ceil(size.x) + 1f, most) + 2f * SidePadding + side,
                Mathf.Max(Mathf.Ceil(size.y) + 2f * EndPadding, LeastHeight));
            pill.anchoredPosition = new Vector2((LeftOfIt - RightOfIt) / 2f, -TopMargin - pill.sizeDelta.y / 2f);
        }

        private void OnTap() => _commands.Run(_notices.Dismiss);
    }
}
