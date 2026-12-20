namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Balance numbers of one system. Read <see cref="Value"/> at each use and never keep it in a field: in the
    /// editor it changes while the game plays. Rules: ADR-0003, section 6. Main thread only.
    /// </summary>
    /// <typeparam name="T">An immutable class with the numbers.</typeparam>
    /// <example><code>float step = _tuning.Value.WalkSpeed * _realTime.RealDelta;</code></example>
    public interface ITuned<out T> where T : class
    {
        /// <summary>The numbers to use now. They have passed every rule that is an error.</summary>
        T Value { get; }
    }
}
