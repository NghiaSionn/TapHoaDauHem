using System;
using System.IO;
using System.Text;

namespace TapHoa.Game.App
{
    /// <summary>The device's real files. Holds no state, so any thread may call it.</summary>
    /// <example><code>IFileOps files = new FileOps();</code></example>
    public sealed class FileOps : IFileOps
    {
        /// <inheritdoc/>
        public bool Exists(string path) => File.Exists(path);

        /// <inheritdoc/>
        public string Read(string path) => File.ReadAllText(path, Encoding.UTF8);

        /// <inheritdoc/>
        public void WriteFlushed(string path, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(bytes, 0, bytes.Length);

            // true: past the system's own cache too, so the text survives a phone that switches off.
            stream.Flush(true);
        }

        /// <inheritdoc/>
        public void Move(string from, string to) => File.Move(from, to);

        /// <inheritdoc/>
        public void Copy(string from, string to) => File.Copy(from, to, false);

        /// <inheritdoc/>
        public void Delete(string path) => File.Delete(path);

        /// <inheritdoc/>
        public void CreateFolder(string path) => Directory.CreateDirectory(path);

        /// <inheritdoc/>
        public string[] ListFiles(string folder) => Array.ConvertAll(Directory.GetFiles(folder), Path.GetFileName);
    }
}
