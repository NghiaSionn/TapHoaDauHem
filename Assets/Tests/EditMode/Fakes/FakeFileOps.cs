using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using TapHoa.Game.App;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>Files in memory, with commands that can fail one by one.</summary>
    /// <example><code>files.FailAt = 3; // the third command from now on throws</code></example>
    public sealed class FakeFileOps : IFileOps
    {
        /// <summary>The text of each file, by path.</summary>
        public Dictionary<string, string> Texts { get; } = new Dictionary<string, string>();

        /// <summary>How many commands ran since this was last set to 0.</summary>
        public int CommandCount { get; set; }

        /// <summary>The command with this number throws. 0: none.</summary>
        public int FailAt { get; set; }

        /// <summary>Every command after the failing one throws too, as if the phone had switched off.</summary>
        public bool StaysBroken { get; set; }

        /// <summary>These commands always throw, for example "Move".</summary>
        public HashSet<string> Broken { get; } = new HashSet<string>();

        /// <summary>Added to every text that is read back.</summary>
        public string Garbage { get; set; } = "";

        /// <summary>Copying writes half the text and then throws, like a full disk.</summary>
        public bool LeavesHalfCopy { get; set; }

        /// <summary>When set, writing waits for it.</summary>
        public ManualResetEventSlim Gate { get; set; }

        /// <summary>The thread of the last write.</summary>
        public int WriteThread { get; private set; }

        public bool Exists(string path)
        {
            Step(nameof(Exists));
            return Texts.ContainsKey(path);
        }

        public string Read(string path)
        {
            Step(nameof(Read));
            return Texts[path] + Garbage;
        }

        public void WriteFlushed(string path, string text)
        {
            Gate?.Wait();
            WriteThread = Thread.CurrentThread.ManagedThreadId;
            if (Texts.ContainsKey(path)) throw new IOException("exists: " + path);
            Texts[path] = text.Substring(0, text.Length / 2);
            Step(nameof(WriteFlushed));
            Texts[path] = text;
        }

        public void Move(string from, string to)
        {
            Step(nameof(Move));
            Copy(from, to, nameof(Move));
            Texts.Remove(from);
        }

        public void Copy(string from, string to)
        {
            Step(nameof(Copy));
            Copy(from, to, nameof(Copy));
            if (LeavesHalfCopy) throw new IOException("disk full");
        }

        public void Delete(string path)
        {
            Step(nameof(Delete));
            Texts.Remove(path);
        }

        public void CreateFolder(string path) => Step(nameof(CreateFolder));

        public string[] ListFiles(string folder)
        {
            Step(nameof(ListFiles));
            return Texts.Keys.Select(Path.GetFileName).ToArray();
        }

        private void Copy(string from, string to, string command)
        {
            if (Texts.ContainsKey(to)) throw new IOException(command + ", exists: " + to);
            Texts[to] = Texts[from];
        }

        private void Step(string command)
        {
            CommandCount++;
            bool fails = FailAt > 0 && (StaysBroken ? CommandCount >= FailAt : CommandCount == FailAt);
            if (fails || Broken.Contains(command))
            {
                throw new IOException("broken " + command);
            }
        }
    }
}
