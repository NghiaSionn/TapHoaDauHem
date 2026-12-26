using System;
using System.Collections.Generic;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Draws the computer panel and passes touches on to <see cref="ComputerPanel"/>. Rules: design/gdd/computer-panel.md,
    /// design/ux/computer-panel.md; ADR-0012, section 2. Main thread only.
    /// </summary>
    /// <example><code>panelView.LateTick(); // after HudView, before FlyView</code></example>
    public sealed class PanelView : GameView
    {
        // The look, in dp and seconds.
        private const float ShakeWay = 6f;
        private const float CounterHop = 0.25f;
        private const float CounterTime = 0.25f;
        private const float TabRise = 4f;
        private const float FlyStart = 44f;
        private const float FlyEnd = 28f;
        private const float FlyArc = 40f;
        private const float DimTab = 0.55f;
        private const float ArrowPopTime = 0.15f;
        private const float CellPop = 0.05f;
        private const float CellPopTime = 0.2f;

        // A picture times black is its shape in one colour. This much of it over cream looks like the ink.
        private const float ShapeAlpha = 0.82f;
        private const int ShapesPerPack = 2;
        private static readonly Color Shape = new Color(0f, 0f, 0f, ShapeAlpha);

        private const string PhotoCellId = "photo";
        private const float PhotoTop = 40f;
        private const float PhotoNameTop = 86f;
        private static readonly Vector2 PhotoSize = new Vector2(88f, 49.5f);

        [SerializeField, Tooltip("Switched off when the panel is closed.")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Off while the panel closes, so a finger there moves the shopkeeper.")]
        private GraphicRaycaster _raycaster;

        [SerializeField, Tooltip("The dark sheet behind the panel.")]
        private Image _back;

        [SerializeField, Tooltip("The panel, at the right edge of the safe area.")]
        private RectTransform _panel;

        [SerializeField, Tooltip("Shows the goods.")]
        private Button _goodsTab;

        [SerializeField, Tooltip("Shows the decor.")]
        private Button _decorTab;

        [SerializeField, Tooltip("Names of the two tabs, hidden on a narrow panel.")]
        private TMP_Text[] _tabNames = Array.Empty<TMP_Text>();

        [SerializeField, Tooltip("Every text of the game.")]
        private UiTextAsset _texts;

        [SerializeField, Tooltip("Closes the panel.")]
        private Button _close;

        [SerializeField, Tooltip("Opens the settings.")]
        private Button _gear;

        [SerializeField, Tooltip("The line about the boxes at the door.")]
        private RectTransform _counter;

        [SerializeField, Tooltip("Boxes at the door and on the way, and the most.")]
        private TMP_Text _counterText;

        [SerializeField, Tooltip("Scrolls the cells.")]
        private ScrollRect _scroll;

        [SerializeField, Tooltip("One cell, switched off, inside the scrolled part.")]
        private PanelCellView _cellTemplate;

        [SerializeField, Tooltip("The cell of a pack that is not open yet, switched off, next to the other one.")]
        private PanelCellView _packTemplate;

        [SerializeField, Tooltip("The bigger shop.")]
        private Sprite _tierPicture;

        [SerializeField, Tooltip("On the tab of the decor while there is new decor in it.")]
        private GameObject _decorDot;

        [SerializeField, Tooltip("In the middle when no decor is on sale any more.")]
        private GameObject _emptyDecor;

        [SerializeField, Tooltip("The guide arrow, over the cells. It takes no touches.")]
        private ArrowPart _arrow;

        [SerializeField, Tooltip("Goods must be bought first.")]
        private Sprite _boxReason;

        [SerializeField, Tooltip("The player has too much decor.")]
        private Sprite _trayReason;

        [SerializeField, Tooltip("No shelf sells these goods now.")]
        private Sprite _shelfReason;

        [SerializeField, Tooltip("Takes one cell of the floor.")]
        private Sprite _smallFootprint;

        [SerializeField, Tooltip("Takes one cell by two of the floor.")]
        private Sprite _longFootprint;

        [SerializeField, Tooltip("Takes two cells by two of the floor.")]
        private Sprite _bigFootprint;

        // In the order of the names in the scene.
        private static readonly UiTextId[] TabNames = { UiTextId.GoodsTab, UiTextId.DecorTab };

        private readonly List<Cell> _goods = new List<Cell>();
        private readonly List<Cell> _packs = new List<Cell>();

        // Goods and packs in the order of the screen. New goods stay in the place of their pack until the panel closes, so
        // no other pack slips under the finger.
        private readonly List<Cell> _goodsTabOrder = new List<Cell>();
        private bool _isOrderKept;
        private readonly List<Cell> _decors = new List<Cell>();

        // What the tab in front shows: goods and then packs, or decor.
        private readonly List<Cell> _shown = new List<Cell>();
        private readonly Dictionary<int, NVector2> _flightStarts = new Dictionary<int, NVector2>();
        private readonly char[] _letters = new char[16];

        private ComputerPanel _state;
        private ItemVisuals _visuals;
        private string _ownedText;
        private IScreenMetrics _screen;
        private IRealTime _time;
        private ITuned<PanelTuning> _tuning;
        private ITuned<SharedTuning> _shared;
        private ICommandRunner _commands;
        private SettingsScreen _settings;
        private IUiComfort _comfort;
        private HudView _hud;
        private FlyView _fly;
        private IGuideProgress _guide;
        private ITuned<GuideTuning> _guideTuning;
        private PhotoViewer _photos;
        private PhotoPictures _photoPictures;

        // The last cell of the decor, once there is a photo.
        private Cell _photo;

        // The bigger shop, the last one of the goods tab. Null when the shop is big.
        private Cell _tier;
        private int _shownPacks = -1;
        private Sprite _photoSprite;

        // How far below its place the panel is, in heights of the screen, and where it last changed direction.
        private float _down = 1f;
        private float _turnDown = 1f;
        private float _turnAmount;
        private float _lastAmount;
        private bool _isGoingUp;

        private PanelTab? _placedTab;
        private Vector2 _placedSize;
        private bool _isOutdated;
        private PanelGrid _grid;
        private GuideTarget? _arrowTarget;
        private TimedMotion _arrowPop;
        private int _shownUsed = -1;
        private int _shownMost = -1;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _canvas != null && _raycaster != null && _back != null && _panel != null
            && _goodsTab != null && _decorTab != null && _tabNames.Length == TabNames.Length
            && Array.TrueForAll(_tabNames, text => text != null) && _texts != null
            && _gear != null && _close != null && _counter != null && _counterText != null && _scroll != null && _cellTemplate != null
            && _cellTemplate.HasAllParts && _boxReason != null && _trayReason != null && _smallFootprint != null
            && _longFootprint != null && _bigFootprint != null && _shelfReason != null && _decorDot != null && _packTemplate != null
            && _packTemplate.HasAllParts && _packTemplate.Small.Length == ShapesPerPack && _tierPicture != null && _emptyDecor != null && _arrow != null && _arrow.HasAllParts;

        /// <summary>Connects the view and makes a cell for everything on sale.</summary>
        public void Bind(
            ComputerPanel state, ItemVisuals visuals, IScreenMetrics screen, IRealTime time, ITuned<PanelTuning> tuning,
            ITuned<SharedTuning> shared, ICommandRunner commands, SettingsScreen settings, IUiComfort comfort,
            HudView hud, FlyView fly, IGuideProgress guide,
            ITuned<GuideTuning> guideTuning, PhotoViewer photos, PhotoPictures photoPictures)
        {
            _state = state;
            _visuals = visuals;
            _screen = screen;
            _time = time;
            _tuning = tuning;
            _shared = shared;
            _commands = commands;
            _settings = settings;
            _comfort = comfort;
            _hud = hud;
            _fly = fly;
            _guide = guide;
            _guideTuning = guideTuning;
            _photos = photos;
            _photoPictures = photoPictures;
            for (int i = 0; i < _tabNames.Length; i++) _tabNames[i].text = _texts.Get(TabNames[i]);
            _ownedText = _texts.Get(UiTextId.OwnedCount);
            _cellTemplate.gameObject.SetActive(false);
            _packTemplate.gameObject.SetActive(false);
            if (_state.HasTier) _tier = CreateTier();
            CreateCells(isPackOpening: false);
            _canvas.enabled = false;
            _raycaster.enabled = false;
            _goodsTab.onClick.AddListener(OnGoodsTab);
            _decorTab.onClick.AddListener(OnDecorTab);
            _close.onClick.AddListener(OnClose);
            _gear.onClick.AddListener(OnGear);
            _state.Rejected += OnRejected;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_state == null) return;

            _goodsTab.onClick.RemoveListener(OnGoodsTab);
            _decorTab.onClick.RemoveListener(OnDecorTab);
            _close.onClick.RemoveListener(OnClose);
            _gear.onClick.RemoveListener(OnGear);
            _state.Rejected -= OnRejected;
            _state = null;
        }

        /// <summary>Draws the panel and the bought pieces on their way. Call it once per frame.</summary>
        public void LateTick()
        {
            if (_packs.Count != _state.PackCount) CreateCells(isPackOpening: true);

            bool isShown = _state.State != PanelState.Closed;
            if (isShown) UpdatePhotoCell();
            if (_canvas.enabled != isShown) _canvas.enabled = isShown;
            if (_raycaster.enabled != _state.IsOpen) _raycaster.enabled = _state.IsOpen;
            if (isShown)
            {
                PlaceParts();
                DrawTabs();
                DrawCounter();
                DrawGoods();
                DrawDecors();
                DrawArrow();
            }
            else
            {
                if (_isOrderKept) SortGoodsTab();
                _arrowTarget = null;
                _isGoingUp = false;
                _lastAmount = 0f;
                _down = 1f;
            }

            DrawFlights();
        }

        // The two directions have curves of their own, so each starts from where the panel is.
        private float WayDown(float amount)
        {
            if (_state.IsOpen != _isGoingUp)
            {
                _isGoingUp = _state.IsOpen;
                _turnAmount = _lastAmount;
                _turnDown = _down;
            }

            _lastAmount = amount;
            float end = _isGoingUp ? 1f : 0f;
            float progress = amount == end ? 1f : Mathf.InverseLerp(_turnAmount, end, amount);
            _down = Mathf.LerpUnclamped(
                _turnDown, 1f - end, _isGoingUp ? Ease.OutBack(progress) : Ease.Smooth(progress));
            return _down;
        }

        // Only what depends on the size of the screen or on the tab.
        private void PlaceParts()
        {
            float dp = _screen.PixelsPerDp;
            ScreenRect safe = _screen.SafeAreaPixels;
            var size = new Vector2((safe.Max.X - safe.Min.X) / dp, (safe.Max.Y - safe.Min.Y) / dp);
            PanelTuning tuning = _tuning.Value;
            float amount = _state.OpenAmount;
            float width = size.x * tuning.WidthShare;
            _panel.anchoredPosition = new Vector2(0f, -WayDown(amount) * size.y);
            var color = _back.color;
            color.a = tuning.BackAlpha * amount;
            if (_back.color != color) _back.color = color;

            // A small slip of the finger must not turn a tap into scrolling.
            EventSystem events = EventSystem.current;
            int threshold = Mathf.RoundToInt(_shared.Value.DragThreshold * dp);
            if (events != null && events.pixelDragThreshold != threshold) events.pixelDragThreshold = threshold;

            if (_placedTab == _state.Tab && _placedSize == size && !_isOutdated) return;

            // The cells stay where they are when a pack opens, so the player sees what became of it.
            bool keepsPlace = _placedTab == _state.Tab && _placedSize == size;
            _isOutdated = false;
            _placedTab = _state.Tab;
            _placedSize = size;
            bool isGoods = _state.Tab == PanelTab.Goods;
            List<Cell> cells = _shown;
            cells.Clear();
            cells.AddRange(isGoods ? _goodsTabOrder : _decors);
            UiParts.Show(_emptyDecor, !isGoods && cells.Count == 0);
            if (!isGoods && _photo != null) cells.Add(_photo);
            if (_tier != null) UiParts.Show(_tier.Parts.gameObject, isGoods);
            if (_photo != null) UiParts.Show(_photo.Parts.gameObject, !isGoods);
            _grid = PanelLayout.Compute(new NVector2(size.x, size.y), cells.Count, isGoods, tuning);
            _panel.sizeDelta = new Vector2(width, 0f);
            _back.rectTransform.sizeDelta = new Vector2(width, 0f);
            ((RectTransform)_scroll.transform).offsetMax = new Vector2(0f, -_grid.Top);
            _scroll.content.sizeDelta = new Vector2(0f, _grid.ContentHeight);
            if (!keepsPlace) _scroll.content.anchoredPosition = Vector2.zero;
            UiParts.Show(_counter.gameObject, isGoods);
            foreach (TMP_Text text in _tabNames) UiParts.Show(text.gameObject, width >= PanelLayout.WidthWithTabNames);
            foreach (Cell cell in _goods) UiParts.Show(cell.Parts.gameObject, isGoods);
            foreach (Cell cell in _packs) UiParts.Show(cell.Parts.gameObject, isGoods);
            foreach (Cell cell in _decors) UiParts.Show(cell.Parts.gameObject, !isGoods);
            for (int i = 0; i < cells.Count; i++)
            {
                ScreenRect place = _grid.CellAt(i);
                var part = (RectTransform)cells[i].Parts.transform;
                part.sizeDelta = new Vector2(place.Max.X - place.Min.X, place.Max.Y - place.Min.Y);
                part.anchoredPosition = new Vector2(
                    (place.Min.X + place.Max.X) / 2f, -(place.Min.Y + place.Max.Y) / 2f);
            }
        }

        private void DrawTabs()
        {
            DrawTab(_goodsTab, _state.Tab == PanelTab.Goods);
            DrawTab(_decorTab, _state.Tab == PanelTab.Decor);
            UiParts.Show(_decorDot, _state.HasNewDecor);
        }

        private static void DrawTab(Button tab, bool isInFront)
        {
            Image picture = tab.image;
            Color color = picture.color;
            color.a = isInFront ? 1f : DimTab;
            if (picture.color != color) picture.color = color;

            var part = (RectTransform)tab.transform;
            float rise = isInFront ? TabRise : 0f;
            if (part.anchoredPosition.y != rise) part.anchoredPosition = new Vector2(part.anchoredPosition.x, rise);
        }

        private void DrawCounter()
        {
            int used = _state.UsedDoorSlots;
            int most = _state.MaxDoorSlots;
            if (used != _shownUsed || most != _shownMost)
            {
                _shownUsed = used;
                _shownMost = most;
                _counterText.SetText("{0}/{1}", (float)used, (float)most);
                _counterText.alpha = used >= most ? DimTab : 1f;
            }

            float hop = _state.CounterBouncedAt <= 0
                ? 0f
                : UiParts.Hop(new TimedMotion(_state.CounterBouncedAt, CounterTime).Progress(_time.RealTime));
            UiParts.Scale(_counter, 1f + CounterHop * hop);
        }

        private void DrawGoods()
        {
            if (_state.Tab != PanelTab.Goods) return;

            for (int i = 0; i < _goods.Count; i++)
            {
                Cell cell = _goods[i];
                GoodCell info = _state.GetGood(i);
                DrawCell(cell, info.Result == OrderResult.Ok);
                UiParts.Show(cell.Parts.Reason.gameObject, !info.HasShelf);
                DrawRise(cell);
            }

            for (int i = 0; i < _packs.Count; i++)
            {
                Cell cell = _packs[i];
                PackCell info = _state.GetPack(i);
                DrawCell(cell, info.Result == PackResult.Ok);
                DrawLevel(cell, info);
                UiParts.Show(cell.Parts.Reason.gameObject, info.Result == PackResult.WouldStrand);
            }

            if (_tier != null) DrawTier(_state.GetTier());
        }

        // Until the shop has the level, the level stands where the price will be.
        private void DrawLevel(Cell cell, PackCell info)
        {
            bool isTooLow = info.Result == PackResult.LevelTooLow;
            DrawAfford(cell, isTooLow ? 0f : info.AffordBar);
            if (cell.IsLevelShown == isTooLow) return;

            cell.IsLevelShown = isTooLow;
            UiParts.Show(cell.Parts.Bar, !isTooLow);
            if (isTooLow) cell.Parts.Price.text = string.Format(_texts.Get(UiTextId.LevelNeeded), info.Pack.Level);
            else cell.Parts.Price.SetCharArray(_letters, 0, MoneyFormat.Write(info.Pack.Price, _letters, 0));
        }

        // One small box for each pack that must be open first: a dark shape until it is.
        private void DrawTier(TierCell info)
        {
            bool wasBuyable = _tier.IsBuyable == true;
            DrawCell(_tier, info.Result == TierResult.Ok);
            DrawAfford(_tier, info.AffordBar);
            UiParts.Show(_tier.Parts.Reason.gameObject, info.Result == TierResult.WouldStrand);
            if (_shownPacks == info.PacksOpen && wasBuyable == (_tier.IsBuyable == true)) return;

            _shownPacks = info.PacksOpen;
            _tier.Parts.Icon.color = Color.white;
            for (int i = 0; i < _tier.Parts.Small.Length; i++)
            {
                _tier.Parts.Small[i].color = i < info.PacksOpen ? Color.white : Shape;
            }
        }

        // The colours of new goods come up from below.
        private void DrawRise(Cell cell)
        {
            float progress = cell.Rise.Progress(_time.RealTime);
            UiParts.Show(cell.Parts.Shade.gameObject, progress < 1f);
            if (progress < 1f) cell.Parts.Shade.fillAmount = 1f - Ease.Smooth(progress);
        }

        private static void DrawAfford(Cell cell, float share)
        {
            if (cell.Afford == share) return;

            cell.Afford = share;
            cell.Parts.BarFill.localScale = new Vector3(share, 1f, 1f);
        }

        private void DrawDecors()
        {
            if (_state.Tab != PanelTab.Decor) return;

            if (_photo != null) DrawCell(_photo, isBuyable: true);

            for (int i = 0; i < _decors.Count; i++)
            {
                Cell cell = _decors[i];
                DecorCell info = _state.GetDecor(i);
                DrawCell(cell, info.Result == DecorBuyResult.Ok);
                if (cell.Owned != info.Owned)
                {
                    cell.Owned = info.Owned;
                    UiParts.Show(cell.Parts.Count.gameObject, info.Owned > 0);
                    cell.Parts.Count.SetText(_ownedText, info.Owned);
                }

                UiParts.Show(cell.Parts.Bar, info.Result == DecorBuyResult.NotEnoughMoney);
                DrawAfford(cell, info.AffordBar);
                bool isStuck = info.Result == DecorBuyResult.WouldStrand || info.Result == DecorBuyResult.NoGoodsLeft;
                bool isFull = info.Result == DecorBuyResult.TooManyOwned;
                UiParts.Show(cell.Parts.Reason.gameObject, isStuck || isFull);
                Sprite reason = isFull ? _trayReason : _boxReason;
                if (cell.Parts.Reason.sprite != reason) cell.Parts.Reason.sprite = reason;
            }
        }

        // Name, price and small pictures stay dark, so the player can read what to save for.
        private void DrawCell(Cell cell, bool isBuyable)
        {
            if (cell.IsBuyable != isBuyable)
            {
                cell.IsBuyable = isBuyable;
                cell.Parts.Squash.IsSoft = isBuyable;
                float alpha = isBuyable ? 1f : _tuning.Value.DimmedAlpha;
                bool isShape = cell.IsShape;
                Color color = isShape ? new Color(0f, 0f, 0f, ShapeAlpha * alpha) : new Color(1f, 1f, 1f, alpha);
                cell.Parts.Icon.color = color;
                foreach (Image small in cell.Parts.Small) small.color = color;
                UiParts.Show(cell.Parts.Shadow, isBuyable);
            }

            UiParts.Scale(cell.Parts.Body, 1f + CellPop * UiParts.Hop(cell.Pop.Progress(_time.RealTime)));
            float shake = UiParts.Shake(cell.Shake.Progress(_time.RealTime)) * ShakeWay;
            if (cell.Parts.Body.anchoredPosition.x != shake) cell.Parts.Body.anchoredPosition = new Vector2(shake, 0f);
        }

        private void DrawArrow()
        {
            ScreenRect place = default;
            bool isShown = _guide.TryGetTarget(out GuideTarget target) && target.IsInPanel
                && TryFindInPanel(target, out place);
            UiParts.Show(_arrow.gameObject, isShown);
            if (!isShown)
            {
                _arrowTarget = null;
                return;
            }

            double now = _time.RealTime;
            if (_arrowTarget == null || !_arrowTarget.Value.Equals(target))
            {
                _arrowTarget = target;
                _arrowPop = new TimedMotion(now, ArrowPopTime);
            }

            GuideTuning tuning = _guideTuning.Value;
            var viewport = new ScreenRect(
                new NVector2(0f, _grid.Top), new NVector2(_grid.Width, _grid.Top + _grid.ViewHeight));
            PanelArrow.Place(
                place, target.Kind == GuideTargetKind.PanelTab, viewport, tuning.ArrowSize, tuning.BobHeight,
                out NVector2 middle, out bool pointsUp);
            float up = _comfort.IsCalm ? 0f : GuideMotion.Bob(tuning.BobHeight, tuning.BobTime, now);
            ((RectTransform)_arrow.transform).anchoredPosition = new Vector2(middle.X, up - middle.Y);
            _arrow.Resize(tuning.ArrowSize);
            _arrow.Turn(pointsUp ? ArrowPart.Up : ArrowPart.Down);
            UiParts.Scale(_arrow.transform, Ease.OutBack(_arrowPop.Progress(now)));
        }

        // In dp from the upper left corner of the panel, with y going down.
        private bool TryFindInPanel(in GuideTarget target, out ScreenRect place)
        {
            if (target.Kind == GuideTargetKind.PanelTab)
            {
                var tab = (RectTransform)(target.Tab == PanelTab.Goods ? _goodsTab : _decorTab).transform;
                Vector3 middle = _panel.InverseTransformPoint(tab.TransformPoint(tab.rect.center));
                float x = middle.x - _panel.rect.xMin;
                place = new ScreenRect(
                    new NVector2(x - tab.rect.width / 2f, 0f),
                    new NVector2(x + tab.rect.width / 2f, PanelLayout.BarHeight));
                return true;
            }

            for (int i = 0; i < _shown.Count; i++)
            {
                if (_shown[i].Id != target.Id) continue;

                ScreenRect cell = _grid.CellAt(i);
                var way = new NVector2(0f, _grid.Top - _scroll.content.anchoredPosition.y);
                place = new ScreenRect(cell.Min + way, cell.Max + way);
                return true;
            }

            place = default;
            return false;
        }

        // The start is where the cell was when it was bought. The button may move on the way.
        private void DrawFlights()
        {
            IReadOnlyList<DecorFlight> flights = _state.Flights;
            for (int i = 0; i < flights.Count; i++)
            {
                DecorFlight flight = flights[i];
                if (!_flightStarts.TryGetValue(flight.Number, out NVector2 start))
                {
                    start = PlaceOf(flight.DecorId);
                    _flightStarts.Add(flight.Number, start);
                }

                float progress = Ease.Smooth(flight.Motion.Progress(_time.RealTime));
                NVector2 place = NVector2.Lerp(start, _hud.ButtonPixels, progress)
                    + new NVector2(0f, FlyArc * _screen.PixelsPerDp * UiParts.Hop(progress));
                Sprite icon = _visuals.TryGetDecor(flight.DecorId, out ItemVisuals.DecorVisual visual) ? visual.Icon : null;
                _fly.Draw(icon, place, Mathf.Lerp(FlyStart, FlyEnd, progress));
            }

            if (flights.Count == 0 && _flightStarts.Count > 0) _flightStarts.Clear();
        }

        private NVector2 PlaceOf(string decorId)
        {
            Vector3 place = _panel.position;
            foreach (Cell cell in _decors)
            {
                if (cell.Id == decorId) place = cell.Parts.Icon.transform.position;
            }

            return new NVector2(place.x, place.y);
        }

        // It looks like the other cells, with a photo in place of the item and nothing about buying.
        private void UpdatePhotoCell()
        {
            if (_state.Tab != PanelTab.Decor || !_photoPictures.TryGetNewest(out Texture2D picture)) return;

            if (_photo == null)
            {
                _photo = CreateCell(_cellTemplate, PanelTab.Decor, PhotoCellId, _texts.Get(UiTextId.PhotoCell), 0);
                PanelCellView parts = _photo.Parts;
                foreach (GameObject price in parts.PriceParts) price.SetActive(false);
                parts.Count.gameObject.SetActive(false);
                parts.Footprint.gameObject.SetActive(false);
                parts.Pressed = null;
                parts.Tapped = () => _commands.Run(_photos.OpenNewest);
                parts.Icon.rectTransform.sizeDelta = PhotoSize;
                parts.Icon.rectTransform.anchoredPosition = new Vector2(0f, -PhotoTop);
                parts.Name.rectTransform.anchoredPosition = new Vector2(0f, -PhotoNameTop);
                _isOutdated = true;
            }

            if (_photoSprite != null && _photoSprite.texture == picture) return;

            if (_photoSprite != null) Destroy(_photoSprite);
            _photoSprite = Sprite.Create(
                picture, new Rect(0f, 0f, picture.width, picture.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect);
            _photo.Parts.Icon.sprite = _photoSprite;
        }

        // Cells that are there already are used again, so a press or a shake goes on.
        private void CreateCells(bool isPackOpening)
        {
            var old = new Dictionary<string, Cell>(StringComparer.Ordinal);
            foreach (List<Cell> cells in new[] { _goods, _packs, _decors })
            {
                foreach (Cell cell in cells) old.Add(cell.Id, cell);
                cells.Clear();
            }

            for (int i = 0; i < _state.GoodCount; i++)
            {
                GoodDef good = _state.GetGood(i).Good;
                if (!old.Remove(good.Id, out Cell cell))
                {
                    cell = CreateGood(good);
                    if (isPackOpening) cell.Rise = new TimedMotion(_time.RealTime, _tuning.Value.BuyCooldown);
                }

                // A better shelf may have changed it.
                ShowPrice(cell.Parts, _state.BoxCostOf(good.Id));
                _goods.Add(cell);
            }

            for (int i = 0; i < _state.PackCount; i++)
            {
                PackDef pack = _state.GetPack(i).Pack;
                _packs.Add(old.Remove(pack.Id, out Cell cell) ? cell : CreatePack(pack));
            }

            for (int i = 0; i < _state.DecorCount; i++)
            {
                DecorDef decor = _state.GetDecor(i).Decor;
                _decors.Add(old.Remove(decor.Id, out Cell cell) ? cell : CreateDecor(decor));
            }

            foreach (Cell cell in old.Values) Destroy(cell.Parts.gameObject);
            if (isPackOpening) ReplaceOpenedPack(old);
            else SortGoodsTab();
            _isOutdated = true;
        }

        private void ReplaceOpenedPack(Dictionary<string, Cell> removed)
        {
            int place = _goodsTabOrder.FindIndex(cell => removed.ContainsKey(cell.Id));
            _goodsTabOrder.RemoveAll(cell => removed.ContainsKey(cell.Id));
            _goodsTabOrder.InsertRange(
                place < 0 ? _goodsTabOrder.Count : place, _goods.FindAll(cell => !_goodsTabOrder.Contains(cell)));
            _isOrderKept = true;
        }

        private void SortGoodsTab()
        {
            _goodsTabOrder.Clear();
            _goodsTabOrder.AddRange(_goods);

            // Before the closed packs: there are many, and the bigger shop is the bigger wish.
            if (_tier != null) _goodsTabOrder.Add(_tier);
            _goodsTabOrder.AddRange(_packs);
            _isOrderKept = false;
            _isOutdated = true;
        }

        private Cell CreatePack(PackDef pack)
        {
            Cell cell = CreateCell(_packTemplate, PanelTab.Goods, pack.Id, pack.ShortName, pack.Price);
            Sprite good = pack.GoodsOnSale.Count > 0
                && _visuals.TryGetGood(pack.GoodsOnSale[0].Id, out ItemVisuals.GoodVisual visual) ? visual.Icon : null;
            if (_visuals.TryGetPack(pack.Id, out Sprite shelf))
            {
                // Shelves have no secret: a dark box says nothing.
                good = shelf;
                cell.IsShape = false;
            }

            SetPicture(cell.Parts.Icon, good);
            for (int i = 0; i < cell.Parts.Small.Length; i++)
            {
                Sprite decor = i < pack.DecorOnSale.Count
                    && _visuals.TryGetDecor(pack.DecorOnSale[i].Id, out ItemVisuals.DecorVisual look) ? look.Icon : null;

                // The big picture is the first of the goods, so the others stand behind the decor.
                int next = i - pack.DecorOnSale.Count + 1;
                if (next > 0 && next < pack.GoodsOnSale.Count
                    && _visuals.TryGetGood(pack.GoodsOnSale[next].Id, out ItemVisuals.GoodVisual other))
                {
                    decor = other.Icon;
                }

                // A kind of shelf shows what it is for.
                if (i < pack.ShelfGoods.Count && _visuals.TryGetGood(pack.ShelfGoods[i], out ItemVisuals.GoodVisual sold))
                {
                    decor = sold.Icon;
                }

                SetPicture(cell.Parts.Small[i], decor);
            }

            cell.Parts.Bar.SetActive(true);
            cell.Parts.Reason.sprite = _boxReason;
            return cell;
        }

        private Cell CreateTier()
        {
            Cell cell = CreateCell(
                _packTemplate, PanelTab.Goods, ComputerPanel.TierCellId, _texts.Get(UiTextId.TierCell), _state.GetTier().Price);
            SetPicture(cell.Parts.Icon, _tierPicture);
            foreach (Image small in cell.Parts.Small) SetPicture(small, _boxReason);
            cell.Parts.Bar.SetActive(true);
            cell.Parts.Reason.sprite = _boxReason;
            return cell;
        }

        // An item of the pack may be gone from sale. Its picture would be a dark square.
        private static void SetPicture(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private Cell CreateGood(GoodDef good)
        {
            Cell cell = CreateCell(_cellTemplate, PanelTab.Goods, good.Id, good.ShortName, _state.BoxCostOf(good.Id));
            if (_visuals.TryGetGood(good.Id, out ItemVisuals.GoodVisual visual))
            {
                cell.Parts.Icon.sprite = cell.Parts.Shade.sprite = visual.Icon;
            }

            cell.Parts.Reason.sprite = _shelfReason;
            cell.Parts.Count.SetText("×{0}", good.UnitsPerBox);
            cell.Parts.Footprint.gameObject.SetActive(false);
            return cell;
        }

        private Cell CreateDecor(DecorDef decor)
        {
            Cell cell = CreateCell(_cellTemplate, PanelTab.Decor, decor.Id, decor.ShortName, decor.BuyPrice);
            if (_visuals.TryGetDecor(decor.Id, out ItemVisuals.DecorVisual visual)) cell.Parts.Icon.sprite = visual.Icon;
            cell.Parts.Footprint.sprite = FootprintOf(decor);
            return cell;
        }

        private Sprite FootprintOf(DecorDef decor)
        {
            if (decor.Width > 1 && decor.Depth > 1) return _bigFootprint;

            return decor.Width > 1 || decor.Depth > 1 ? _longFootprint : _smallFootprint;
        }

        private void ShowPrice(PanelCellView parts, int price) =>
            parts.Price.SetCharArray(_letters, 0, MoneyFormat.Write(price, _letters, 0));

        private Cell CreateCell(PanelCellView template, PanelTab tab, string id, string shortName, int price)
        {
            PanelCellView parts = Instantiate(template, template.transform.parent);
            parts.name = id;
            parts.Name.text = shortName;
            ShowPrice(parts, price);
            parts.Bar.SetActive(false);
            parts.Reason.gameObject.SetActive(false);
            parts.Shade.gameObject.SetActive(false);

            // Made once, so a touch makes no garbage.
            Action press = () => _state.Press(tab, id);
            Action tap = () => _state.Tap(tab, id);
            parts.Pressed = () => _commands.Run(press);
            var cell = new Cell(id, parts);
            parts.Tapped = () =>
            {
                if (cell.IsBuyable == true) cell.Pop = new TimedMotion(_time.RealTime, CellPopTime);
                _commands.Run(tap);
            };
            return cell;
        }

        private void OnRejected(PanelRejectInfo info)
        {
            foreach (Cell cell in _shown)
            {
                if (cell.Id == info.Cell.Id) cell.Shake = new TimedMotion(_time.RealTime, _tuning.Value.ShakeTime);
            }
        }

        private void OnGoodsTab() => _commands.Run(() => _state.SelectTab(PanelTab.Goods));

        private void OnDecorTab() => _commands.Run(() => _state.SelectTab(PanelTab.Decor));

        private void OnGear() => _commands.Run(_settings.Open);

        private void OnClose() => _commands.Run(_state.Close);

        private sealed class Cell
        {
            public readonly string Id;
            public readonly PanelCellView Parts;

            // Null until the first frame has drawn it.
            public bool? IsBuyable;

            // The pictures are dark until the pack is open.
            public bool IsShape;
            public int Owned = -1;
            public float Afford = -1f;
            public bool IsLevelShown;
            public TimedMotion Shake;
            public TimedMotion Pop;
            public TimedMotion Rise;

            public Cell(string id, PanelCellView parts)
            {
                Id = id;
                Parts = parts;
                IsShape = parts.Small.Length > 0;
            }
        }
    }
}
