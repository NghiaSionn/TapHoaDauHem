using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.App
{
    /// <summary>
    /// Keeps the reload times in PlayerPrefs. Rules: ADR-0004, section 7. No game progress may go there.
    /// Main thread only.
    /// </summary>
    /// <example><code>var limiter = new ReloadLimiter(new PlayerPrefsReloadTimes(), wallClock);</code></example>
    public sealed class PlayerPrefsReloadTimes : IReloadTimes
    {
        /// <summary>The name of the value in PlayerPrefs.</summary>
        public const string PrefsKey = "TapHoa.ReloadTimes";

        /// <inheritdoc/>
        public string Read() => PlayerPrefs.GetString(PrefsKey, "");

        /// <inheritdoc/>
        public bool TryWrite(string text)
        {
            try
            {
                PlayerPrefs.SetString(PrefsKey, text);
                PlayerPrefs.Save();
                return true;
            }
            catch (PlayerPrefsException)
            {
                return false;
            }
        }
    }
}
