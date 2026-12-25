using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.App
{
    /// <summary>Keeps the settings in the PlayerPrefs of the device. Rules: design/gdd/settings.md, rule 8.</summary>
    /// <example><code>var settings = new Settings(new PlayerPrefsStore());</code></example>
    public sealed class PlayerPrefsStore : ISettingsStore
    {
        /// <inheritdoc/>
        public int Read(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);

        /// <inheritdoc/>
        public void Write(string key, int value)
        {
            // A full phone may refuse. The setting still works until the game closes.
            try
            {
                PlayerPrefs.SetInt(key, value);
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException)
            {
            }
        }
    }
}
