using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>The three save files of the game.</summary>
    public enum SaveFile
    {
        /// <summary>The last complete save.</summary>
        Main,

        /// <summary>The save before <see cref="Main"/>.</summary>
        Backup,

        /// <summary>A save on its way to become <see cref="Main"/>. It may be cut short.</summary>
        Temp,
    }

    /// <summary>What reading a file gave.</summary>
    public enum ReadOutcome
    {
        /// <summary>The text was read. It may still be bad JSON.</summary>
        Ok,

        /// <summary>There is no such file.</summary>
        Missing,

        /// <summary>The file is there but the device could not read it.</summary>
        Unreadable,
    }

    /// <summary>
    /// The save files. File errors are results here, never exceptions. Call it from the main thread, and call the
    /// methods that touch files only while <see cref="IsWriting"/> is false. Rules: ADR-0004, sections 2 to 5.
    /// </summary>
    /// <example><code>
    /// storage.BeginReplaceMain(text);
    /// // in a later frame
    /// if (storage.TryTakeResult(out bool succeeded) &amp;&amp; !succeeded) RetryLater();
    /// </code></example>
    public interface ISaveStorage
    {
        /// <summary>True while the background thread writes.</summary>
        bool IsWriting { get; }

        /// <summary>How long the last finished write took.</summary>
        TimeSpan LastWriteTime { get; }

        /// <summary>Reads a whole file. <paramref name="text"/> is null unless the outcome is Ok.</summary>
        ReadOutcome TryRead(SaveFile file, out string text);

        /// <summary>Makes the temporary file the main file. False when there is a main file already.</summary>
        bool PromoteTemp();

        /// <summary>Deletes the temporary file, if there is one.</summary>
        void DeleteTemp();

        /// <summary>Renames a file to keep it. True when it was renamed or was not there.</summary>
        /// <param name="file">The file to put away.</param>
        /// <param name="reason">One ASCII word for the new file name.</param>
        bool SetAside(SaveFile file, string reason);

        /// <summary>Copies a file to keep it. True when it was copied or was not there.</summary>
        /// <param name="file">The file to copy.</param>
        /// <param name="reason">One ASCII word for the new file name.</param>
        bool CopyAside(SaveFile file, string reason);

        /// <summary>Starts replacing the main file on a background thread. Throws while another write runs.</summary>
        void BeginReplaceMain(string text);

        /// <summary>Gives the result of a finished background write, once. False when there is none.</summary>
        bool TryTakeResult(out bool succeeded);

        /// <summary>Waits for the background write. False when it still runs after the time is up.</summary>
        bool WaitUntilIdle(int timeoutMs);

        /// <summary>Replaces the main file on this thread. Throws while a background write runs.</summary>
        bool ReplaceMainNow(string text);
    }
}
