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
    /// The book of the shop: the people who help, the door that somebody knocks at, and the packaging of long ago. The
    /// shop goes on behind it. Rules: design/gdd/helpers.md and design/gdd/shop-level.md. Main thread only.
    /// </summary>
    /// <example><code>bookView.LateTick(); // once per frame</code></example>
    public sealed class BookView : GameView
    {
        // Seconds, degrees, dp and parts of the way.
        private const float PopTime = 0.2f;
        private const float BackAlpha = 0.6f;
        private const float SmallestScale = 0.9f;
        private const float FaceTime = 0.35f;
        private const float ShakeTime = 0.35f;
        private const float ShakeWidth = 8f;
        private const float DoorTilt = 5f;
        private const float RaysTurn = 24f;
        private const int KnockCount = 3;

        // Three knocks, then a shadow comes up behind the door.
        private const float ShadowAt = 0.6f;

        private static readonly Color Dark = new Color(0.29f, 0.19f, 0.14f, 0.3f);
        private static readonly Color Shadow = new Color(0.16f, 0.11f, 0.1f, 1f);
        private static readonly Color Plain = new Color32(0xF3, 0xDD, 0xB4, 0xFF);
        private static readonly Color Working = new Color32(0x7F, 0xC7, 0x6B, 0xFF);

        private static readonly Color Skilled = new Color32(0xF2, 0x8C, 0x28, 0xFF);

        [SerializeField, Tooltip("Over the computer panel. Off when there is nothing to see.")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Off when nothing here can be touched.")]
        private GraphicRaycaster _raycaster;

        [SerializeField, Tooltip("The dark sheet. A tap closes the book.")]
        private Button _back;

        [SerializeField, Tooltip("The page of the book.")]
        private RectTransform _card;

        [SerializeField, Tooltip("Closes the book.")]
        private Button _close;

        [SerializeField, Tooltip("Over the people.")]
        private TMP_Text _peopleTitle;

        [SerializeField, Tooltip("One for each person, in the order of the numbers of the helpers.")]
        private Cell[] _people = Array.Empty<Cell>();

        [SerializeField, Tooltip("Over the old packaging.")]
        private TMP_Text _oldTitle;

        [SerializeField, Tooltip("One for each old packaging.")]
        private Cell[] _packaging = Array.Empty<Cell>();

        [SerializeField, Tooltip("Lets somebody knock.")]
        private Button _knock;

        [SerializeField, Tooltip("The words on that button.")]
        private TMP_Text _knockWords;

        [SerializeField, Tooltip("What it costs, or why nobody comes.")]
        private TMP_Text _price;

        [SerializeField, Tooltip("The chance of a star.")]
        private TMP_Text _chance;

        [SerializeField, Tooltip("Everything at the door. It covers the page. A tap goes on.")]
        private Button _scene;

        [SerializeField, Tooltip("The door.")]
        private RectTransform _door;

        [SerializeField, Tooltip("The light behind the person.")]
        private Image _rays;

        [SerializeField, Tooltip("The person. A dark shape until the door is open.")]
        private Image _face;

        [SerializeField, Tooltip("The name.")]
        private TMP_Text _name;

        [SerializeField, Tooltip("What the person says.")]
        private TMP_Text _line;

        [SerializeField, Tooltip("Every text of the game.")]
        private UiTextAsset _texts;

        private ShopBook _state;
        private IHelpers _helpers;
        private IOldPackaging _old;
        private IItemCatalog _catalog;
        private IRealTime _time;
        private IUiComfort _comfort;
        private ITuned<LevelTuning> _tuning;
        private ICommandRunner _commands;
        private TimedMotion _pop;
        private TimedMotion _facePop;
        private Vector2 _knockPlace;
        private bool _wasOpen;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _canvas != null && _raycaster != null && _back != null && _card != null
            && _close != null && _peopleTitle != null && _people.Length > 0 && Array.TrueForAll(_people, cell => cell.IsComplete && cell.Skill.Length > 0)
            && _oldTitle != null && _packaging.Length > 0 && Array.TrueForAll(_packaging, cell => cell.IsComplete)
            && _knock != null && _knockWords != null && _price != null && _chance != null && _scene != null
            && _door != null && _rays != null && _face != null && _name != null && _line != null && _texts != null;

        /// <summary>Connects the book.</summary>
        /// <param name="goods">For the pictures of the old packaging.</param>
        public void Bind(
            ShopBook state, IHelpers helpers, IOldPackaging old, IItemCatalog catalog,
            IReadOnlyList<GoodModel> goods, IRealTime time, IUiComfort comfort, ITuned<LevelTuning> tuning,
            ICommandRunner commands)
        {
            if (helpers.All.Count > _people.Length || old.All.Count > _packaging.Length)
            {
                throw new InvalidOperationException(
                    $"The book has {_people.Length} faces for {helpers.All.Count} people and {_packaging.Length} places "
                    + $"for {old.All.Count} old packagings");
            }

            _state = state;
            _helpers = helpers;
            _old = old;
            _catalog = catalog;
            _time = time;
            _comfort = comfort;
            _tuning = tuning;
            _commands = commands;
            _knockPlace = ((RectTransform)_knock.transform).anchoredPosition;
            _canvas.enabled = _raycaster.enabled = false;
            _peopleTitle.text = _texts.Get(UiTextId.HelpersTitle);
            _oldTitle.text = _texts.Get(UiTextId.OldPackagingTitle);
            for (int i = 0; i < old.All.Count; i++) _packaging[i].Icon.sprite = GoodModel.Find(goods, old.All[i]).OldIcon;
            for (int i = 0; i < _people.Length; i++) UiParts.Show(_people[i].Button.gameObject, i < helpers.All.Count);
            for (int i = 0; i < _packaging.Length; i++) UiParts.Show(_packaging[i].Button.gameObject, i < old.All.Count);
            _back.onClick.AddListener(OnClose);
            _close.onClick.AddListener(OnClose);
            _knock.onClick.AddListener(OnKnock);
            _scene.onClick.AddListener(OnGoOn);
            for (int i = 0; i < helpers.All.Count; i++)
            {
                string id = helpers.All[i].Id;
                _people[i].Button.onClick.AddListener(() => _commands.Run(() => _state.TapPerson(id)));
            }

            for (int i = 0; i < old.All.Count; i++)
            {
                string id = old.All[i];
                _packaging[i].Button.onClick.AddListener(() => _commands.Run(() => _state.TapPackaging(id)));
            }

            _state.PageChanged += OnPageChanged;
            _helpers.ShiftChanged += Draw;
            _old.Changed += Draw;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_state == null) return;

            _back.onClick.RemoveListener(OnClose);
            _close.onClick.RemoveListener(OnClose);
            _knock.onClick.RemoveListener(OnKnock);
            _scene.onClick.RemoveListener(OnGoOn);
            foreach (Cell cell in _people) cell.Button.onClick.RemoveAllListeners();
            foreach (Cell cell in _packaging) cell.Button.onClick.RemoveAllListeners();
            _state.PageChanged -= OnPageChanged;
            _helpers.ShiftChanged -= Draw;
            _old.Changed -= Draw;
            _state = null;
        }

        /// <summary>Call once per frame. Costs nothing while the book is closed.</summary>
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

            bool isAtDoor = _state.Page != BookPage.Open;
            UiParts.Show(_scene.gameObject, isAtDoor);
            UiParts.Show(_card.gameObject, !isAtDoor);
            if (isAtDoor) DrawDoor(now);

            float shake = ShakeWidth * UiParts.Shake(new TimedMotion(_state.RejectedAt, ShakeTime).Progress(now));
            ((RectTransform)_knock.transform).anchoredPosition = _knockPlace + new Vector2(shake, 0f);
        }

        // Three knocks, a shadow, and then the person.
        private void DrawDoor(double now)
        {
            bool isMet = _state.Page == BookPage.Met;
            UiParts.Show(_door.gameObject, !isMet);
            UiParts.Show(_rays.gameObject, isMet);
            UiParts.Show(_name.gameObject, isMet);
            UiParts.Show(_line.gameObject, isMet);
            if (isMet)
            {
                UiParts.Show(_face.gameObject, true);
                if (_face.color != Color.white) _face.color = Color.white;
                UiParts.Scale(_face.transform, Ease.OutBack(_facePop.Progress(now)));
                if (!_comfort.IsCalm) _rays.transform.localRotation = Quaternion.Euler(0f, 0f, (float)(now * RaysTurn % 360d));
                return;
            }

            float progress = _state.Progress;
            float knock = progress / ShadowAt * KnockCount;
            float tilt = progress < ShadowAt && !_comfort.IsCalm
                ? DoorTilt * UiParts.Shake(Mathf.Clamp01((knock - Mathf.Floor(knock)) * 1.6f)) : 0f;
            _door.localRotation = Quaternion.Euler(0f, 0f, tilt);

            float shadow = Mathf.Clamp01((progress - ShadowAt) / (1f - ShadowAt));
            UiParts.Show(_face.gameObject, shadow > 0f);
            _face.color = new Color(Shadow.r, Shadow.g, Shadow.b, shadow);
            UiParts.Scale(_face.transform, Mathf.Lerp(0.5f, 0.72f, shadow));
        }

        private void OnPageChanged(BookPage page)
        {
            if (page == BookPage.Knocking)
            {
                HelperDef person = _state.Person;
                _face.sprite = _people[IndexOf(person)].Icon.sprite;
                _name.text = person.IsStar
                    ? person.ShortName + "\n<size=60%>" + _texts.Get(UiTextId.StarName) + "</size>" : person.ShortName;
                _line.text = person.Line;
            }

            if (page == BookPage.Met) _facePop = new TimedMotion(_time.RealTime, _comfort.IsCalm ? 0f : FaceTime);
            if (page == BookPage.Open) Draw();
        }

        // Only when something changed, so the words may be made anew.
        private void Draw()
        {
            if (_state.Page != BookPage.Open) return;

            for (int i = 0; i < _helpers.All.Count; i++)
            {
                HelperDef person = _helpers.All[i];
                bool isKnown = _helpers.Knows(person.Id);
                HelperRole role = _helpers.RoleOf(person.Id);
                Cell cell = _people[i];
                cell.Button.interactable = isKnown;
                cell.Icon.color = isKnown ? Color.white : Dark;
                cell.Back.color = role != HelperRole.Resting ? Working : Plain;
                cell.Name.text = isKnown ? person.ShortName : "?";
                cell.State.text = isKnown ? _texts.Get(WordFor(role)) : "";
                UiParts.Show(cell.Mark, person.IsStar);
                int skill = _helpers.SkillOf(person.Id);
                for (int point = 0; point < cell.Skill.Length; point++)
                {
                    UiParts.Show(cell.Skill[point].gameObject, isKnown);
                    cell.Skill[point].color = point < skill ? Skilled : Dark;
                }
            }

            for (int i = 0; i < _old.All.Count; i++)
            {
                string id = _old.All[i];
                bool hasIt = _old.Has(id);
                bool isOn = _old.IsOn(id);
                Cell cell = _packaging[i];
                cell.Button.interactable = hasIt;
                cell.Icon.color = hasIt ? Color.white : Dark;
                cell.Back.color = isOn ? Working : Plain;
                cell.Name.text = hasIt && _catalog.TryGetGood(id, out GoodDef good) ? good.ShortName : "?";
                cell.State.text = "";
                UiParts.Show(cell.Mark, isOn);
            }

            DrawKnock();
        }

        private static UiTextId WordFor(HelperRole role) => role switch
        {
            HelperRole.Counter => UiTextId.AtCounter,
            HelperRole.Shelves => UiTextId.AtShelves,
            HelperRole.Orders => UiTextId.AtOrders,
            HelperRole.Floor => UiTextId.AtFloor,
            _ => UiTextId.Resting,
        };

        private void DrawKnock()
        {
            KnockAnswer answer = _helpers.CanKnock();
            _knockWords.text = _texts.Get(answer == KnockAnswer.AllKnown ? UiTextId.KnockAll : UiTextId.KnockButton);
            _knock.interactable = answer != KnockAnswer.AllKnown && answer != KnockAnswer.NotYet;
            _price.text = answer switch
            {
                KnockAnswer.AllKnown => _helpers.KnownCount + "/" + _helpers.All.Count,
                KnockAnswer.NotYet => string.Format(_texts.Get(UiTextId.LevelNeeded), _tuning.Value.KnockLevel),
                _ => _helpers.NextPrice == 0 ? _texts.Get(UiTextId.KnockFree) : _helpers.NextPrice + "k",
            };
            _chance.text = answer == KnockAnswer.AllKnown ? ""
                : _helpers.KnocksToStar == 0 ? _texts.Get(UiTextId.KnockPlain)
                : _helpers.StarChance >= 1f ? _texts.Get(UiTextId.KnockSure)
                : string.Format(
                    _texts.Get(UiTextId.KnockChance), Mathf.RoundToInt(_helpers.StarChance * 100f), _helpers.KnocksToStar);
        }

        private int IndexOf(HelperDef person)
        {
            for (int i = 0; i < _helpers.All.Count; i++)
            {
                if (_helpers.All[i] == person) return i;
            }

            return 0;
        }

        private void OnClose() => _commands.Run(_state.Close);

        private void OnKnock() => _commands.Run(_state.Knock);

        private void OnGoOn() => _commands.Run(_state.GoOn);

        /// <summary>One face or one packaging.</summary>
        [Serializable]
        private struct Cell
        {
            [Tooltip("The whole cell.")]
            public Button Button;

            [Tooltip("Behind the picture.")]
            public Image Back;

            [Tooltip("The picture.")]
            public Image Icon;

            [Tooltip("Under it.")]
            public TMP_Text Name;

            [Tooltip("Under the name.")]
            public TMP_Text State;

            [Tooltip("The star of a person, or the tick of a packaging.")]
            public GameObject Mark;

            [Tooltip("The points of skill of a person. Empty for a packaging.")]
            public Image[] Skill;

            public bool IsComplete =>
                Button != null && Back != null && Icon != null && Name != null && State != null && Mark != null;
        }
    }
}
