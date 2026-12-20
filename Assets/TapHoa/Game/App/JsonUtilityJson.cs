using System;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.App
{
    /// <summary>The game's <see cref="IJson"/>, built on Unity's JsonUtility. Call it from the main thread.</summary>
    /// <example><code>IJson json = new JsonUtilityJson();</code></example>
    public sealed class JsonUtilityJson : IJson
    {
        /// <inheritdoc/>
        public string Write<T>(T value) => JsonUtility.ToJson(value);

        /// <inheritdoc/>
        public bool TryRead<T>(string text, out T value)
        {
            try
            {
                value = JsonUtility.FromJson<T>(text);
            }
            catch (ArgumentException)
            {
                // Bad syntax. Null and empty text do not throw: they give null.
                value = default;
            }

            return value != null;
        }
    }
}
