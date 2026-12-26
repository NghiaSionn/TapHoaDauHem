using System;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The money, the button that starts decorating and the "+N" that fly from a customer to the money. Nothing is on
    /// the screen before the game is loaded. Rules: design/gdd/camera-hud.md, H1 to H6; ADR-0012, sections 3 and 4.
    /// Main thread only.
    /// </summary>
    /// <example><code>hudView.LateTick(); // before the panel, which lets pictures fly to the button</code></example>
    public sealed class HudView : GameView
    {
        // design/gdd/camera-hud.md, UI Requirements. In dp and seconds.
        private const float ButtonSize = 64f;
        private const float ButtonMargin = 20f;
        private const float PanelGap = 16f;
        private const float HopTime = 0.2f;
        private const float ButtonHop = 0.2f;
        private const float ButtonPop = 0.05f;

        // Where a "+N" stands: over the head of the customer, never cut off by the edge of the screen. Metres and dp.
        private const float HeadHeight = 1.75f;
        private const float EdgeMargin = 36f;
        private const float PlusPopTime = 0.15f;
        private const float PlusEndSize = 0.6f;
        private const int MostShown = 9;

        // The red dot, in dp. It grows to a pill for "9+".
        private const float DotHeight = 22f;
        private const float DotWidth = 24f;
        private const float WideDotWidth = 32f;

        [SerializeField, Tooltip("The money pill, in the upper left corner.")]
        private RectTransform _pill;

        [SerializeField, Tooltip("The number in the money pill.")]
        private TMP_Text _money;

        [SerializeField, Tooltip("Starts decorating.")]
        private Button _decorate;

        [SerializeField, Tooltip("Holds the picture of the button. Hops when a piece arrives.")]
        private RectTransform _decorateBody;

        [SerializeField, Tooltip("The red dot on the button.")]
        private GameObject _dot;

        [SerializeField, Tooltip("The number in the red dot.")]
        private TMP_Text _dotCount;

        [SerializeField, Tooltip("The coin in the money pill. The +N fly to it.")]
        private RectTransform _coin;

        [SerializeField, Tooltip("One text for each +N that can be on the screen at the same time.")]
        private TMP_Text[] _plusTexts = Array.Empty<TMP_Text>();

        [SerializeField, Tooltip("The short line at the top.")]
        private NoticeView _notice;

        // Pink like the hearts, so a tip looks different from a sale.
        private static readonly Color TipColor = new Color32(0xFF, 0x8F, 0xC8, 0xFF);

        private readonly char[] _letters = new char[16];
        private readonly int[] _plusShown = new int[MoneyDisplay.MostActive];
        private readonly NVector2[] _plusStarts = new NVector2[MoneyDisplay.MostActive];

        private IWallet _wallet;
        private ICheckout _checkout;
        private ISaveService _saveService;
        private ICameraView _camera;
        private MoneyDisplay _display;
        private NoticeQueue _notices;
        private ITuned<HudTuning> _hudTuning;
        private IShopLayoutRead _layout;
        private IDecorateMode _mode;
        private ComputerPanel _panel;
        private IScreenMetrics _screen;
        private IRealTime _time;
        private ITuned<DecorateTuning> _tuning;
        private ITuned<PanelTuning> _panelTuning;
        private ICommandRunner _commands;
        private Color _plusColor;
        private int _shownMoney = -1;
        private int _shownCount = -1;
        private bool _isLoaded;
        private float _reveal;
        private float _buttonAmount = 1f;
        private float _besidePanel;
        private TimedMotion _buttonMotion;
        private float _buttonHop;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _pill != null && _money != null && _decorate != null && _decorateBody != null
            && _dot != null && _dotCount != null && _coin != null && _plusTexts.Length == MoneyDisplay.MostActive
            && Array.TrueForAll(_plusTexts, text => text != null) && _notice != null && _notice.HasAllParts;

        /// <summary>From now on some lines at the top of the screen have a picture.</summary>
        /// <param name="pictureOf">The picture of a line, or null for words only.</param>
        /// <example><code>hud.PictureNotices(id => id == NoticeId.CrazeBegan ? noodle : null);</code></example>
        public void PictureNotices(Func<NoticeId, Sprite> pictureOf) => _notice.PictureOf = pictureOf;

        /// <summary>The middle of the decorate button, in pixels. It moves with the computer panel.</summary>
        public NVector2 ButtonPixels { get; private set; }

        /// <summary>Returns false while the button is hidden or only partly there.</summary>
        /// <param name="pixels">The middle of the button.</param>
        /// <param name="radius">Half its width, in dp.</param>
        /// <example><code>bool isThere = hud.TryGetDecorateButton(out NVector2 pixels, out float radius);</code></example>
        public bool TryGetDecorateButton(out NVector2 pixels, out float radius)
        {
            pixels = ButtonPixels;
            radius = ButtonSize / 2f;
            return !_mode.IsActive && _buttonAmount >= 1f && _reveal >= 1f;
        }

        /// <summary>The money pill, in pixels.</summary>
        public ScreenRect MoneyPixels
        {
            get
            {
                NVector2 min = new NVector2(_pill.position.x, _pill.position.y);
                Rect rect = _pill.rect;
                float dp = _screen.PixelsPerDp;
                return new ScreenRect(
                    min + new NVector2(rect.xMin, rect.yMin) * dp, min + new NVector2(rect.xMax, rect.yMax) * dp);
            }
        }

        /// <summary>Connects the view. It stays empty until <see cref="ISaveService.Loaded"/>.</summary>
        public void Bind(
            IWallet wallet, ICheckout checkout, ISaveService saveService, ICameraView camera, MoneyDisplay display,
            NoticeQueue notices, IShopLayoutRead layout, IDecorateMode mode, ComputerPanel panel, IScreenMetrics screen,
            IRealTime time, ITuned<HudTuning> hudTuning, ITuned<DecorateTuning> tuning,
            ITuned<PanelTuning> panelTuning, ICommandRunner commands)
        {
            _wallet = wallet;
            _checkout = checkout;
            _saveService = saveService;
            _camera = camera;
            _display = display;
            _notices = notices;
            _layout = layout;
            _mode = mode;
            _panel = panel;
            _screen = screen;
            _time = time;
            _hudTuning = hudTuning;
            _tuning = tuning;
            _panelTuning = panelTuning;
            _commands = commands;
            _notice.Bind(notices, screen, hudTuning, commands);
            _plusColor = _plusTexts[0].color;
            _decorate.onClick.AddListener(OnDecorate);
            _panel.DecorReachedButton += OnDecorArrived;
            _checkout.Paid += OnPaid;
            _saveService.Loaded += OnLoaded;
        }

        /// <summary>Raised when the player presses the decorate button, for its sound.</summary>
        public event System.Action DecoratePressed;

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_panel == null) return;

            _notice.Unbind();
            _decorate.onClick.RemoveListener(OnDecorate);
            _panel.DecorReachedButton -= OnDecorArrived;
            _checkout.Paid -= OnPaid;
            _saveService.Loaded -= OnLoaded;
            _panel = null;
        }

        /// <summary>Draws the screen. Call it once per frame.</summary>
        public void LateTick()
        {
            if (_isLoaded) _reveal = MoveTowards(_reveal, 1f, _hudTuning.Value.RevealTime);

            DrawMoney();
            for (int i = 0; i < _plusTexts.Length; i++) DrawPlus(i);
            DrawButton();
            DrawDot();
            _notice.LateTick(_reveal >= 1f && _panel.State == PanelState.Closed, _time.RealTime);
        }

        private float MoveTowards(float value, float target, float time) =>
            Mathf.MoveTowards(value, target, time <= 0f ? 1f : _time.RealDelta / time);

        private void DrawMoney()
        {
            double now = _time.RealTime;
            _display.Tick(_wallet.Balance, now);
            if (_display.Shown != _shownMoney)
            {
                _shownMoney = _display.Shown;
                _money.SetCharArray(_letters, 0, MoneyFormat.Write(_shownMoney, _letters, 0));
            }

            HudTuning tuning = _hudTuning.Value;
            float hop = tuning.PillBounce * UiParts.Hop(new TimedMotion(_display.BouncedAt, HopTime).Progress(now))
                - tuning.PillShrink * UiParts.Hop(new TimedMotion(_display.ShrankAt, HopTime).Progress(now));
            UiParts.Show(_pill.gameObject, _reveal > 0f);
            UiParts.Scale(_pill, Ease.OutBack(_reveal) * (1f + hop));
        }

        // The numbers of the "+N" go up by one, so those on the screen never share a text.
        private void DrawPlus(int slot)
        {
            TMP_Text text = _plusTexts[slot];
            for (int i = 0; i < _display.Active.Count && i < _plusTexts.Length; i++)
            {
                PlusN plus = _display.Active[i];
                if (plus.Number % _plusTexts.Length != slot || plus.Stage == PlusStage.Waiting) continue;

                WritePlus(text, slot, plus);
                PlacePlus(text.rectTransform, slot, plus);
                UiParts.Show(text.gameObject, _reveal > 0f);
                return;
            }

            UiParts.Show(text.gameObject, false);
        }

        private void WritePlus(TMP_Text text, int slot, in PlusN plus)
        {
            if (_plusShown[slot] == plus.Number) return;

            _plusShown[slot] = plus.Number;
            _plusStarts[slot] = Inside(_camera.FloorToScreen(plus.Place, HeadHeight));
            _letters[0] = '+';
            text.SetCharArray(_letters, 0, 1 + MoneyFormat.Write(plus.Total, _letters, 1));
            text.color = plus.IsTip ? TipColor : _plusColor;
        }

        private void PlacePlus(RectTransform part, int slot, in PlusN plus)
        {
            HudTuning tuning = _hudTuning.Value;
            double now = _time.RealTime;
            if (plus.Stage == PlusStage.Standing)
            {
                _plusStarts[slot] = Inside(_camera.FloorToScreen(plus.Place, HeadHeight));
                UiParts.MoveTo(part, _plusStarts[slot]);
                UiParts.Scale(part, Ease.OutBack(new TimedMotion(plus.Since, PlusPopTime).Progress(now)));
                return;
            }

            float progress = new TimedMotion(plus.Since, tuning.FlyTime).Progress(now);
            var coin = new NVector2(_coin.position.x, _coin.position.y);
            float lift = tuning.ArcLift * _screen.SizePixels.Y;
            UiParts.MoveTo(part, PlusPath.Place(_plusStarts[slot], coin, lift, progress));
            UiParts.Scale(part, Mathf.Lerp(1f, PlusEndSize, progress * progress));
        }

        private NVector2 Inside(NVector2 pixels)
        {
            ScreenRect safe = _screen.SafeAreaPixels;
            var margin = new NVector2(EdgeMargin * _screen.PixelsPerDp);
            return NVector2.Min(NVector2.Max(pixels, safe.Min + margin), safe.Max - margin);
        }

        private void DrawButton()
        {
            _buttonAmount = MoveTowards(_buttonAmount, _mode.IsActive ? 0f : 1f, _tuning.Value.UiTime);
            float size = Mathf.Min(Ease.Smooth(_buttonAmount), Ease.OutBack(_reveal));
            UiParts.Show(_decorate.gameObject, size > 0f);
            _decorate.interactable = !_mode.IsActive;

            bool isBeside = _panel.State == PanelState.Opening || _panel.State == PanelState.Open;
            _besidePanel = MoveTowards(_besidePanel, isBeside ? 1f : 0f, _hudTuning.Value.ButtonMoveTime);

            float dp = _screen.PixelsPerDp;
            ScreenRect safe = _screen.SafeAreaPixels;
            float panelWidth = (safe.Max.X - safe.Min.X) * _panelTuning.Value.WidthShare;
            float corner = safe.Max.X - (ButtonMargin + ButtonSize / 2f) * dp;
            float besidePanel = safe.Max.X - panelWidth - (PanelGap + ButtonSize / 2f) * dp;
            ButtonPixels = new NVector2(
                Mathf.Lerp(corner, besidePanel, Ease.Smooth(_besidePanel)),
                safe.Min.Y + (ButtonMargin + ButtonSize / 2f) * dp);
            UiParts.MoveTo((RectTransform)_decorate.transform, ButtonPixels);
            UiParts.Scale(
                _decorateBody,
                size * (1f + _buttonHop * UiParts.Hop(_buttonMotion.Progress(_time.RealTime))));
        }

        // A piece that is still flying has not arrived.
        private void DrawDot()
        {
            int count = Mathf.Max(_layout.Tray.Count - _panel.Flights.Count, 0);
            if (count == _shownCount) return;

            _shownCount = count;
            UiParts.Show(_dot, count > 0);
            ((RectTransform)_dot.transform).sizeDelta =
                new Vector2(count > MostShown ? WideDotWidth : DotWidth, DotHeight);
            if (count > MostShown) _dotCount.SetText("9+");
            else _dotCount.SetText("{0}", count);
        }

        private void OnPaid(PaidInfo paid)
        {
            _display.Add(paid.Total, paid.Added, paid.Position);
            if (paid.Tip > 0) _display.Add(paid.Tip, paid.Tip, paid.Position, isTip: true);
        }

        private void OnLoaded()
        {
            _isLoaded = true;
            _display.Reset(_wallet.Balance);
            if (_saveService.Outcome == LoadOutcome.BothFilesBroken) _notices.Show(NoticeId.SaveBroken);
            if (_saveService.Outcome == LoadOutcome.NewerVersion) _notices.Show(NoticeId.SaveFromNewerVersion);
        }

        private void OnDecorate()
        {
            Hop(ButtonPop);
            DecoratePressed?.Invoke();
            _commands.Run(() => _mode.TryEnter());
        }

        private void OnDecorArrived(string decorId) => Hop(ButtonHop);

        private void Hop(float size)
        {
            _buttonHop = size;
            _buttonMotion = new TimedMotion(_time.RealTime, HopTime);
        }
    }
}
