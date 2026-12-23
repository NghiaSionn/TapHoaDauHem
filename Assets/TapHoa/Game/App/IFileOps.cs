namespace TapHoa.Game.App
{
    /// <summary>
    /// The file commands that saving needs. Each one throws when it fails. Called from the main thread and from
    /// the writing thread, never at the same time. Rules: ADR-0004, section 3.
    /// </summary>
    /// <example><code>files.WriteFlushed(path, text); // on the disk when it returns</code></example>
    public interface IFileOps
    {
        /// <summary>True when the file is there.</summary>
        bool Exists(string path);

        /// <summary>Returns the whole text of a file.</summary>
        string Read(string path);

        /// <summary>Writes a new file and waits until the device has stored it.</summary>
        void WriteFlushed(string path, string text);

        /// <summary>Renames a file. Fails when <paramref name="to"/> exists.</summary>
        void Move(string from, string to);

        /// <summary>Copies a file. Fails when <paramref name="to"/> exists.</summary>
        void Copy(string from, string to);

        /// <summary>Deletes a file. Does nothing when it is not there.</summary>
        void Delete(string path);

        /// <summary>Creates a folder. Does nothing when it is there.</summary>
        void CreateFolder(string path);

        /// <summary>Returns the names of the files in a folder, without the folder.</summary>
        string[] ListFiles(string folder);
    }
}
