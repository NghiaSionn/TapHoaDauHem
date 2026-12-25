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
    /// Draws the settings card and passes touches on to <see cref="Settings"/> and <see cref="SettingsScreen"/>. Rules:
    /// design/gdd/settings.md. Main thread only.
    /// </summary>
    /// <example><code>settingsView.LateTick(); // after PanelView</code></example>
    public sealed class SettingsView : GameView
    {
        // The look, in seconds, dp and parts of the screen.
        private const float PopTime = 0.2f;
        private const float BackAlpha = 0.6f;
        private const float SmallestScale = 0.9f;
        private const float RowHeight = 52f;

        [SerializeField, Tooltip("Over the computer panel. Off when there is nothing to see.")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Off when nothing here can be touched.")]
        private GraphicRaycaster _raycaster;

        [SerializeField, Tooltip("The dark sheet. A tap on it closes the card.")]
        private Button _back;

        [SerializeField, Tooltip("The card. Its height follows the rows.")]
        private RectTransform _card;

        [SerializeField, Tooltip("The part of the card with the settings.")]
        private GameObject _rows;

        [SerializeField, Tooltip("The part of the card with the question.")]
        private GameObject _question;

        [SerializeField, Tooltip("Closes the card.")]
        private Button _close;

        [SerializeField, Tooltip("How loud the music is.")]
        private Slider _music;

        [SerializeField, Tooltip("The note. A tap turns the music off and on.")]
        private Button _musicButton;

        [SerializeField, Tooltip("The line over the note while the music is off.")]
        private GameObject _musicOff;

        [SerializeField, Tooltip("How loud everything else is.")]
        private Slider _sound;

        [SerializeField, Tooltip("The speaker. A tap turns the sound off and on.")]
        private Button _soundButton;

        [SerializeField, Tooltip("The line over the speaker while the sound is off.")]
        private GameObject _soundOff;

        [SerializeField, Tooltip("The row that keeps the interface still.")]
        private Button _calm;

        [SerializeField, Tooltip("Its switch when it is on.")]
        private GameObject _calmOn;

        [SerializeField, Tooltip("The row for a big interface. It goes away when the screen has no room.")]
        private Button _big;

        [SerializeField, Tooltip("Its switch when it is on.")]
        private GameObject _bigOn;

        [SerializeField, Tooltip("Asks whether to start over.")]
        private Button _startOver;

        [SerializeField, Tooltip("Keeps the shop.")]
        private Button _no;

        [SerializeField, Tooltip("Starts over.")]
        private Button _yes;

        [SerializeField, Tooltip("Calm, big, start over, question, no, yes.")]
        private TMP_Text[] _words;

        [SerializeField, Tooltip("Every text of the game.")]
        private UiTextAsset _texts;

        // In the order of the words in the scene.
        private static readonly UiTextId[] Words =
        {
            UiTextId.Calm, UiTextId.Big, UiTextId.StartOver, UiTextId.StartOverQuestion, UiTextId.StartOverNo,
            UiTextId.StartOverYes,
        };

        private Settings _settings;
        private SettingsScreen _state;
        private ScreenMetrics _screen;
        private IRealTime _time;
        private ICommandRunner _commands;
        private TimedMotion _pop;
        private bool _wasOpen;
        private bool _hasBig = true;
        private float _fullHeight;
        private Vector2 _startOverPlace;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _canvas != null && _raycaster != null && _back != null && _card != null
            && _rows != null && _question != null && _close != null && _music != null && _musicButton != null
            && _musicOff != null && _sound != null && _soundButton != null && _soundOff != null && _calm != null
            && _calmOn != null && _big != null && _bigOn != null && _startOver != null && _no != null && _yes != null
            && _words != null && _words.Length == Words.Length && System.Array.TrueForAll(_words, text => text != null)
            && _texts != null;

        /// <summary>Connects the view.</summary>
        public void Bind(
            Settings settings, SettingsScreen state, ScreenMetrics screen, IRealTime time, ICommandRunner commands)
        {
            _settings = settings;
            _state = state;
            _screen = screen;
            _time = time;
            _commands = commands;
            _fullHeight = _card.sizeDelta.y;
            _startOverPlace = ((RectTransform)_startOver.transform).anchoredPosition;
            for (int i = 0; i < Words.Length; i++) _words[i].text = _texts.Get(Words[i]);
            foreach (Slider slider in new[] { _music, _sound })
            {
                slider.wholeNumbers = true;
                slider.minValue = 0f;
                slider.maxValue = Settings.VolumeSteps;
            }

            _canvas.enabled = _raycaster.enabled = false;
            DrawValues();
            _music.onValueChanged.AddListener(OnMusic);
            _sound.onValueChanged.AddListener(OnSound);
            _musicButton.onClick.AddListener(OnMusicButton);
            _soundButton.onClick.AddListener(OnSoundButton);
            _calm.onClick.AddListener(OnCalm);
            _big.onClick.AddListener(OnBig);
            _startOver.onClick.AddListener(OnStartOver);
            _no.onClick.AddListener(OnBack);
            _yes.onClick.AddListener(OnYes);
            _back.onClick.AddListener(OnClose);
            _close.onClick.AddListener(OnClose);
            _settings.Changed += DrawValues;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_state == null) return;

            _music.onValueChanged.RemoveListener(OnMusic);
            _sound.onValueChanged.RemoveListener(OnSound);
            _musicButton.onClick.RemoveListener(OnMusicButton);
            _soundButton.onClick.RemoveListener(OnSoundButton);
            _calm.onClick.RemoveListener(OnCalm);
            _big.onClick.RemoveListener(OnBig);
            _startOver.onClick.RemoveListener(OnStartOver);
            _no.onClick.RemoveListener(OnBack);
            _yes.onClick.RemoveListener(OnYes);
            _back.onClick.RemoveListener(OnClose);
            _close.onClick.RemoveListener(OnClose);
            _settings.Changed -= DrawValues;
            _state = null;
        }

        /// <summary>Draws the card. Call it once per frame.</summary>
        public void LateTick()
        {
            bool isOpen = _state.IsOpen;
            if (_canvas.enabled != isOpen) _canvas.enabled = _raycaster.enabled = isOpen;
            if (isOpen && !_wasOpen) _pop = new TimedMotion(_time.RealTime, _settings.IsCalm ? 0f : PopTime);
            _wasOpen = isOpen;
            if (!isOpen) return;

            bool isAsking = _state.Page != SettingsPage.Settings;
            UiParts.Show(_rows, !isAsking);
            UiParts.Show(_question, isAsking);
            PlaceRows();

            float progress = _pop.Progress(_time.RealTime);
            UiParts.Scale(_card, Mathf.LerpUnclamped(SmallestScale, 1f, Ease.OutBack(progress)));
            Color dark = _back.image.color;
            dark.a = BackAlpha * progress;
            if (_back.image.color != dark) _back.image.color = dark;
        }

        // Without the row for the big interface the card is shorter.
        private void PlaceRows()
        {
            bool hasBig = _screen.HasRoomForBig;
            if (hasBig == _hasBig) return;

            _hasBig = hasBig;
            UiParts.Show(_big.gameObject, hasBig);
            float missing = hasBig ? 0f : RowHeight;
            _card.sizeDelta = new Vector2(_card.sizeDelta.x, _fullHeight - missing);
            ((RectTransform)_startOver.transform).anchoredPosition = _startOverPlace + new Vector2(0f, missing);
        }

        private void DrawValues()
        {
            _music.SetValueWithoutNotify(_settings.MusicStep);
            _sound.SetValueWithoutNotify(_settings.SoundStep);
            UiParts.Show(_musicOff, _settings.MusicStep == 0);
            UiParts.Show(_soundOff, _settings.SoundStep == 0);
            UiParts.Show(_calmOn, _settings.IsCalm);
            UiParts.Show(_bigOn, _settings.IsBig);
        }

        private void OnMusic(float step) => _commands.Run(() => _settings.SetMusic(Mathf.RoundToInt(step)));

        private void OnSound(float step) => _commands.Run(() => _settings.SetSound(Mathf.RoundToInt(step)));

        private void OnMusicButton() => _commands.Run(_settings.ToggleMusic);

        private void OnSoundButton() => _commands.Run(_settings.ToggleSound);

        private void OnCalm() => _commands.Run(_settings.ToggleCalm);

        private void OnBig() => _commands.Run(_settings.ToggleBig);

        private void OnStartOver() => _commands.Run(_state.AskStartOver);

        private void OnBack() => _commands.Run(_state.GoBack);

        private void OnYes() => _commands.Run(_state.StartOver);

        private void OnClose() => _commands.Run(_state.Close);
    }
}
