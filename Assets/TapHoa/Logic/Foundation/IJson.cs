namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// JSON for code that cannot see Unity. Save data is a [Serializable] class with public fields, a constructor
    /// without parameters, and a field v with no initializer. Rules: ADR-0004, section 1.
    /// Not guaranteed thread-safe: call it from the main thread.
    /// </summary>
    public interface IJson
    {
        /// <summary>Returns <paramref name="value"/> as JSON text.</summary>
        /// <example><code>string text = json.Write(new WalletData { v = 1, balance = 90 });</code></example>
        string Write<T>(T value);

        /// <summary>
        /// Reads <paramref name="text"/> into a new <typeparamref name="T"/>, which must be a class.
        /// Returns false for null, empty text and bad syntax. Missing fields are not reported,
        /// so the caller checks v and every value.
        /// </summary>
        /// <example><code>if (!json.TryRead(text, out WalletData data) || data.v != 1) return false;</code></example>
        bool TryRead<T>(string text, out T value);
    }
}
