using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.PlayMode.Save
{
    /// <summary>A storage whose write never ends until the test says so.</summary>
    internal sealed class HungStorage : ISaveStorage
    {
        /// <summary>The time given to each wait.</summary>
        public List<int> Waits { get; } = new List<int>();

        public bool IsWriting { get; set; } = true;

        public TimeSpan LastWriteTime => TimeSpan.Zero;

        public bool WaitUntilIdle(int timeoutMs)
        {
            Waits.Add(timeoutMs);
            return !IsWriting;
        }

        public ReadOutcome TryRead(SaveFile file, out string text) => throw new NotSupportedException();

        public bool PromoteTemp() => throw new NotSupportedException();

        public void DeleteTemp() => throw new NotSupportedException();

        public bool SetAside(SaveFile file, string reason) => throw new NotSupportedException();

        public bool CopyAside(SaveFile file, string reason) => throw new NotSupportedException();

        public void BeginReplaceMain(string text) => throw new NotSupportedException();

        public bool TryTakeResult(out bool succeeded) => throw new NotSupportedException();

        public bool ReplaceMainNow(string text) => throw new NotSupportedException();
    }
}
