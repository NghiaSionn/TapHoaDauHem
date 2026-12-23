using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="ISaveStorage"/> in memory. The test decides when a write ends, and how.</summary>
    /// <example><code>storage.Finish(succeeded: true);</code></example>
    public sealed class FakeSaveStorage : ISaveStorage
    {
        private bool? _result;

        /// <summary>The text of each file that is there. A null text cannot be read.</summary>
        public Dictionary<SaveFile, string> Files { get; } = new Dictionary<SaveFile, string>();

        /// <summary>What happened to the files, for example "aside Main broken".</summary>
        public List<string> Steps { get; } = new List<string>();

        /// <summary>Every text given to be written, oldest first.</summary>
        public List<string> Writes { get; } = new List<string>();

        /// <summary>Setting aside, copying and promoting fail.</summary>
        public bool CannotKeep { get; set; }

        /// <summary>Waiting for a write takes too long.</summary>
        public bool IsStuck { get; set; }

        /// <summary>What <see cref="ReplaceMainNow"/> returns.</summary>
        public bool NowSucceeds { get; set; } = true;

        /// <summary>Writes end at once and work.</summary>
        public bool IsInstant { get; set; }

        /// <summary>The last time given to <see cref="WaitUntilIdle"/>.</summary>
        public int WaitedMilliseconds { get; private set; }

        public bool IsWriting { get; private set; }

        public TimeSpan LastWriteTime { get; set; }

        /// <summary>Ends the running write.</summary>
        public void Finish(bool succeeded)
        {
            IsWriting = false;
            _result = succeeded;
            if (succeeded) Files[SaveFile.Main] = Writes[Writes.Count - 1];
        }

        public ReadOutcome TryRead(SaveFile file, out string text)
        {
            if (!Files.TryGetValue(file, out text)) return ReadOutcome.Missing;
            return text == null ? ReadOutcome.Unreadable : ReadOutcome.Ok;
        }

        public bool PromoteTemp()
        {
            if (CannotKeep || Files.ContainsKey(SaveFile.Main)) return false;
            Steps.Add("promote");
            Files[SaveFile.Main] = Files[SaveFile.Temp];
            return Files.Remove(SaveFile.Temp);
        }

        public void DeleteTemp()
        {
            if (Files.Remove(SaveFile.Temp)) Steps.Add("delete temp");
        }

        public bool SetAside(SaveFile file, string reason)
        {
            if (!Files.ContainsKey(file)) return true;
            if (CannotKeep) return false;
            Steps.Add($"aside {file} {reason}");
            return Files.Remove(file);
        }

        public bool CopyAside(SaveFile file, string reason)
        {
            if (!Files.ContainsKey(file)) return true;
            if (CannotKeep) return false;
            Steps.Add($"copy {file} {reason}");
            return true;
        }

        public void BeginReplaceMain(string text)
        {
            if (IsWriting) throw new InvalidOperationException("two writes at once");
            Writes.Add(text);
            IsWriting = true;
            if (IsInstant) Finish(true);
        }

        public bool TryTakeResult(out bool succeeded)
        {
            succeeded = _result ?? false;
            bool isThere = _result.HasValue;
            _result = null;
            return isThere;
        }

        public bool WaitUntilIdle(int timeoutMs)
        {
            WaitedMilliseconds = timeoutMs;
            if (IsWriting && !IsStuck) Finish(true);
            return !IsWriting;
        }

        public bool ReplaceMainNow(string text)
        {
            if (IsWriting) throw new InvalidOperationException("two writes at once");
            Writes.Add(text);
            if (NowSucceeds) Files[SaveFile.Main] = text;
            return NowSucceeds;
        }
    }
}
