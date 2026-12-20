namespace TapHoa.Logic.Foundation
{
    /// <summary>Log output for code that cannot see Unity. Rules: ADR-0001, Key Interfaces.</summary>
    public interface ILog
    {
        /// <summary>Writes a normal message.</summary>
        /// <example><code>log.Info("Shop loaded");</code></example>
        void Info(string text);

        /// <summary>Writes a warning: something is off, but the game goes on.</summary>
        /// <example><code>log.Warning("Main save unreadable, using the backup");</code></example>
        void Warning(string text);

        /// <summary>Writes an error.</summary>
        /// <example><code>log.Error("Save failed");</code></example>
        void Error(string text);
    }
}
