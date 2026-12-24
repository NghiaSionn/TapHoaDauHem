using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>The numbers of the sound. Rules: design/gdd/asmr-audio.md, Tuning Knobs.</summary>
    /// <example><code>float bar = 4f * 60f / tuning.MusicBpm;</code></example>
    public sealed class AudioTuning
    {
        /// <summary>Creates the numbers. The asset in the game gives them.</summary>
        public AudioTuning(
            float musicBpm, float sfxDb, float uiDb, float alleyDb, float musicDb, float panelAlleyDb,
            float decorAlleyDb, float decorMusicDb, float loadFade, float returnFade, float switchFade, float panelFade,
            float runGap, float gapMin, float gapMax, float alleyPan, float shopPan, float pitchSpread,
            float volumeSpreadDb, float quietDb, float coinDelay, int maxVoices)
        {
            MusicBpm = musicBpm;
            SfxDb = sfxDb;
            UiDb = uiDb;
            AlleyDb = alleyDb;
            MusicDb = musicDb;
            PanelAlleyDb = panelAlleyDb;
            DecorAlleyDb = decorAlleyDb;
            DecorMusicDb = decorMusicDb;
            LoadFade = loadFade;
            ReturnFade = returnFade;
            SwitchFade = switchFade;
            PanelFade = panelFade;
            RunGap = runGap;
            GapMin = gapMin;
            GapMax = gapMax;
            AlleyPan = alleyPan;
            ShopPan = shopPan;
            PitchSpread = pitchSpread;
            VolumeSpreadDb = volumeSpreadDb;
            QuietDb = quietDb;
            CoinDelay = coinDelay;
            MaxVoices = maxVoices;
        }

        /// <summary>Beats of the music in one minute. All three pieces share it.</summary>
        public float MusicBpm { get; }

        /// <summary>Level of the shop.</summary>
        public float SfxDb { get; }

        /// <summary>Level of the UI.</summary>
        public float UiDb { get; }

        /// <summary>Level of the alley.</summary>
        public float AlleyDb { get; }

        /// <summary>Level of the music.</summary>
        public float MusicDb { get; }

        /// <summary>Added to the alley while the panel is open.</summary>
        public float PanelAlleyDb { get; }

        /// <summary>Added to the alley while decorating.</summary>
        public float DecorAlleyDb { get; }

        /// <summary>Added to the music while decorating.</summary>
        public float DecorMusicDb { get; }

        /// <summary>The alley and the music come in after loading. Seconds.</summary>
        public float LoadFade { get; }

        /// <summary>They come in after the app was away. Seconds.</summary>
        public float ReturnFade { get; }

        /// <summary>A mute switch. Seconds.</summary>
        public float SwitchFade { get; }

        /// <summary>The alley goes down when the panel opens. Seconds.</summary>
        public float PanelFade { get; }

        /// <summary>A longer break than this starts the scale again. Seconds of game time.</summary>
        public float RunGap { get; }

        /// <summary>Shortest time between two sounds of the alley. Seconds of game time.</summary>
        public float GapMin { get; }

        /// <summary>Longest time between two sounds of the alley. Seconds of game time.</summary>
        public float GapMax { get; }

        /// <summary>How far left or right a sound of the alley may be, 0 to 1.</summary>
        public float AlleyPan { get; }

        /// <summary>How far left or right a sound at the edge of the screen is, 0 to 1.</summary>
        public float ShopPan { get; }

        /// <summary>Random pitch of a sound that is no note. 0.03 is 3% up or down.</summary>
        public float PitchSpread { get; }

        /// <summary>Random level, up or down.</summary>
        public float VolumeSpreadDb { get; }

        /// <summary>Added to a box that is put down and to a unit that a customer takes.</summary>
        public float QuietDb { get; }

        /// <summary>From the bell of the till to its coins. Seconds.</summary>
        public float CoinDelay { get; }

        /// <summary>The most sounds at once, without the background. Read once, when the game starts.</summary>
        public int MaxVoices { get; }

        /// <summary>Adds a problem for each number that breaks the game or is outside its safe range.</summary>
        /// <example><code>AudioTuning.Check(asset.Read(), asset.name, problems);</code></example>
        public static void Check(AudioTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // Safe ranges: Tuning Knobs of the GDD, and the tempo of rule 13. Levels may move by 6 dB. Unity cannot
            // play louder than the file, so no level is above 0.
            check.Number("music bpm", tuning.MusicBpm, 30f, 240f, 70f, 85f);
            check.Number("sfx level", tuning.SfxDb, -60f, 0f, -6f, 0f);
            check.Number("ui level", tuning.UiDb, -60f, 0f, -10f, 0f);
            check.Number("alley level", tuning.AlleyDb, -60f, 0f, -20f, -8f);
            check.Number("music level", tuning.MusicDb, -60f, 0f, -24f, -12f);
            check.Number("panel alley change", tuning.PanelAlleyDb, -60f, 0f, -9f, 0f);
            check.Number("decor alley change", tuning.DecorAlleyDb, -60f, 0f, -12f, 0f);
            check.Number("decor music change", tuning.DecorMusicDb, -60f, 0f, -9f, 0f);
            check.Number("load fade", tuning.LoadFade, 0f, 10f, 0.1f, 3f);
            check.Number("return fade", tuning.ReturnFade, 0f, 10f, 0.1f, 3f);
            check.Number("switch fade", tuning.SwitchFade, 0f, 10f, 0.1f, 3f);
            check.Number("panel fade", tuning.PanelFade, 0f, 10f, 0.1f, 3f);
            check.Number("run gap", tuning.RunGap, 0f, 10f, 0.3f, 1f);
            check.Number("shortest alley gap", tuning.GapMin, 0.1f, 600f, 8f, 60f);
            check.Number("longest alley gap", tuning.GapMax, tuning.GapMin, 600f, 8f, 60f);
            check.Number("alley pan", tuning.AlleyPan, 0f, 1f, 0f, 0.8f);
            check.Number("shop pan", tuning.ShopPan, 0f, 1f, 0f, 0.5f);
            check.Number("pitch spread", tuning.PitchSpread, 0f, 0.5f, 0f, 0.06f);
            check.Number("volume spread", tuning.VolumeSpreadDb, 0f, 12f, 0f, 3f);
            check.Number("quiet change", tuning.QuietDb, -60f, 0f, -12f, 0f);
            check.Number("coin delay", tuning.CoinDelay, 0f, 2f, 0.05f, 0.3f);
            check.Number("most voices", tuning.MaxVoices, 1f, 28f, 16f, 28f);
        }
    }
}
