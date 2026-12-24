using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.App
{
    /// <summary>
    /// Keeps the two mute switches in the settings of the phone, not in the save file. ADR-0011, section 8.
    /// </summary>
    /// <example><code>IAudioSwitches switches = new PlayerPrefsAudioSwitches();</code></example>
    public sealed class PlayerPrefsAudioSwitches : IAudioSwitches
    {
        /// <summary>Key of the music.</summary>
        public const string MusicKey = "audio_music_on";

        /// <summary>Key of everything else.</summary>
        public const string SoundKey = "audio_sound_on";

        /// <summary>Reads both switches. They are on until the player turns them off.</summary>
        public PlayerPrefsAudioSwitches()
        {
            IsMusicOn = PlayerPrefs.GetInt(MusicKey, 1) != 0;
            IsSoundOn = PlayerPrefs.GetInt(SoundKey, 1) != 0;
        }

        /// <inheritdoc/>
        public bool IsMusicOn { get; private set; }

        /// <inheritdoc/>
        public bool IsSoundOn { get; private set; }

        /// <inheritdoc/>
        public void SetMusic(bool isOn)
        {
            IsMusicOn = isOn;
            Write(MusicKey, isOn);
        }

        /// <inheritdoc/>
        public void SetSound(bool isOn)
        {
            IsSoundOn = isOn;
            Write(SoundKey, isOn);
        }

        // A full phone may refuse. The switch still works until the game closes.
        private static void Write(string key, bool isOn)
        {
            try
            {
                PlayerPrefs.SetInt(key, isOn ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException)
            {
            }
        }
    }
}
