using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.App
{
    /// <summary>The game's <see cref="ILog"/>. Writes to the Unity console and the device log. Thread-safe.</summary>
    /// <example><code>ILog log = new UnityLog();</code></example>
    public sealed class UnityLog : ILog
    {
        /// <inheritdoc/>
        public void Info(string text) => Debug.Log(text);

        /// <inheritdoc/>
        public void Warning(string text) => Debug.LogWarning(text);

        /// <inheritdoc/>
        public void Error(string text) => Debug.LogError(text);
    }
}
