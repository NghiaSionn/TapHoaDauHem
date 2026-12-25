using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;

namespace TapHoa.Game.App
{
    /// <summary>
    /// Keeps the photos in one folder. A photo is written under another name first, so every .jpg is whole. Rules:
    /// design/gdd/shop-photo.md, core rules 6 to 8. Call it from the main thread; it owns the writing thread.
    /// </summary>
    /// <example><code>var storage = new PhotoFileStorage(folder, log);</code></example>
    public sealed class PhotoFileStorage : IPhotoStorage
    {
        private const string TempName = "photo.tmp";

        private readonly string _folder;
        private readonly ILog _log;

        // Gives the problem, or null when all went well. It never throws.
        private Task<string> _write;

        /// <summary>Creates the folder and deletes what a write left behind that did not end.</summary>
        /// <param name="folder">Full path.</param>
        /// <param name="log">Gets every problem, always from the main thread.</param>
        public PhotoFileStorage(string folder, ILog log)
        {
            _folder = folder ?? throw new ArgumentNullException(nameof(folder));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            Try("create the folder", () =>
            {
                Directory.CreateDirectory(_folder);
                File.Delete(PathOf(TempName));
            });
        }

        /// <inheritdoc/>
        public bool IsWriting => _write != null;

        /// <inheritdoc/>
        public IReadOnlyList<string> ListNames()
        {
            string[] names = Array.Empty<string>();
            Try("list the photos", () => names = Array.ConvertAll(Directory.GetFiles(_folder), Path.GetFileName));
            return names;
        }

        /// <inheritdoc/>
        public void BeginWrite(string name, Func<byte[]> makePicture)
        {
            if (IsWriting) throw new InvalidOperationException("A photo is still being written");

            _write = Task.Run(() => Write(PathOf(name), PathOf(TempName), makePicture));
        }

        /// <inheritdoc/>
        public bool TryTakeResult(out string problem)
        {
            problem = null;
            if (_write == null || !_write.IsCompleted) return false;

            problem = _write.Result;
            _write = null;
            return true;
        }

        /// <inheritdoc/>
        public bool TryRead(string name, out byte[] picture)
        {
            byte[] read = null;
            bool isRead = Try("read " + name, () => read = File.ReadAllBytes(PathOf(name)));
            picture = read;
            return isRead;
        }

        /// <inheritdoc/>
        public void Delete(string name) => Try("delete " + name, () => File.Delete(PathOf(name)));

        /// <summary>Waits for the write that runs, but not longer than this.</summary>
        public void WaitUntilIdle(int milliseconds) => _write?.Wait(milliseconds);

        private string PathOf(string name) => Path.Combine(_folder, name);

        // On the writing thread: no Unity object and no log here.
        private static string Write(string path, string temp, Func<byte[]> makePicture)
        {
            try
            {
                byte[] picture = makePicture();
                if (picture == null || picture.Length == 0) return "the picture is empty";

                File.WriteAllBytes(temp, picture);
                File.Move(temp, path);
                return null;
            }
            catch (Exception exception)
            {
                DeleteQuietly(temp);
                return exception.ToString();
            }
        }

        // What went wrong first is the thing to report.
        private static void DeleteQuietly(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception)
            {
                // The next start deletes it.
            }
        }

        // A file error is expected on a phone: a full disk, a missing right. The game goes on.
        private bool Try(string what, Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception exception)
            {
                _log.Warning($"Photo: could not {what}: {exception}");
                return false;
            }
        }
    }
}
