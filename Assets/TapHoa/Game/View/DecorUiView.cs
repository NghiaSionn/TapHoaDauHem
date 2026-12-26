using System.Collections.Generic;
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
    /// The screen of the decorate mode: the tray, the exit button, and the two buttons beside a selected piece. The
    /// tray takes no touches: the touch surface under it does. Rules: ADR-0012, section 6. Main thread only.
    /// </summary>
    /// <example><code>decorUiView.LateTick(); // after DecorView, HudView and before FlyView</code></example>
    public sealed class DecorUiView : GameView
    {
        // Seconds and dp.
        private const float SlotTime = 0.2f;
        private const float IconSize = 52f;
        private const float SmallIcon = 20f;
        private const float SellHover = 1.12f;
        private const float ExitWay = DecorScreenLayout.ExitSize + 2f * DecorScreenLayout.ExitMargin;

        [SerializeField, Tooltip("Switched off when nobody decorates.")]
        private Canvas _canvas;

        [SerializeField, Tooltip("The tray, as wide as the screen. Its lower edge is the pivot.")]
        private RectTransform _tray;

        [SerializeField, Tooltip("One slot, switched off, inside the tray.")]
        private TraySlot _slotTemplate;

        [SerializeField, Tooltip("Shown in an empty tray.")]
        private GameObject _emptyPicture;

        [SerializeField, Tooltip("Ends decorating.")]
        private Button _exit;

        [SerializeField, Tooltip("Turns the selected piece.")]
        private Button _rotate;

        [SerializeField, Tooltip("Puts the selected piece in the tray.")]
        private Button _stow;

        [SerializeField, Tooltip("The junk collector. Only there while a piece from the tray can be sold.")]
        private RectTransform _sell;

        [SerializeField, Tooltip("What the piece brings.")]
        private TMP_Text _sellPrice;

        [SerializeField, Tooltip("Around the junk collector when the piece is over it.")]
        private GameObject _sellRing;

        private readonly char[] _letters = new char[16];
        private readonly List<Slot> _slots = new List<Slot>();
        private readonly List<TrayGroup> _groups = new List<TrayGroup>();
        private readonly List<ScreenRect> _blocked = new List<ScreenRect>();
        private readonly List<Flight> _flights = new List<Flight>();

        private IShopLayoutRead _layout;
        private IDecorateMode _mode;
        private DecorScreenLayout _places;
        private IItemCatalog _catalog;
        private ItemVisuals _visuals;
        private IDragInput _input;
        private IScreenMetrics _screen;
        private IRealTime _time;
        private ITuned<DecorateTuning> _tuning;
        private ICommandRunner _commands;
        private DecorView _decorView;
        private HudView _hud;
        private FlyView _fly;
        private float _shown;
        private float _sellShown;
        private int _shownPrice;

        // Where the piece was that may go into the tray before the next frame is drawn.
        private NVector2 _lastPlace;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _canvas != null && _tray != null && _slotTemplate != null && _slotTemplate.HasAllParts
            && _emptyPicture != null && _exit != null && _rotate != null && _stow != null
            && _sell != null && _sellPrice != null && _sellRing != null;

        /// <summary>Connects the view.</summary>
        public void Bind(
            IShopLayoutRead layout, IDecorateMode mode, DecorScreenLayout places, IItemCatalog catalog,
            ItemVisuals visuals, IDragInput input, IScreenMetrics screen, IRealTime time, ITuned<DecorateTuning> tuning,
            ICommandRunner commands, DecorView decorView, HudView hud, FlyView fly)
        {
            _layout = layout;
            _mode = mode;
            _places = places;
            _catalog = catalog;
            _visuals = visuals;
            _input = input;
            _screen = screen;
            _time = time;
            _tuning = tuning;
            _commands = commands;
            _decorView = decorView;
            _hud = hud;
            _fly = fly;
            _slotTemplate.gameObject.SetActive(false);
            _canvas.enabled = false;
            _exit.onClick.AddListener(OnExit);
            _rotate.onClick.AddListener(OnRotate);
            _stow.onClick.AddListener(OnStow);
            _mode.DecorPutAway += OnPutAway;
            _mode.DropRejected += OnDropRejected;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_mode == null) return;

            _exit.onClick.RemoveListener(OnExit);
            _rotate.onClick.RemoveListener(OnRotate);
            _stow.onClick.RemoveListener(OnStow);
            _mode.DecorPutAway -= OnPutAway;
            _mode.DropRejected -= OnDropRejected;
            _mode = null;
        }

        /// <summary>Returns false while the tray is empty or not in its place.</summary>
        /// <param name="pixels">The middle of the first cell.</param>
        /// <param name="radius">Half its width, in dp.</param>
        /// <example><code>bool isThere = screen.TryGetFirstCell(out NVector2 pixels, out float radius);</code></example>
        public bool TryGetFirstCell(out NVector2 pixels, out float radius)
        {
            pixels = _places.SlotCenter(0, _mode.TrayScroll);
            radius = _tuning.Value.SlotSize / 2f;
            return _mode.IsActive && _shown >= 1f && _layout.Tray.Count > 0;
        }

        /// <summary>Draws the screen. Call it once per frame.</summary>
        public void LateTick()
        {
            float uiTime = _tuning.Value.UiTime;
            float step = uiTime <= 0f ? 1f : _time.RealDelta / uiTime;
            _shown = Mathf.MoveTowards(_shown, _mode.IsActive ? 1f : 0f, step);
            if (_canvas.enabled != _shown > 0f) _canvas.enabled = _shown > 0f;
            _exit.interactable = _mode.IsActive && !_mode.Preview.IsDragging;
            DrawButtons();
            if (_shown > 0f)
            {
                DrawTray();
                DrawExit();
                DrawSell();
            }

            DrawFlights();
        }

        // The tray comes from under the screen.
        private void DrawTray()
        {
            float dp = _screen.PixelsPerDp;
            float down = (1f - Ease.Smooth(_shown)) * _places.TrayTop;
            var place = new Vector3(_tray.position.x, -down, 0f);
            if (_tray.position != place) _tray.position = place;
            var size = new Vector2(_tray.sizeDelta.x, _places.TrayTop / dp);
            if (_tray.sizeDelta != size) _tray.sizeDelta = size;

            TrayGroups.Build(_layout.Tray, _groups);
            UiParts.Show(_emptyPicture, _groups.Count == 0);
            if (_groups.Count == 0)
            {
                ScreenRect safe = _screen.SafeAreaPixels;
                UiParts.MoveTo(
                    (RectTransform)_emptyPicture.transform,
                    new NVector2((safe.Min.X + safe.Max.X) / 2f, _places.SlotCenter(0, 0f).Y - down));
            }

            for (int i = 0; i < _groups.Count; i++)
            {
                if (FindSlot(_groups[i].DecorId) == null) AddSlot(_groups[i].DecorId, i);
            }

            // The slot of a kind that ran out shrinks, and the ones after it move up.
            float step = _time.RealDelta / SlotTime;
            DragPreview ghost = _mode.Preview;
            foreach (Slot slot in _slots)
            {
                if (slot.DecorId == null) continue;

                int index = TrayGroups.Find(_groups, slot.DecorId);
                slot.Size = Mathf.MoveTowards(slot.Size, index >= 0 ? 1f : 0f, step);
                if (index >= 0) slot.Place = Mathf.MoveTowards(slot.Place, index, step * Mathf.Max(1f, Mathf.Abs(slot.Place - index)));
                if (slot.Size <= 0f && index < 0) slot.DecorId = null;
                UiParts.Show(slot.Parts.gameObject, slot.DecorId != null);
                if (slot.DecorId == null) continue;

                NVector2 first = _places.SlotCenter(0, _mode.TrayScroll);
                NVector2 way = _places.SlotCenter(1, _mode.TrayScroll) - first;
                UiParts.MoveTo((RectTransform)slot.Parts.transform, first + way * slot.Place - new NVector2(0f, down));
                UiParts.Scale(slot.Parts.transform, slot.Size);
                UiParts.Show(slot.Parts.Ring, ghost.IsOverTray && ghost.DecorId == slot.DecorId);
                if (index >= 0) SetCount(slot, _groups[index].Count);
            }
        }

        private void DrawExit()
        {
            ScreenRect exit = _places.Exit;
            float up = (1f - Ease.Smooth(_shown)) * ExitWay * _screen.PixelsPerDp;
            UiParts.MoveTo((RectTransform)_exit.transform, (exit.Min + exit.Max) / 2f + new NVector2(0f, up));
        }

        // Pops up when a piece leaves the tray, and leans towards the finger that brings it.
        private void DrawSell()
        {
            int price = _mode.SellPrice;
            _sellShown = Mathf.MoveTowards(_sellShown, price > 0 ? 1f : 0f, _time.RealDelta / SlotTime);
            UiParts.Show(_sell.gameObject, _sellShown > 0f);
            if (_sellShown <= 0f) return;

            if (price > 0 && price != _shownPrice)
            {
                _shownPrice = price;
                _letters[0] = '+';
                _sellPrice.SetCharArray(_letters, 0, 1 + MoneyFormat.Write(price, _letters, 1));
            }

            ScreenRect place = _places.Sell;
            bool isOver = _mode.Preview.IsOverSell;
            UiParts.MoveTo(_sell, (place.Min + place.Max) / 2f);
            UiParts.Scale(_sell, Ease.OutBack(_sellShown) * (isOver ? SellHover : 1f));
            UiParts.Show(_sellRing, isOver);
        }

        private void DrawButtons()
        {
            ScreenRect frame = default;
            bool isShown = _mode.IsActive && !_mode.Preview.IsDragging && _mode.SelectedId != 0
                && _decorView.TryGetFrame(_mode.SelectedId, out frame);
            UiParts.Show(_stow.gameObject, isShown);
            UiParts.Show(_rotate.gameObject, isShown && CanRotateSelected());
            if (_mode.Preview.IsDragging)
            {
                _lastPlace = _mode.Preview.IsVisible ? _decorView.GhostPixels : _input.Position;
            }

            if (!isShown) return;

            _lastPlace = (frame.Min + frame.Max) / 2f;
            float dp = _screen.PixelsPerDp;
            ScreenRect safe = _screen.SafeAreaPixels;
            _blocked.Clear();
            _blocked.Add(ToDp(new ScreenRect(new NVector2(safe.Min.X, 0f), new NVector2(safe.Max.X, _places.TrayTop)), dp));
            _blocked.Add(ToDp(_places.Exit, dp));
            _blocked.Add(ToDp(_places.Paint, dp));
            _blocked.Add(ToDp(_hud.MoneyPixels, dp));
            DecorButtonLayout.Place(
                ToDp(frame, dp), ToDp(safe, dp), _blocked, out NVector2 rotate, out NVector2 stow);
            UiParts.MoveTo((RectTransform)_rotate.transform, rotate * dp);
            UiParts.MoveTo((RectTransform)_stow.transform, stow * dp);
        }

        private bool CanRotateSelected()
        {
            for (int i = 0; i < _layout.Placed.Count; i++)
            {
                PlacedDecor piece = _layout.Placed[i];
                if (piece.Id == _mode.SelectedId) return _catalog.TryGetDecor(piece.DecorId, out DecorDef decor) && decor.CanRotate;
            }

            return false;
        }

        private static ScreenRect ToDp(in ScreenRect pixels, float pixelsPerDp) =>
            new ScreenRect(pixels.Min / pixelsPerDp, pixels.Max / pixelsPerDp);

        private void DrawFlights()
        {
            TrayGroups.Build(_layout.Tray, _groups);
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                Flight flight = _flights[i];
                if (flight.Motion.IsDone(_time.RealTime) || !_mode.IsActive)
                {
                    _flights.RemoveAt(i);
                    continue;
                }

                float progress = Ease.Smooth(flight.Motion.Progress(_time.RealTime));
                int slot = Mathf.Max(TrayGroups.Find(_groups, flight.DecorId), 0);
                NVector2 end = _places.SlotCenter(slot, _mode.TrayScroll);
                NVector2 place = NVector2.Lerp(flight.Start, end, progress);
                _fly.Draw(flight.Icon, place, Mathf.Lerp(IconSize, SmallIcon, progress));
            }
        }

        private void AddSlot(string decorId, int place)
        {
            Slot slot = _slots.Find(old => old.DecorId == null);
            if (slot == null)
            {
                slot = new Slot(Instantiate(_slotTemplate, _slotTemplate.transform.parent));
                _slots.Add(slot);
            }

            slot.DecorId = decorId;
            slot.Place = place;
            slot.Size = 0f;
            slot.Count = -1;
            slot.Parts.Icon.sprite = IconOf(decorId);
        }

        private Slot FindSlot(string decorId)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].DecorId == decorId) return _slots[i];
            }

            return null;
        }

        private static void SetCount(Slot slot, int count)
        {
            if (slot.Count == count) return;

            slot.Count = count;
            UiParts.Show(slot.Parts.Badge, count > 1);
            slot.Parts.Count.SetText("×{0}", count);
        }

        private Sprite IconOf(string decorId) =>
            _visuals.TryGetDecor(decorId, out ItemVisuals.DecorVisual visual) ? visual.Icon : null;

        private void OnPutAway(string decorId) => Fly(decorId, _tuning.Value.StowTime);

        // A piece that stood in the shop flies back there: DecorView.
        private void OnDropRejected(DropRejectedInfo info)
        {
            if (info.PlacedId == 0) Fly(info.DecorId, _tuning.Value.FlyBackTime);
        }

        private void Fly(string decorId, float time) =>
            _flights.Add(new Flight(decorId, IconOf(decorId), _lastPlace, new TimedMotion(_time.RealTime, time)));

        private void OnExit() => _commands.Run(_mode.Exit);

        private void OnRotate() => _commands.Run(_mode.RotateSelected);

        private void OnStow() => _commands.Run(_mode.StowSelected);

        private sealed class Slot
        {
            public readonly TraySlot Parts;

            // Null for a slot that waits for another item.
            public string DecorId;

            // Counted from the left. Between two numbers while it moves up.
            public float Place;
            public float Size;
            public int Count;

            public Slot(TraySlot parts)
            {
                Parts = parts;
                parts.name = "Slot";
            }
        }

        private readonly struct Flight
        {
            public readonly string DecorId;
            public readonly Sprite Icon;
            public readonly NVector2 Start;
            public readonly TimedMotion Motion;

            public Flight(string decorId, Sprite icon, NVector2 start, TimedMotion motion)
            {
                DecorId = decorId;
                Icon = icon;
                Start = start;
                Motion = motion;
            }
        }
    }
}
