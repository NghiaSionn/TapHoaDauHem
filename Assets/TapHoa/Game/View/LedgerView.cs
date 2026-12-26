using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The money book: for each of the newest days a bar of what came in and a bar of what was spent, and the sums of
    /// today. A tap on the money opens it. Rules: design/gdd/money-ledger.md. Main thread only.
    /// </summary>
    /// <example><code>ledgerView.LateTick(); // once per frame</code></example>
    public sealed class LedgerView : GameView
    {
        // Seconds, dp and parts of the size.
        private const float PopTime = 0.2f;
        private const float GrowTime = 0.45f;
        private const float SmallestScale = 0.9f;
        private const float BackAlpha = 0.6f;
        private const float LeastBar = 3f;
        private const int SumCount = 3;

        [SerializeField, Tooltip("Over the shop. Off when there is nothing to see.")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Off when nothing here can be touched.")]
        private GraphicRaycaster _raycaster;

        [SerializeField, Tooltip("The money at the top. Opens the book.")]
        private Button _open;

        [SerializeField, Tooltip("The dark sheet. A tap closes the book.")]
        private Button _back;

        [SerializeField, Tooltip("Closes the book.")]
        private Button _close;

        [SerializeField, Tooltip("The page.")]
        private RectTransform _card;

        [SerializeField, Tooltip("The highest a bar can be, in dp.")]
        private float _barHeight = 150f;

        [SerializeField, Tooltip("What came in, one bar for each day, today first. They stand on their lower edge.")]
        private RectTransform[] _earned = Array.Empty<RectTransform>();

        [SerializeField, Tooltip("What the goods cost, in the same order.")]
        private RectTransform[] _goods = Array.Empty<RectTransform>();

        [SerializeField, Tooltip("What everything else cost. It stands on the bar of the goods.")]
        private RectTransform[] _things = Array.Empty<RectTransform>();

        [SerializeField, Tooltip("Today: what came in, the goods, everything else.")]
        private TMP_Text[] _sums = Array.Empty<TMP_Text>();

        // Room for the longest amount.
        private readonly char[] _letters = new char[16];

        private LedgerScreen _screen;
        private MoneyLedger _ledger;
        private IRealTime _time;
        private IUiComfort _comfort;
        private ICommandRunner _commands;
        private TimedMotion _pop;
        private TimedMotion _grow;
        private bool _wasOpen;
        private bool _isStale;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _canvas != null && _raycaster != null && _open != null && _back != null
            && _close != null && _card != null && IsFull(_earned, MoneyLedger.DayCount)
            && IsFull(_goods, MoneyLedger.DayCount) && IsFull(_things, MoneyLedger.DayCount) && IsFull(_sums, SumCount);

        /// <summary>Connects the book.</summary>
        public void Bind(
            LedgerScreen screen, MoneyLedger ledger, IRealTime time, IUiComfort comfort, ICommandRunner commands)
        {
            _screen = screen;
            _ledger = ledger;
            _time = time;
            _comfort = comfort;
            _commands = commands;
            _canvas.enabled = _raycaster.enabled = false;
            _open.onClick.AddListener(OnOpen);
            _back.onClick.AddListener(OnClose);
            _close.onClick.AddListener(OnClose);
            _ledger.Changed += OnChanged;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_screen == null) return;

            _open.onClick.RemoveListener(OnOpen);
            _back.onClick.RemoveListener(OnClose);
            _close.onClick.RemoveListener(OnClose);
            _ledger.Changed -= OnChanged;
            _screen = null;
        }

        /// <summary>Call once per frame. Costs nothing while the book is closed.</summary>
        public void LateTick()
        {
            bool isOpen = _screen.IsOpen;
            if (_canvas.enabled != isOpen) _canvas.enabled = _raycaster.enabled = isOpen;
            double now = _time.RealTime;
            if (isOpen && !_wasOpen)
            {
                _pop = new TimedMotion(now, _comfort.IsCalm ? 0f : PopTime);
                _grow = new TimedMotion(now, _comfort.IsCalm ? 0f : GrowTime);
                _isStale = true;
            }

            _wasOpen = isOpen;
            if (!isOpen) return;

            float shown = _pop.Progress(now);
            UiParts.Scale(_card, Mathf.LerpUnclamped(SmallestScale, 1f, Ease.OutBack(shown)));
            Color dark = _back.image.color;
            dark.a = BackAlpha * shown;
            if (_back.image.color != dark) _back.image.color = dark;

            float grown = _grow.Progress(now);
            if (!_isStale && grown >= 1f) return;

            if (_isStale) WriteSums();
            DrawBars(Ease.Smooth(grown));
            _isStale = grown < 1f;
        }

        private void DrawBars(float grown)
        {
            int most = 1;
            for (int i = 0; i < MoneyLedger.DayCount; i++)
            {
                LedgerDay day = _ledger.DayAgo(i);
                most = Math.Max(most, Math.Max(day.Earned, day.Goods + day.Things));
            }

            for (int i = 0; i < MoneyLedger.DayCount; i++)
            {
                LedgerDay day = _ledger.DayAgo(i);
                float scale = _barHeight * grown / most;
                float goods = Raise(_goods[i], day.Goods, scale);
                Raise(_earned[i], day.Earned, scale);
                Raise(_things[i], day.Things, scale);
                _things[i].anchoredPosition = new Vector2(_goods[i].anchoredPosition.x, _goods[i].anchoredPosition.y + goods);
            }
        }

        private static float Raise(RectTransform bar, int money, float scale)
        {
            float height = money == 0 ? 0f : Mathf.Max(LeastBar, money * scale);
            bar.sizeDelta = new Vector2(bar.sizeDelta.x, height);
            return height;
        }

        private void WriteSums()
        {
            LedgerDay today = _ledger.DayAgo(0);
            Write(_sums[0], today.Earned);
            Write(_sums[1], today.Goods);
            Write(_sums[2], today.Things);
        }

        private void Write(TMP_Text text, int money) =>
            text.SetCharArray(_letters, 0, MoneyFormat.Write(money, _letters, 0));

        private static bool IsFull<T>(T[] parts, int count) where T : Component =>
            parts.Length == count && Array.TrueForAll(parts, part => part != null);

        private void OnChanged() => _isStale = true;

        private void OnOpen() => _commands.Run(_screen.Open);

        private void OnClose() => _commands.Run(_screen.Close);
    }
}
