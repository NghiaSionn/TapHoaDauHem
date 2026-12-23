namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Turns a file of one format version into the next. It uses nothing but its arguments, and keeps the data
    /// classes of the old version. Rules: ADR-0004, section 8.
    /// </summary>
    /// <example><code>if (!upgrade.TryUpgrade(file, json)) return false; // the file counts as unreadable</code></example>
    public interface ISaveUpgrade
    {
        /// <summary>The version it reads. It makes this version plus one.</summary>
        int FromVersion { get; }

        /// <summary>
        /// Changes <paramref name="file"/> in place. Returns false when the old data cannot be used. The caller
        /// raises the version number.
        /// </summary>
        bool TryUpgrade(SaveFileData file, IJson json);
    }
}
