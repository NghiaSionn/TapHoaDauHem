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
    /// The money and the button that starts decorating, with the number of pieces that wait in the tray. Rules:
    /// design/gdd/camera-hud.md, H2 and UI Requirements. Main thread only.
    /// </summary>
    /// <example><code>hudView.LateTick(); // before the panel, which lets pictures fly to the button</code></example>
    public sealed class HudView : GameView
    {
        // design/gdd/camera-hud.md, UI Requirements. In dp and seconds.
        private const float ButtonSize = 64f;
        private const float ButtonMargin = 20f;
        private const float PanelGap = 16f;
        private const float HopTime = 0.2f;
        private const float MoneyHop = 0.12f;
        private const float MoneyDip = 0.06f;
        private const float ButtonHop = 0.2f;
        private const int MostShown = 9;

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

        private readonly char[] _letters = new char[16];

        private IWallet _wallet;
        private IShopLayoutRead _layout;
        private IDecorateMode _mode;
        private ComputerPanel _panel;
        private IScreenMetrics _screen;
        private IRealTime _time;
        private ITuned<DecorateTuning> _tuning;
        private ITuned<PanelTuning> _panelTuning;
        private ICommandRunner _commands;
        private int _shownMoney = -1;
        private int _shownCount = -1;
        private float _buttonAmount = 1f;
        private float _moneyHop;
        private TimedMotion _moneyMotion;
        private TimedMotion _buttonMotion;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _pill != null && _money != null && _decorate != null && _decorateBody != null
            && _dot != null && _dotCount != null;

        /// <summary>The middle of the decorate button, in pixels. It moves with the computer panel.</summary>
        public NVector2 ButtonPixels { get; private set; }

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

        /// <summary>Connects the view.</summary>
        public void Bind(
            IWallet wallet, IShopLayoutRead layout, IDecorateMode mode, ComputerPanel panel, IScreenMetrics screen,
            IRealTime time, ITuned<DecorateTuning> tuning, ITuned<PanelTuning> panelTuning, ICommandRunner commands)
        {
            _wallet = wallet;
            _layout = layout;
            _mode = mode;
            _panel = panel;
            _screen = screen;
            _time = time;
            _tuning = tuning;
            _panelTuning = panelTuning;
            _commands = commands;
            _decorate.onClick.AddListener(OnDecorate);
            _panel.DecorReachedButton += OnDecorArrived;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_panel == null) return;

            _decorate.onClick.RemoveListener(OnDecorate);
            _panel.DecorReachedButton -= OnDecorArrived;
            _panel = null;
        }

        /// <summary>Draws the screen. Call it once per frame.</summary>
        public void LateTick()
        {
            DrawMoney();
            DrawButton();
            DrawDot();
        }

        private void DrawMoney()
        {
            int balance = _wallet.Balance;
            if (balance != _shownMoney)
            {
                _moneyHop = _shownMoney < 0 ? 0f : balance > _shownMoney ? MoneyHop : -MoneyDip;
                _moneyMotion = new TimedMotion(_time.RealTime, HopTime);
                _shownMoney = balance;
                _money.SetCharArray(_letters, 0, MoneyFormat.Write(balance, _letters, 0));
            }

            UiParts.Scale(_pill, 1f + _moneyHop * UiParts.Hop(_moneyMotion.Progress(_time.RealTime)));
        }

        private void DrawButton()
        {
            float uiTime = _tuning.Value.UiTime;
            float step = uiTime <= 0f ? 1f : _time.RealDelta / uiTime;
            _buttonAmount = Mathf.MoveTowards(_buttonAmount, _mode.IsActive ? 0f : 1f, step);
            UiParts.Show(_decorate.gameObject, _buttonAmount > 0f);
            _decorate.interactable = !_mode.IsActive;

            float dp = _screen.PixelsPerDp;
            ScreenRect safe = _screen.SafeAreaPixels;
            float panelWidth = (safe.Max.X - safe.Min.X) * _panelTuning.Value.WidthShare;
            float corner = safe.Max.X - (ButtonMargin + ButtonSize / 2f) * dp;
            float besidePanel = safe.Max.X - panelWidth - (PanelGap + ButtonSize / 2f) * dp;
            ButtonPixels = new NVector2(
                Mathf.Lerp(corner, besidePanel, Ease.Smooth(_panel.OpenAmount)),
                safe.Min.Y + (ButtonMargin + ButtonSize / 2f) * dp);
            UiParts.MoveTo((RectTransform)_decorate.transform, ButtonPixels);
            UiParts.Scale(
                _decorateBody,
                Ease.Smooth(_buttonAmount) * (1f + ButtonHop * UiParts.Hop(_buttonMotion.Progress(_time.RealTime))));
        }

        // A piece that is still flying has not arrived.
        private void DrawDot()
        {
            int count = Mathf.Max(_layout.Tray.Count - _panel.Flights.Count, 0);
            if (count == _shownCount) return;

            _shownCount = count;
            UiParts.Show(_dot, count > 0);
            if (count > MostShown) _dotCount.SetText("9+");
            else _dotCount.SetText("{0}", count);
        }

        private void OnDecorate() => _commands.Run(() => _mode.TryEnter());

        private void OnDecorArrived(string decorId) => _buttonMotion = new TimedMotion(_time.RealTime, HopTime);
    }
}
