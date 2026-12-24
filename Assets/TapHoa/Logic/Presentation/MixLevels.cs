using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>What the levels depend on in this frame.</summary>
    /// <example><code>levels.Tick(new MixFlags(isPanelOpen, isDecorating, isMusicOn, isSoundOn), realDelta);</code></example>
    public readonly struct MixFlags
    {
        /// <summary>The computer panel is open.</summary>
        public readonly bool IsPanelOpen;

        /// <summary>The player decorates.</summary>
        public readonly bool IsDecorating;

        /// <summary>The switch for the music.</summary>
        public readonly bool IsMusicOn;

        /// <summary>The switch for everything else.</summary>
        public readonly bool IsSoundOn;

        /// <summary>Creates the flags.</summary>
        public MixFlags(bool isPanelOpen, bool isDecorating, bool isMusicOn, bool isSoundOn)
        {
            IsPanelOpen = isPanelOpen;
            IsDecorating = isDecorating;
            IsMusicOn = isMusicOn;
            IsSoundOn = isSoundOn;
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

        /// <summary>Creates the levels with the switches already where they are, so nothing fades at the start.</summary>
        public MixLevels(
            ITuned<AudioTuning> tuning, ITuned<SharedTuning> shared, bool isMusicOn, bool isSoundOn)
        {
            _tuning = tuning;
            _shared = shared;
            _music = isMusicOn ? 1f : 0f;
            _sound = isSoundOn ? 1f : 0f;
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
            Move(ref _fadeIn, true, _fadeTime, realDelta);
            Move(ref _panel, flags.IsPanelOpen, tuning.PanelFade, realDelta);
            Move(ref _decor, flags.IsDecorating, _shared.Value.DecorTransitionTime, realDelta);
            Move(ref _music, flags.IsMusicOn, tuning.SwitchFade, realDelta);
            Move(ref _sound, flags.IsSoundOn, tuning.SwitchFade, realDelta);
        }

        /// <summary>True when the switch of the group is off and its fade is over.</summary>
        public bool IsMuted(SoundGroup group) => SwitchOf(group) <= 0f;

        /// <summary>The level of the group, from <see cref="Decibels.Silence"/> to 0.</summary>
        public float Db(SoundGroup group)
        {
            AudioTuning tuning = _tuning.Value;
            float gain = SwitchOf(group);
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

        private float SwitchOf(SoundGroup group) => group == SoundGroup.Music ? _music : _sound;

        private static void Move(ref float value, bool isOn, float seconds, float delta)
        {
            float way = seconds <= 0f ? 1f : delta / seconds;
            value = isOn ? Math.Min(value + way, 1f) : Math.Max(value - way, 0f);
        }
    }

    /// <summary>The two mute switches, which the phone remembers. Rules: design/gdd/asmr-audio.md, rule 2.</summary>
    /// <example><code>switches.SetMusic(!switches.IsMusicOn);</code></example>
    public interface IAudioSwitches
    {
        /// <summary>True until the player turns the music off.</summary>
        bool IsMusicOn { get; }

        /// <summary>True until the player turns off everything else.</summary>
        bool IsSoundOn { get; }

        /// <summary>Turns the music on or off and remembers it.</summary>
        void SetMusic(bool isOn);

        /// <summary>Turns every other sound on or off and remembers it.</summary>
        void SetSound(bool isOn);
    }
}
