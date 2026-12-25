using System;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Numbers that the device remembers outside of the save file, so they outlive a broken file and a new shop.
    /// </summary>
    /// <example><code>int step = store.Read("audio_music_step", 10);</code></example>
    public interface ISettingsStore
    {
        /// <summary>Returns the number, or <paramref name="fallback"/> when there is none.</summary>
        int Read(string key, int fallback);

        /// <summary>Remembers the number. Never throws: a full device just forgets it.</summary>
        void Write(string key, int value);
    }

    /// <summary>
    /// Everything the player can set. Each change works at once and is remembered. Rules: design/gdd/settings.md,
    /// rules 3 to 5 and 8. Main thread only.
    /// </summary>
    /// <example><code>
    /// settings.SetMusic(3);
    /// settings.ToggleMusic(); // off, and again: back to 3
    /// </code></example>
    public sealed class Settings : IUiComfort
    {
        /// <summary>The highest step of a volume. 0 is silent.</summary>
        public const int VolumeSteps = 10;

        /// <summary>The switch of older games. 0 when the music was off.</summary>
        public const string OldMusicKey = "audio_music_on";

        /// <summary>The switch of older games. 0 when every other sound was off.</summary>
        public const string OldSoundKey = "audio_sound_on";

        /// <summary>The step of the music.</summary>
        public const string MusicKey = "audio_music_step";

        /// <summary>The step of every other sound.</summary>
        public const string SoundKey = "audio_sound_step";

        /// <summary>1 while things keep still.</summary>
        public const string CalmKey = "ui_calm";

        /// <summary>1 while the interface is big.</summary>
        public const string BigKey = "ui_big";

        private readonly ISettingsStore _store;

        // Where the sound goes when it is switched on again.
        private int _musicBefore;
        private int _soundBefore;

        /// <summary>Reads what the device remembers.</summary>
        public Settings(ISettingsStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            MusicStep = ReadStep(MusicKey, OldMusicKey);
            SoundStep = ReadStep(SoundKey, OldSoundKey);
            _musicBefore = MusicStep > 0 ? MusicStep : VolumeSteps;
            _soundBefore = SoundStep > 0 ? SoundStep : VolumeSteps;
            IsCalm = _store.Read(CalmKey, 0) != 0;
            IsBig = _store.Read(BigKey, 0) != 0;
        }

        /// <summary>How loud the music is, 0 to <see cref="VolumeSteps"/>.</summary>
        public int MusicStep { get; private set; }

        /// <summary>How loud every other sound is, 0 to <see cref="VolumeSteps"/>.</summary>
        public int SoundStep { get; private set; }

        /// <summary>The factor for the music, 0 to 1.</summary>
        public float MusicGain => GainOf(MusicStep);

        /// <summary>The factor for every other sound, 0 to 1.</summary>
        public float SoundGain => GainOf(SoundStep);

        /// <inheritdoc/>
        public bool IsCalm { get; private set; }

        /// <inheritdoc/>
        public bool IsBig { get; private set; }

        /// <summary>Something was set to another value.</summary>
        public event Action Changed;

        /// <summary>Returns the factor of a step. The square makes the steps sound about equally far apart.</summary>
        /// <example><code>Settings.GainOf(5); // 0.25</code></example>
        public static float GainOf(int step)
        {
            float share = (float)step / VolumeSteps;
            return share * share;
        }

        /// <summary>Sets the music. A step out of range counts as the nearest one.</summary>
        public void SetMusic(int step)
        {
            step = Math.Clamp(step, 0, VolumeSteps);
            if (step == MusicStep) return;

            MusicStep = step;
            if (step > 0) _musicBefore = step;
            Remember(MusicKey, step);
        }

        /// <summary>Sets every other sound. A step out of range counts as the nearest one.</summary>
        public void SetSound(int step)
        {
            step = Math.Clamp(step, 0, VolumeSteps);
            if (step == SoundStep) return;

            SoundStep = step;
            if (step > 0) _soundBefore = step;
            Remember(SoundKey, step);
        }

        /// <summary>Turns the music off, or back to where it was.</summary>
        public void ToggleMusic() => SetMusic(MusicStep > 0 ? 0 : _musicBefore);

        /// <summary>Turns every other sound off, or back to where it was.</summary>
        public void ToggleSound() => SetSound(SoundStep > 0 ? 0 : _soundBefore);

        /// <summary>Switches <see cref="IsCalm"/>.</summary>
        public void ToggleCalm()
        {
            IsCalm = !IsCalm;
            Remember(CalmKey, IsCalm ? 1 : 0);
        }

        /// <summary>Switches <see cref="IsBig"/>.</summary>
        public void ToggleBig()
        {
            IsBig = !IsBig;
            Remember(BigKey, IsBig ? 1 : 0);
        }

        private int ReadStep(string key, string oldKey) => Math.Clamp(
            _store.Read(key, _store.Read(oldKey, 1) != 0 ? VolumeSteps : 0), 0, VolumeSteps);

        private void Remember(string key, int value)
        {
            _store.Write(key, value);
            Changed?.Invoke();
        }
    }
}
