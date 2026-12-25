using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>What the levels depend on in this frame.</summary>
    /// <example><code>levels.Tick(new MixFlags(isPanelOpen, isDecorating, musicGain, soundGain), realDelta);</code></example>
    public readonly struct MixFlags
    {
        /// <summary>The computer panel is open.</summary>
        public readonly bool IsPanelOpen;

        /// <summary>The player decorates.</summary>
        public readonly bool IsDecorating;

        /// <summary>How loud the player wants the music, 0 to 1.</summary>
        public readonly float MusicGain;

        /// <summary>How loud the player wants everything else, 0 to 1.</summary>
        public readonly float SoundGain;

        /// <summary>Creates the flags.</summary>
        public MixFlags(bool isPanelOpen, bool isDecorating, float musicGain, float soundGain)
        {
            IsPanelOpen = isPanelOpen;
            IsDecorating = isDecorating;
            MusicGain = musicGain;
            SoundGain = soundGain;
        }
    }

    /// <summary>The level of each group. Rules: design/gdd/asmr-audio.md, rules 1, 2 and 14.</summary>
    /// <remarks>Every fade runs in real time, because decorating stops the game clock.</remarks>
    /// <example><code>mixer.SetFloat("AlleyVolume", levels.Db(SoundGroup.Alley));</code></example>
    public sealed class MixLevels
    {
        private readonly ITuned<AudioTuning> _tuning;
        private readonly ITuned<SharedTuning> _shared;

        private float _fadeTime;
        private float _fadeIn;
        private float _panel;
        private float _decor;
        private float _music;
        private float _sound;

        /// <summary>Creates the levels already as loud as the player wants, so nothing fades at the start.</summary>
        public MixLevels(
            ITuned<AudioTuning> tuning, ITuned<SharedTuning> shared, float musicGain, float soundGain)
        {
            _tuning = tuning;
            _shared = shared;
            _music = musicGain;
            _sound = soundGain;
        }

        /// <summary>Lets the alley and the music come in from silence.</summary>
        public void StartFadeIn(float seconds)
        {
            _fadeIn = 0f;
            _fadeTime = seconds;
        }

        /// <summary>Moves every fade on.</summary>
        public void Tick(in MixFlags flags, float realDelta)
        {
            AudioTuning tuning = _tuning.Value;
            Move(ref _fadeIn, 1f, _fadeTime, realDelta);
            Move(ref _panel, flags.IsPanelOpen ? 1f : 0f, tuning.PanelFade, realDelta);
            Move(ref _decor, flags.IsDecorating ? 1f : 0f, _shared.Value.DecorTransitionTime, realDelta);
            Move(ref _music, flags.MusicGain, tuning.SwitchFade, realDelta);
            Move(ref _sound, flags.SoundGain, tuning.SwitchFade, realDelta);
        }

        /// <summary>True when the group is turned down to nothing and its fade is over.</summary>
        public bool IsMuted(SoundGroup group) => GainOf(group) <= 0f;

        /// <summary>The level of the group, from <see cref="Decibels.Silence"/> to 0.</summary>
        public float Db(SoundGroup group)
        {
            AudioTuning tuning = _tuning.Value;
            float gain = GainOf(group);
            float level = tuning.SfxDb;
            switch (group)
            {
                case SoundGroup.Ui:
                    level = tuning.UiDb;
                    break;
                case SoundGroup.Alley:
                    level = tuning.AlleyDb + tuning.PanelAlleyDb * _panel + tuning.DecorAlleyDb * _decor;
                    gain *= _fadeIn;
                    break;
                case SoundGroup.Music:
                    level = tuning.MusicDb + tuning.DecorMusicDb * _decor;
                    gain *= _fadeIn;
                    break;
            }

            return Math.Max(level + Decibels.FromGain(gain), Decibels.Silence);
        }

        private float GainOf(SoundGroup group) => group == SoundGroup.Music ? _music : _sound;

        private static void Move(ref float value, float goal, float seconds, float delta)
        {
            float way = seconds <= 0f ? 1f : delta / seconds;
            value = goal > value ? Math.Min(value + way, goal) : Math.Max(value - way, goal);
        }
    }
}
