namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Random numbers for game rules. The same seed gives the same sequence. Rules: ADR-0001, Key Interfaces.
    /// Not thread-safe.
    /// </summary>
    public interface IRandom
    {
        /// <summary>Returns a number from 0 up to, but never equal to, 1.</summary>
        /// <example><code>bool happens = random.Next01() &lt; chance;</code></example>
        float Next01();

        /// <summary>
        /// Returns a whole number from <paramref name="minInclusive"/> up to, but never equal to,
        /// <paramref name="maxExclusive"/>.
        /// </summary>
        /// <example><code>string line = lines[random.Range(0, lines.Length)];</code></example>
        int Range(int minInclusive, int maxExclusive);
    }
}
