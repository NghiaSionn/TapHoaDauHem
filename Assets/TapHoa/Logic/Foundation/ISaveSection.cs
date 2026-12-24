namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// One system's part of the save file. The system writes and reads its own JSON. Rules: ADR-0004.
    /// Not thread-safe: call it from the main thread.
    /// </summary>
    /// <example><code>
    /// string text = section.Capture();
    /// if (!section.TryRestore(text, new LoadReport())) section.SetDamaged();
    /// </code></example>
    public interface ISaveSection
    {
        /// <summary>The section's name in the save file. Never change it: old files would lose the section.</summary>
        string Key { get; }

        /// <summary>Sections load from the lowest number to the highest.</summary>
        int LoadOrder { get; }

        /// <summary>True when this section may come from the backup file while the others come from the main file.</summary>
        bool CanRestoreFromBackup { get; }

        /// <summary>Returns this section's JSON. Does not change any state.</summary>
        string Capture();

        /// <summary>
        /// Reads and checks all of <paramref name="json"/> first, then changes state. Returns false and changes
        /// nothing when any of it is bad. Raises no event. Refunds and decor values go into <paramref name="report"/>.
        /// </summary>
        bool TryRestore(string json, LoadReport report);

        /// <summary>Sets the state of a new shop.</summary>
        void SetNewGame();

        /// <summary>Sets the state to use when this section could not be read from any file.</summary>
        void SetDamaged();
    }

    /// <summary>
    /// A section that came with an update. An older file does not have it, and nothing is wrong with that file: the
    /// section starts as in a new shop, and no copy of the file is kept.
    /// </summary>
    /// <example><code>public sealed class Unlocks : ILaterSaveSection { }</code></example>
    public interface ILaterSaveSection : ISaveSection
    {
    }
}
