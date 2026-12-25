using System;
using System.Collections.Generic;
using TapHoa.Game.Data;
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
    /// The card of the gift machine: the button, the chances, and every toy, the ones not found yet as dark shapes. Then the
    /// egg that opens. Rules: design/gdd/gift-machine.md. Main thread only.
    /// </summary>
    /// <example><code>giftView.LateTick(); // once per frame</code></example>
    public sealed class GiftView : GameView
    {
        // Seconds, degrees, dp and parts of the screen.
        private const float PopTime = 0.2f;
        private const float BackAlpha = 0.6f;
        private const float SmallestScale = 0.9f;
        private const float ToyTime = 0.35f;
        private const float ShakeTime = 0.35f;
        private const float ShakeWidth = 8f;
        private const float MachineTilt = 7f;
        private const float EggFallsAt = 0.45f;
        private const float EggHeight = 150f;
        private const float RaysTurn = 24f;

        private static readonly Color Dark = new Color(0.29f, 0.19f, 0.14f, 0.3f);

        // Common, rare, epic. The words and the numbers say the same, so no one needs the colour.
        private static readonly Color[] RarityColors =
        {
            new Color32(0xA9, 0xBE, 0x86, 0xFF), new Color32(0x5C, 0xBC, 0xCB, 0xFF), new Color32(0xF5, 0xC5, 0x42, 0xFF),
        };

        [SerializeField, Tooltip("Over the computer panel. Off when there is nothing to see.")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Off when nothing here can be touched.")]
        private GraphicRaycaster _raycaster;

        [SerializeField, Tooltip("The dark sheet. A tap closes the card or goes on.")]
        private Button _back;

        [SerializeField, Tooltip("The card.")]
        private RectTransform _card;

        [SerializeField, Tooltip("Closes the card.")]
        private Button _close;

        [SerializeField, Tooltip("The picture of the machine. It shakes.")]
        private RectTransform _machine;

        [SerializeField, Tooltip("Turns the machine.")]
        private Button _turn;

        [SerializeField, Tooltip("What the turn is paid with.")]
        private Image _payIcon;

        [SerializeField, Tooltip("How much it costs.")]
        private TMP_Text _price;

        [SerializeField, Tooltip("A ticket, a shell and a coin.")]
        private Sprite[] _payPictures = Array.Empty<Sprite>();

        [SerializeField, Tooltip("How many tickets and shells there are.")]
        private TMP_Text[] _stock = Array.Empty<TMP_Text>();

        [SerializeField, Tooltip("The chances: common, rare, epic.")]
        private TMP_Text[] _chances = Array.Empty<TMP_Text>();

        [SerializeField, Tooltip("How many toys the player has found.")]
        private TMP_Text _found;

        [SerializeField, Tooltip("One picture for each toy, the common ones first.")]
        private Image[] _toys = Array.Empty<Image>();

        [SerializeField, Tooltip("Behind each picture, in the colour of the rarity.")]
        private Image[] _toyBacks = Array.Empty<Image>();

        [SerializeField, Tooltip("The egg that falls out.")]
        private RectTransform _egg;

        [SerializeField, Tooltip("Everything of the open egg. It covers the card.")]
        private Button _result;

        [SerializeField, Tooltip("The light behind the toy.")]
        private Image _rays;

        [SerializeField, Tooltip("The toy.")]
        private Image _toy;

        [SerializeField, Tooltip("Its name.")]
        private TMP_Text _toyName;

        [SerializeField, Tooltip("New, or shells instead.")]
        private TMP_Text _toyWords;

        [SerializeField, Tooltip("The shells for a toy that came twice.")]
        private GameObject _toyShells;

        [SerializeField, Tooltip("How many shells.")]
        private TMP_Text _toyShellCount;

        [SerializeField, Tooltip("Every text of the game.")]
        private UiTextAsset _texts;

        private readonly char[] _letters = new char[16];

        private GiftScreen _state;
        private IGiftMachine _gifts;
        private IItemCatalog _catalog;
        private ItemVisuals _visuals;
        private IRealTime _time;
        private IUiComfort _comfort;
        private ITuned<GiftTuning> _tuning;
        private ICommandRunner _commands;
        private TimedMotion _pop;
        private TimedMotion _toyPop;
        private Vector2 _machinePlace;
        private Vector2 _turnPlace;
        private Vector2 _eggPlace;
        private bool _wasOpen;
        private int _shownPay = -1;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _canvas != null && _raycaster != null && _back != null && _card != null
            && _close != null && _machine != null && _turn != null && _payIcon != null && _price != null
            && _payPictures.Length == 3 && Array.TrueForAll(_payPictures, picture => picture != null)
            && _stock.Length == 2 && Array.TrueForAll(_stock, text => text != null)
            && _chances.Length == 3 && Array.TrueForAll(_chances, text => text != null) && _found != null
            && _toys.Length > 0 && Array.TrueForAll(_toys, image => image != null)
            && _toyBacks.Length == _toys.Length && Array.TrueForAll(_toyBacks, image => image != null)
            && _egg != null && _result != null && _rays != null && _toy != null && _toyName != null && _toyWords != null
            && _toyShells != null && _toyShellCount != null && _texts != null;

        /// <summary>Connects the card.</summary>
        public void Bind(
            GiftScreen state, IGiftMachine gifts, IItemCatalog catalog, ItemVisuals visuals, IRealTime time,
            IUiComfort comfort, ITuned<GiftTuning> tuning, ICommandRunner commands)
        {
            if (catalog.Prizes.Count > _toys.Length)
            {
                throw new InvalidOperationException(
                    $"The gift card has {_toys.Length} places for {catalog.Prizes.Count} toys");
            }

            _state = state;
            _gifts = gifts;
            _catalog = catalog;
            _visuals = visuals;
            _time = time;
            _comfort = comfort;
            _tuning = tuning;
            _commands = commands;
            _machinePlace = _machine.anchoredPosition;
            _turnPlace = ((RectTransform)_turn.transform).anchoredPosition;
            _eggPlace = _egg.anchoredPosition;
            _canvas.enabled = _raycaster.enabled = false;
            _back.onClick.AddListener(OnBack);
            _close.onClick.AddListener(OnClose);
            _turn.onClick.AddListener(OnTurn);
            _result.onClick.AddListener(OnGoOn);
            _state.PageChanged += OnPageChanged;
            _gifts.TicketAdded += DrawValues;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_state == null) return;

            _back.onClick.RemoveListener(OnBack);
            _close.onClick.RemoveListener(OnClose);
            _turn.onClick.RemoveListener(OnTurn);
            _result.onClick.RemoveListener(OnGoOn);
            _state.PageChanged -= OnPageChanged;
            _gifts.TicketAdded -= DrawValues;
            _state = null;
        }

        /// <summary>Call once per frame. Costs nothing while the card is closed.</summary>
        public void LateTick()
        {
            bool isOpen = _state.IsOpen;
            if (_canvas.enabled != isOpen) _canvas.enabled = _raycaster.enabled = isOpen;
            if (isOpen && !_wasOpen) _pop = new TimedMotion(_time.RealTime, _comfort.IsCalm ? 0f : PopTime);
            _wasOpen = isOpen;
            if (!isOpen) return;

            double now = _time.RealTime;
            float progress = _pop.Progress(now);
            UiParts.Scale(_card, Mathf.LerpUnclamped(SmallestScale, 1f, Ease.OutBack(progress)));
            Color dark = _back.image.color;
            dark.a = BackAlpha * progress;
            if (_back.image.color != dark) _back.image.color = dark;

            DrawTurning();
            DrawResult(now);
            float shake = ShakeWidth * UiParts.Shake(new TimedMotion(_state.RejectedAt, ShakeTime).Progress(now));
            ((RectTransform)_turn.transform).anchoredPosition = _turnPlace + new Vector2(shake, 0f);
        }

        // The machine shakes, then the egg falls out of it and hops once.
        private void DrawTurning()
        {
            bool isTurning = _state.Page == GiftPage.Turning;
            float progress = _state.Progress;
            float shake = isTurning && !_comfort.IsCalm && progress < EggFallsAt
                ? Mathf.Sin(progress / EggFallsAt * 10f * Mathf.PI) * MachineTilt : 0f;
            _machine.localRotation = Quaternion.Euler(0f, 0f, shake);
            _machine.anchoredPosition = _machinePlace + new Vector2(0f, Mathf.Abs(shake));

            bool hasEgg = isTurning && progress >= EggFallsAt;
            UiParts.Show(_egg.gameObject, hasEgg);
            if (!hasEgg) return;

            float fall = (progress - EggFallsAt) / (1f - EggFallsAt);
            float height = fall < 0.6f ? 1f - fall / 0.6f * (fall / 0.6f) : 0.25f * UiParts.Hop((fall - 0.6f) / 0.4f);
            _egg.anchoredPosition = _eggPlace + new Vector2(0f, EggHeight * height);
        }

        private void DrawResult(double now)
        {
            bool isShown = _state.Page == GiftPage.Opened;
            UiParts.Show(_result.gameObject, isShown);
            UiParts.Show(_card.gameObject, !isShown);
            if (!isShown) return;

            UiParts.Scale(_toy.transform, Ease.OutBack(_toyPop.Progress(now)));
            if (!_comfort.IsCalm) _rays.transform.localRotation = Quaternion.Euler(0f, 0f, (float)(now * RaysTurn % 360d));
        }

        private void OnPageChanged(GiftPage page)
        {
            if (page == GiftPage.Opened) DrawToy();
            if (page != GiftPage.Closed) DrawValues();
        }

        private void DrawToy()
        {
            GiftInfo gift = _state.Gift;
            _toyPop = new TimedMotion(_time.RealTime, _comfort.IsCalm ? 0f : ToyTime);
            _toy.sprite = _visuals.TryGetDecor(gift.DecorId, out ItemVisuals.DecorVisual visual) ? visual.Icon : null;
            _toyName.text = _catalog.TryGetDecor(gift.DecorId, out DecorDef decor) ? decor.ShortName : "";
            _toyWords.text = _texts.Get(gift.IsNew ? UiTextId.GiftNew : UiTextId.GiftAgain);
            _rays.color = ColorOf(gift.Rarity);
            UiParts.Show(_toyShells, !gift.IsNew);
            _letters[0] = '+';
            _toyShellCount.SetCharArray(_letters, 0, 1 + MoneyFormat.WriteNumber(gift.Shells, _letters, 1));
        }

        // Only when something changed, so the words may be made anew. While the egg falls the grid must not tell what is in it.
        private void DrawValues()
        {
            GiftTuning tuning = _tuning.Value;
            int pay = _gifts.HasAll ? 3 : (int)_gifts.NextPay;
            UiParts.Show(_payIcon.gameObject, pay < 3);
            if (pay < 3) _payIcon.sprite = _payPictures[pay];
            _price.text = pay switch
            {
                0 => "1",
                1 => tuning.ShellsPerTurn.ToString(),
                2 => tuning.Price + "k",
                _ => _texts.Get(UiTextId.GiftAll),
            };
            if (_shownPay != pay)
            {
                _shownPay = pay;
                _turn.interactable = pay < 3;
            }

            _stock[0].text = _gifts.Tickets.ToString();
            _stock[1].text = _gifts.Shells + "/" + tuning.ShellsPerTurn;
            int rare = Mathf.RoundToInt(tuning.RareChance * 100f);
            int epic = Mathf.RoundToInt(tuning.EpicChance * 100f);
            _chances[0].text = string.Format(_texts.Get(UiTextId.GiftCommon), 100 - rare - epic);
            _chances[1].text = string.Format(_texts.Get(UiTextId.GiftRare), rare, _gifts.TurnsToRare);
            _chances[2].text = string.Format(_texts.Get(UiTextId.GiftEpic), epic, _gifts.TurnsToEpic);
            if (_state.Page != GiftPage.Turning) DrawToys();
        }

        private void DrawToys()
        {
            IReadOnlyList<DecorDef> prizes = _catalog.Prizes;
            _found.text = _gifts.FoundCount + "/" + prizes.Count;
            for (int i = 0; i < _toys.Length; i++)
            {
                bool isUsed = i < prizes.Count;
                UiParts.Show(_toyBacks[i].gameObject, isUsed);
                if (!isUsed) continue;

                bool hasIt = _gifts.HasFound(prizes[i].Id);
                _toys[i].sprite = _visuals.TryGetDecor(prizes[i].Id, out ItemVisuals.DecorVisual toy) ? toy.Icon : null;
                _toys[i].color = hasIt ? Color.white : Dark;
                Color back = ColorOf(prizes[i].Rarity);
                _toyBacks[i].color = hasIt ? back : Color.Lerp(back, Color.white, 0.55f);
            }
        }

        private static Color ColorOf(DecorRarity rarity) => RarityColors[Mathf.Clamp((int)rarity - 1, 0, 2)];

        private void OnBack() => _commands.Run(() =>
        {
            if (_state.Page == GiftPage.Ready) _state.Close();
            else _state.GoOn();
        });

        private void OnClose() => _commands.Run(_state.Close);

        private void OnTurn() => _commands.Run(_state.Push);

        private void OnGoOn() => _commands.Run(_state.GoOn);
    }
}
