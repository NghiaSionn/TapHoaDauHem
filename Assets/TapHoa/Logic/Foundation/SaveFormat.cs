using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TapHoa.Logic.Foundation
{
    /// <summary>What a save file turned out to be.</summary>
    internal enum SaveFileState
    {
        Missing,
        Broken,
        Newer,
        Good,
    }

    /// <summary>
    /// Writes and reads the outside of a save file, and brings old files up to the current version. It does not
    /// look inside the sections. Rules: ADR-0004, sections 1, 4 and 8. Main thread only, like <see cref="IJson"/>.
    /// </summary>
    /// <example><code>var format = new SaveFormat(json, "0.1.0", Array.Empty&lt;ISaveUpgrade&gt;());</code></example>
    public sealed class SaveFormat
    {
        /// <summary>The version this game writes. Raise it together with a new <see cref="ISaveUpgrade"/>.</summary>
        public const int CurrentVersion = 1;

        private readonly IJson _json;
        private readonly string _gameVersion;
        private readonly IReadOnlyList<ISaveUpgrade> _upgrades;

        /// <summary>Keeps what it needs. Reads nothing.</summary>
        /// <param name="json">Reads and writes the text.</param>
        /// <param name="gameVersion">Written into each file, only for people who look at it.</param>
        /// <param name="upgrades">At most one for each old version, in any order.</param>
        public SaveFormat(IJson json, string gameVersion, IReadOnlyList<ISaveUpgrade> upgrades)
        {
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _gameVersion = gameVersion ?? throw new ArgumentNullException(nameof(gameVersion));
            _upgrades = upgrades ?? throw new ArgumentNullException(nameof(upgrades));
        }

        internal string Write(DateTime savedAt, IReadOnlyList<ISaveSection> sections)
        {
            var parts = new SaveSectionData[sections.Count];
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = new SaveSectionData { key = sections[i].Key, data = sections[i].Capture() };
            }

            return _json.Write(new SaveFileData
            {
                format_version = CurrentVersion,
                game_version = _gameVersion,
                last_save_time = savedAt.ToString("o", CultureInfo.InvariantCulture),
                sections = parts,
            });
        }

        internal SaveFileState Read(string text, out SaveFileData file, out DateTime savedAt)
        {
            savedAt = default;
            if (!_json.TryRead(text, out file))
            {
                return SaveFileState.Broken;
            }

            // Before the other checks: a newer game may have changed everything else.
            if (file.format_version > CurrentVersion)
            {
                return SaveFileState.Newer;
            }

            bool isGood = TryUpgrade(file)
                && file.sections != null && file.sections.Length > 0
                && TryReadTime(file.last_save_time, out savedAt);
            return isGood ? SaveFileState.Good : SaveFileState.Broken;
        }

        private bool TryUpgrade(SaveFileData file)
        {
            while (file.format_version < CurrentVersion)
            {
                ISaveUpgrade upgrade = _upgrades.FirstOrDefault(u => u.FromVersion == file.format_version);
                if (upgrade == null || !upgrade.TryUpgrade(file, _json))
                {
                    return false;
                }

                file.format_version = upgrade.FromVersion + 1;
            }

            return true;
        }

        // RoundtripKind: without it the time would come back in the phone's own time zone.
        private static bool TryReadTime(string text, out DateTime time) =>
            DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out time)
            && time.Kind == DateTimeKind.Utc;
    }
}
