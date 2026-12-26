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
    /// The paint roller of the decorate screen, and the strip with floors, paints and the name that it opens over the
    /// tray. Rules: design/gdd/shop-look.md. Main thread only.
    /// </summary>
    /// <example><code>lookScreenView.LateTick(); // after the decorate screen</code></example>
    public sealed class LookScreenView : GameView
    {
        // Seconds, and dp.
        private const float ShowTime = 0.2f;
        private const float ShakeTime = 0.35f;
        private const float ShakeWidth = 6f;
        private const float PopTime = 0.25f;
        private const float StripHeight = 140f;

        [SerializeField, Tooltip("Over the decorate screen. Off outside the decorate mode.")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Opens and closes the strip.")]
        private Button _roller;

        [SerializeField, Tooltip("The strip. Its lower edge is the pivot.")]
        private RectTransform _strip;

        [SerializeField, Tooltip("Writes a new name.")]
        private Button _rename;

        [SerializeField, Tooltip("The name on that button.")]
        private TMP_Text _name;

        [SerializeField, Tooltip("One for each look, in the order of the tuning.")]
        private Cell[] _cells = Array.Empty<Cell>();

        private readonly char[] _letters = new char[16];

        private IShopLook _look;
        private ITuned<LookTuning> _tuning;
        private IDecorateMode _mode;
        private DecorScreenLayout _places;
        private IScreenMetrics _screen;
        private IWallet _wallet;
        private IRealTime _time;
        private ICommandRunner _commands;
        private TouchScreenKeyboard _keyboard;
        private bool _isOpen;
        private float _shown;
        private int _tapped = -1;
        private bool _isRefused;
        private bool _isStale;

        // Kept, for Unity may throw away the object behind .transform and .gameObject, and then asking allocates again.
        private RectTransform _rollerPlace;
        private GameObject _rollerObject;
        private GameObject _stripObject;
        private double _tappedAt;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _canvas != null && _roller != null && _strip != null && _rename != null
            && _name != null && _cells.Length > 0 && Array.TrueForAll(_cells, cell => cell.IsComplete);

        /// <summary>Connects the view.</summary>
        public void Bind(
            IShopLook look, ITuned<LookTuning> tuning, IDecorateMode mode, DecorScreenLayout places, IScreenMetrics screen,
            IWallet wallet, IRealTime time, ICommandRunner commands)
        {
            if (tuning.Value.Items.Count != _cells.Length)
            {
                throw new InvalidOperationException($"{_cells.Length} cells for {tuning.Value.Items.Count} looks");
            }

            _look = look;
            _tuning = tuning;
            _mode = mode;
            _places = places;
            _screen = screen;
            _wallet = wallet;
            _time = time;
            _commands = commands;
            _canvas.enabled = false;
            _roller.onClick.AddListener(OnRoller);
            _rename.onClick.AddListener(OnRename);
            for (int i = 0; i < _cells.Length; i++)
            {
                int index = i;
                _cells[i].Button.onClick.AddListener(() => OnCell(index));
            }

            _rollerPlace = (RectTransform)_roller.transform;
            _rollerObject = _roller.gameObject;
            _stripObject = _strip.gameObject;
            _look.Changed += OnLookChanged;
            _wallet.BalanceChanged += OnBalanceChanged;
            _isStale = true;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_look == null) return;

            _roller.onClick.RemoveListener(OnRoller);
            _rename.onClick.RemoveListener(OnRename);
            foreach (Cell cell in _cells) cell.Button.onClick.RemoveAllListeners();
            _look.Changed -= OnLookChanged;
            _wallet.BalanceChanged -= OnBalanceChanged;
            _look = null;
        }

        /// <summary>Call once per frame.</summary>
        public void LateTick()
        {
            bool isDecorating = _mode.IsActive;
            if (!isDecorating) _isOpen = false;
            _shown = Mathf.MoveTowards(_shown, _isOpen ? 1f : 0f, _time.RealDelta / ShowTime);
            bool isThere = isDecorating || _shown > 0f;
            if (_canvas.enabled != isThere) _canvas.enabled = isThere;
            if (!isThere) return;

            UiParts.Show(_rollerObject, isDecorating);
            _roller.interactable = !_mode.Preview.IsDragging;
            ScreenRect paint = _places.Paint;
            UiParts.MoveTo(_rollerPlace, (paint.Min + paint.Max) / 2f);
            UiParts.Show(_stripObject, _shown > 0f);
            if (_shown > 0f && _isStale) Draw();
            DrawStrip();
            DrawTap();
            ReadKeyboard();
        }

        // From under the screen, and as much higher as the system bar at the lower edge needs.
        private void DrawStrip()
        {
            var size = new Vector2(_strip.sizeDelta.x, StripHeight + _screen.SafeBottomPixels / _screen.PixelsPerDp);
            if (_strip.sizeDelta != size) _strip.sizeDelta = size;
            var place = new Vector2(_strip.anchoredPosition.x, (Ease.Smooth(_shown) - 1f) * size.y);
            if (_strip.anchoredPosition != place) _strip.anchoredPosition = place;
        }

        // A bought or chosen cell hops, one that costs too much shakes its head.
        private void DrawTap()
        {
            if (_tapped < 0) return;

            float progress = Mathf.Clamp01((float)(_time.RealTime - _tappedAt) / (_isRefused ? ShakeTime : PopTime));
            Transform picture = _cells[_tapped].Picture.transform;
            picture.localPosition = _isRefused
                ? new Vector3(UiParts.Shake(progress) * ShakeWidth, 0f, 0f) : Vector3.zero;
            UiParts.Scale(picture, _isRefused ? 1f : 1f + 0.15f * UiParts.Hop(progress));
            if (progress >= 1f) _tapped = -1;
        }

        private void Draw()
        {
            _isStale = false;
            _name.text = _look.Name;
            for (int i = 0; i < _cells.Length; i++)
            {
                LookItem item = _tuning.Value.Items[i];
                bool isOwned = _look.IsOwned(item.Id);
                Cell cell = _cells[i];
                UiParts.Show(cell.Ring, item.Id == _look.Floor || item.Id == _look.Wall);
                UiParts.Show(cell.Price.gameObject, !isOwned);
                if (isOwned) continue;

                cell.Price.SetCharArray(_letters, 0, MoneyFormat.Write(item.Price, _letters, 0));
                cell.Price.alpha = _wallet.Balance >= item.Price ? 1f : 0.45f;
            }
        }

        // Every sale changes the money. The texts are only made while someone can read them.
        private void OnBalanceChanged(MoneyChange change) => _isStale = true;

        private void OnLookChanged() => _isStale = true;

        private void OnRoller() => _isOpen = !_isOpen;

        private void OnCell(int index) => _commands.Run(() =>
        {
            LookResult result = _look.Tap(_tuning.Value.Items[index].Id);
            if (_tapped >= 0) _cells[_tapped].Picture.transform.localPosition = Vector3.zero;
            _tapped = index;
            _isRefused = result == LookResult.NotEnoughMoney;
            _tappedAt = _time.RealTime;
        });

        private void OnRename()
        {
            if (!TouchScreenKeyboard.isSupported) return;

            _keyboard = TouchScreenKeyboard.Open(
                _look.Name, TouchScreenKeyboardType.Default, false, false, false, false, string.Empty, ShopName.MaxLength);
        }

        private void ReadKeyboard()
        {
            if (_keyboard == null || _keyboard.status == TouchScreenKeyboard.Status.Visible) return;

            string text = _keyboard.text;
            bool isDone = _keyboard.status == TouchScreenKeyboard.Status.Done;
            _keyboard = null;
            if (isDone) Rename(text);
        }

        // On its own: in the method above, the lambda would allocate in every frame, also without a keyboard.
        private void Rename(string text) => _commands.Run(() => _look.TryRename(text));

        [Serializable]
        private struct Cell
        {
            [Tooltip("The whole cell.")]
            public Button Button;

            [Tooltip("The round picture.")]
            public Image Picture;

            [Tooltip("Around the one in use.")]
            public GameObject Ring;

            [Tooltip("Only while it is not paid.")]
            public TMP_Text Price;

            public bool IsComplete => Button != null && Picture != null && Ring != null && Price != null;
        }
    }
}
