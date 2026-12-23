using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The outside of a save file. The field names are the names in the file, so never change them.
    /// Rules: ADR-0004, section 1.
    /// </summary>
    /// <example><code>string text = json.Write(new SaveFileData { format_version = 1, sections = parts });</code></example>
    [Serializable]
    public sealed class SaveFileData
    {
        /// <summary>The version of the whole file, <see cref="SaveFormat.CurrentVersion"/> in a new one.</summary>
        // No initializer: a file without a version reads as 0, which no upgrade starts from.
        public int format_version;

        /// <summary>The game that wrote the file. Only for people who look at it.</summary>
        public string game_version;

        /// <summary>ISO 8601 in UTC.</summary>
        public string last_save_time;

        /// <summary>One entry for each system, in load order.</summary>
        public SaveSectionData[] sections;
    }

    /// <summary>One system's part of a save file.</summary>
    [Serializable]
    public sealed class SaveSectionData
    {
        /// <summary>The section's <see cref="ISaveSection.Key"/>.</summary>
        public string key;

        /// <summary>The section's own JSON, as text, so one bad section cannot break the others.</summary>
        public string data;
    }
}
