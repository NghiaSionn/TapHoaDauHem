using System;
using System.Collections.Generic;
using System.Linq;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Picks the file to load, keeps the files it could not use, and gives each section its data.
    /// Rules: ADR-0004, section 4; design/gdd/save-load.md, core rules 11 to 13. Use a new one for each load.
    /// </summary>
    internal sealed class SaveLoader
    {
        private const string BrokenReason = "broken";
        private const string NewerReason = "newer";
        private const string DamagedReason = "damaged";

        // The order in which they are tried.
        private readonly SaveFile[] _files = { SaveFile.Main, SaveFile.Temp, SaveFile.Backup };

        private readonly ISaveStorage _storage;
        private readonly SaveFormat _format;
        private readonly ILog _log;

        public SaveLoader(ISaveStorage storage, SaveFormat format, ILog log)
        {
            _storage = storage;
            _format = format;
            _log = log;
        }

        public LoadOutcome Outcome { get; private set; }

        /// <summary>When the loaded file was saved. Only set when a file was loaded.</summary>
        public DateTime SavedAt { get; private set; }

        /// <summary>False when an old file could not be kept: the next save would destroy it.</summary>
        public bool CanSave { get; private set; } = true;

        /// <summary>What the loaded sections reported, all together.</summary>
        public LoadReport Report { get; } = new LoadReport();

        public void Load(IReadOnlyList<ISaveSection> sections)
        {
            bool isAnyThere = false;
            foreach (SaveFile source in _files)
            {
                SaveFileState state = Read(source, out SaveFileData file, out DateTime savedAt);
                isAnyThere |= state != SaveFileState.Missing;

                if (state == SaveFileState.Newer)
                {
                    StartNewShop(LoadOutcome.NewerVersion, NewerReason, sections);
                    return;
                }

                if (state == SaveFileState.Good)
                {
                    SavedAt = savedAt;
                    Outcome = source == SaveFile.Backup ? LoadOutcome.LoadedBackup : LoadOutcome.LoadedMain;
                    KeepFilesBefore(source);
                    Restore(source, file, sections);
                    return;
                }
            }

            StartNewShop(isAnyThere ? LoadOutcome.BothFilesBroken : LoadOutcome.NewGame, BrokenReason, sections);
        }

        private SaveFileState Read(SaveFile source, out SaveFileData file, out DateTime savedAt)
        {
            file = null;
            savedAt = default;
            ReadOutcome outcome = _storage.TryRead(source, out string text);
            if (outcome == ReadOutcome.Missing)
            {
                return SaveFileState.Missing;
            }

            SaveFileState state = outcome == ReadOutcome.Ok
                ? _format.Read(text, out file, out savedAt)
                : SaveFileState.Broken;
            if (state != SaveFileState.Good)
            {
                _log.Warning($"Load: {source} file is {state}");
            }

            return state;
        }

        private void StartNewShop(LoadOutcome outcome, string reason, IReadOnlyList<ISaveSection> sections)
        {
            Outcome = outcome;
            foreach (SaveFile file in _files)
            {
                Require(_storage.SetAside(file, reason), $"{file} file could not be put away");
            }

            foreach (ISaveSection section in sections)
            {
                section.SetNewGame();
            }
        }

        // The files tried before this one are broken or missing.
        private void KeepFilesBefore(SaveFile source)
        {
            foreach (SaveFile file in _files.TakeWhile(f => f != source))
            {
                Require(_storage.SetAside(file, BrokenReason), $"{file} file could not be put away");
            }

            if (source == SaveFile.Temp)
            {
                Require(_storage.PromoteTemp(), "Temp file could not become the main file");
            }
        }

        private void Restore(SaveFile source, SaveFileData file, IReadOnlyList<ISaveSection> sections)
        {
            bool isWhole = true;
            foreach (ISaveSection section in sections)
            {
                if (section is ILaterSaveSection && file.sections.All(s => s.key != section.Key))
                {
                    section.SetNewGame();
                    continue;
                }

                if (TryRestore(section, file))
                {
                    continue;
                }

                isWhole = false;
                bool isFromBackup = section.CanRestoreFromBackup
                    && source != SaveFile.Backup
                    && Read(SaveFile.Backup, out SaveFileData backup, out _) == SaveFileState.Good
                    && TryRestore(section, backup);
                if (!isFromBackup)
                {
                    section.SetDamaged();
                }

                _log.Warning($"Load: section {section.Key} is missing or damaged, " +
                    (isFromBackup ? "taken from the backup" : "reset"));
            }

            LogUnknownKeys(file, sections);
            if (!isWhole)
            {
                KeepCopies();
            }
            else if (source == SaveFile.Main)
            {
                // Left over from a save that was cut short. The main file has proved to be whole.
                _storage.DeleteTemp();
            }
        }

        private bool TryRestore(ISaveSection section, SaveFileData file)
        {
            SaveSectionData part = file.sections.FirstOrDefault(s => s.key == section.Key);

            // Its own report: what a failed attempt found must not be refunded.
            var report = new LoadReport();
            if (part == null || !section.TryRestore(part.data, report))
            {
                return false;
            }

            Report.Add(report);
            return true;
        }

        private void KeepCopies()
        {
            foreach (SaveFile file in _files)
            {
                Require(_storage.CopyAside(file, DamagedReason), $"{file} file could not be copied");
            }
        }

        private void LogUnknownKeys(SaveFileData file, IReadOnlyList<ISaveSection> sections)
        {
            foreach (SaveSectionData part in file.sections.Where(p => sections.All(s => s.Key != p.key)))
            {
                _log.Warning($"Load: section {part.key} belongs to no system, ignored");
            }
        }

        private void Require(bool isKept, string problem)
        {
            if (!isKept)
            {
                CanSave = false;
                _log.Warning($"Load: {problem}, so nothing is saved until the game restarts");
            }
        }
    }
}
