using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the sound, for the designer. Values and safe ranges: design/gdd/asmr-audio.md, Tuning Knobs.
    /// </summary>
    /// <example><code>AudioTuning numbers = audioTuning.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Audio Tuning")]
    public sealed class AudioTuningAsset : TuningAsset<AudioTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [SerializeField, Range(40f, 160f), Tooltip("Tempo of all three pieces of music.")]
        private float _musicBpm = 80f;

        [SerializeField, Range(-40f, 0f), Tooltip("Level of the shop. dB.")]
        private float _sfxDb;

        [SerializeField, Range(-40f, 0f), Tooltip("Level of the UI. dB.")]
        private float _uiDb = -4f;

        [SerializeField, Range(-40f, 0f), Tooltip("Level of the alley. dB.")]
        private float _alleyDb = -14f;

        [SerializeField, Range(-40f, 0f), Tooltip("Level of the music. dB.")]
        private float _musicDb = -18f;

        [SerializeField, Range(-20f, 0f), Tooltip("Added to the alley while the panel is open. dB.")]
        private float _panelAlleyDb = -3f;

        [SerializeField, Range(-20f, 0f), Tooltip("Added to the alley while decorating. dB.")]
        private float _decorAlleyDb = -6f;

        [SerializeField, Range(-20f, 0f), Tooltip("Added to the music while decorating. dB.")]
        private float _decorMusicDb = -3f;

        [SerializeField, Range(0f, 5f), Tooltip("The alley and the music come in after loading. Seconds.")]
        private float _loadFade = 1.5f;

        [SerializeField, Range(0f, 5f), Tooltip("They come in after the app was away. Seconds.")]
        private float _returnFade = 0.5f;

        [SerializeField, Range(0f, 5f), Tooltip("A mute switch. Seconds.")]
        private float _switchFade = 0.3f;

        [SerializeField, Range(0f, 5f), Tooltip("The alley goes down when the panel opens. Seconds.")]
        private float _panelFade = 0.2f;

        [SerializeField, Range(0f, 3f), Tooltip("A longer break than this starts the scale again. Seconds.")]
        private float _runGap = 0.5f;

        [SerializeField, Range(1f, 120f), Tooltip("Shortest time between two sounds of the alley. Seconds.")]
        private float _gapMin = 12f;

        [SerializeField, Range(1f, 120f), Tooltip("Longest time between two sounds of the alley. Seconds.")]
        private float _gapMax = 30f;

        [SerializeField, Range(0f, 1f), Tooltip("How far left or right a sound of the alley may be.")]
        private float _alleyPan = 0.6f;

        [SerializeField, Range(0f, 1f), Tooltip("How far left or right a sound at the edge of the screen is.")]
        private float _shopPan = 0.3f;

        [SerializeField, Range(0f, 0.2f), Tooltip("Random pitch, up or down. 0.03 is 3%. Notes keep their pitch.")]
        private float _pitchSpread = 0.03f;

        [SerializeField, Range(0f, 6f), Tooltip("Random level, up or down. dB.")]
        private float _volumeSpreadDb = 1.5f;

        [SerializeField, Range(-20f, 0f)]
        [Tooltip("Added to a box that is put down and to a unit that a customer takes. dB.")]
        private float _quietDb = -6f;

        [SerializeField, Range(0f, 1f), Tooltip("From the bell of the till to its coins. Seconds.")]
        private float _coinDelay = 0.12f;

        [SerializeField, Range(1, 28), Tooltip("The most sounds at once, without the background. Read when the game starts.")]
        private int _maxVoices = 24;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => AudioTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override AudioTuning Read() => new AudioTuning(
            _musicBpm, _sfxDb, _uiDb, _alleyDb, _musicDb, _panelAlleyDb, _decorAlleyDb, _decorMusicDb, _loadFade,
            _returnFade, _switchFade, _panelFade, _runGap, _gapMin, _gapMax, _alleyPan, _shopPan, _pitchSpread,
            _volumeSpreadDb, _quietDb, _coinDelay, _maxVoices);
    }
}
