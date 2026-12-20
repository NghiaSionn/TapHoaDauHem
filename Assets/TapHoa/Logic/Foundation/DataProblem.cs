namespace TapHoa.Logic.Foundation
{
    /// <summary>How bad a <see cref="DataProblem"/> is.</summary>
    public enum Severity
    {
        /// <summary>Unusual, but the data is used.</summary>
        Warning,

        /// <summary>A broken rule. The data must not be used.</summary>
        Error,
    }

    /// <summary>
    /// One thing a check found wrong in game data. Checks add every problem to a list instead of stopping at the
    /// first one. Rules: ADR-0003, section 3. Immutable.
    /// </summary>
    /// <example><code>
    /// if (price &lt; 1) problems.Add(new DataProblem(Severity.Error, source, "price must be 1 or more"));
    /// </code></example>
    public readonly struct DataProblem
    {
        /// <summary>Whether the data may still be used.</summary>
        public readonly Severity Severity;

        /// <summary>Where the problem is: an item ID, a map name or the name of a tuning asset.</summary>
        public readonly string Source;

        /// <summary>What is wrong, for the developer.</summary>
        public readonly string Message;

        /// <summary>Creates a problem to add to the list of a check.</summary>
        public DataProblem(Severity severity, string source, string message)
        {
            Severity = severity;
            Source = source;
            Message = message;
        }
    }
}
