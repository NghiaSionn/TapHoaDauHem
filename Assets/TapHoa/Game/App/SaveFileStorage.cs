using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TapHoa.Logic.Foundation;

namespace TapHoa.Game.App
{
    /// <summary>
    /// Keeps the save files in one folder. A new save never touches the last good one before it is complete
    /// itself. Rules: ADR-0004, sections 2 to 5. Call it from the main thread; it owns the writing thread.
    /// </summary>
    /// <example><code>
    /// var storage = new SaveFileStorage(folder, new FileOps(), wallClock, log);
    /// </code></example>
    public sealed class SaveFileStorage : ISaveStorage
    {
        private const string MainName = "shop.json";
        private const string BackupName = "shop.bak.json";
        private const string TempName = "shop.tmp";

        // Kept files are named shop.<time>.<reason>.json. The time sorts like text.
        private const string KeptPrefix = "shop.2";
        private const string TimeFormat = "yyyyMMdd'T'HHmmssfff'Z'";
        private const int MaxKeptFiles = 6;

        private readonly string _folder;
        private readonly IFileOps _files;
        private readonly IWallClock _wallClock;
        private readonly ILog _log;

        // Names of the files kept since the game started. They are the newest, whatever the device's clock says.
        private readonly HashSet<string> _keptNow = new HashSet<string>();

        // Gives the problem, or null when all went well. It never throws.
        private Task<string> _write;

        // The rest is only used by the one write that runs, or by the main thread between two writes.
        private bool _isTempNewest;
        private TimeSpan _writeTime;

        /// <summary>Creates the folder. When that fails the game goes on, and every save fails with a warning.</summary>
        /// <param name="folder">Full path. Nothing else may be stored in it.</param>
        /// <param name="files">The file commands.</param>
        /// <param name="wallClock">Gives the time in the names of kept files.</param>
        /// <param name="log">Gets every problem, always from the main thread.</param>
        public SaveFileStorage(string folder, IFileOps files, IWallClock wallClock, ILog log)
        {
            _folder = folder ?? throw new ArgumentNullException(nameof(folder));
            _files = files ?? throw new ArgumentNullException(nameof(files));
            _wallClock = wallClock ?? throw new ArgumentNullException(nameof(wallClock));
            _log = log ?? throw new ArgumentNullException(nameof(log));

            Try("create the folder", () => _files.CreateFolder(_folder));
        }

        /// <inheritdoc/>
        public bool IsWriting => _write != null && !_write.IsCompleted;

        /// <inheritdoc/>
        public TimeSpan LastWriteTime => IsWriting ? TimeSpan.Zero : _writeTime;

        /// <inheritdoc/>
        public ReadOutcome TryRead(SaveFile file, out string text)
        {
            string read = null;
            bool isThere = false;
            bool isRead = Try($"read {file}", () =>
            {
                isThere = _files.Exists(PathOf(file));
                read = isThere ? _files.Read(PathOf(file)) : null;
            });

            text = read;
            if (!isRead) return ReadOutcome.Unreadable;
            return isThere ? ReadOutcome.Ok : ReadOutcome.Missing;
        }

        /// <inheritdoc/>
        public bool PromoteTemp()
        {
            bool isFree = false;
            return Try("promote the temporary file", () =>
            {
                isFree = !_files.Exists(PathOf(SaveFile.Main));
                if (isFree) _files.Move(PathOf(SaveFile.Temp), PathOf(SaveFile.Main));
            }) && isFree;
        }

        /// <inheritdoc/>
        public void DeleteTemp() => Try("delete the temporary file", () => _files.Delete(PathOf(SaveFile.Temp)));

        /// <inheritdoc/>
        public bool SetAside(SaveFile file, string reason) => Keep(file, reason, _files.Move);

        /// <inheritdoc/>
        public bool CopyAside(SaveFile file, string reason) => Keep(file, reason, CopyWhole);

        /// <inheritdoc/>
        public void BeginReplaceMain(string text)
        {
            ThrowIfWriting();
            _write = Task.Run(() => Replace(text));
        }

        /// <inheritdoc/>
        public bool TryTakeResult(out bool succeeded)
        {
            succeeded = false;
            if (_write == null || !_write.IsCompleted)
            {
                return false;
            }

            succeeded = Report(_write.Result);
            _write = null;
            return true;
        }

        /// <inheritdoc/>
        public bool WaitUntilIdle(int timeoutMs) => _write == null || _write.Wait(timeoutMs);

        /// <inheritdoc/>
        public bool ReplaceMainNow(string text)
        {
            ThrowIfWriting();
            return Report(Replace(text));
        }

        private string PathOf(SaveFile file) => Path.Combine(_folder, file switch
        {
            SaveFile.Main => MainName,
            SaveFile.Backup => BackupName,
            SaveFile.Temp => TempName,
            _ => throw new ArgumentOutOfRangeException(nameof(file)),
        });

        private void ThrowIfWriting()
        {
            if (IsWriting)
            {
                throw new InvalidOperationException("A write is still running, and only one may run at a time");
            }
        }

        // No Unity and no log here: it may run on the writing thread. Every error becomes the result.
        private string Replace(string text)
        {
            var stopwatch = Stopwatch.StartNew();
            try
            {
                ReplaceOrThrow(text);
                return null;
            }
            catch (Exception exception)
            {
                return exception.ToString();
            }
            finally
            {
                _writeTime = stopwatch.Elapsed;
            }
        }

        // Stopped after any line, at least one whole file is left, and loading finds it.
        private void ReplaceOrThrow(string text)
        {
            string main = PathOf(SaveFile.Main);
            string backup = PathOf(SaveFile.Backup);
            string temp = PathOf(SaveFile.Temp);

            // The last save stopped before its last step, so the only copy of it is the temporary file.
            if (_isTempNewest && !_files.Exists(main) && _files.Exists(temp))
            {
                PublishTemp(temp, main);
            }

            _isTempNewest = false;

            _files.Delete(temp);
            _files.WriteFlushed(temp, text);
            if (_files.Read(temp) != text)
            {
                _files.Delete(temp);
                throw new IOException("The file read back differs from what was written");
            }

            if (_files.Exists(main))
            {
                _files.Delete(backup);
                _files.Move(main, backup);
            }

            PublishTemp(temp, main);
        }

        private void PublishTemp(string temp, string main)
        {
            _isTempNewest = true;
            _files.Move(temp, main);
            _isTempNewest = false;
        }

        private bool Report(string problem)
        {
            if (problem != null)
            {
                _log.Warning("Save: could not write the file: " + problem);
            }

            return problem == null;
        }

        private bool Keep(SaveFile file, string reason, Action<string, string> moveOrCopy)
        {
            bool isKept = Try($"keep {file}", () =>
            {
                if (_files.Exists(PathOf(file)))
                {
                    string path = FreeKeptPath(reason);
                    moveOrCopy(PathOf(file), path);
                    _keptNow.Add(Path.GetFileName(path));
                }
            });

            if (isKept)
            {
                Try("delete the oldest kept files", DeleteOldKeptFiles);
            }

            return isKept;
        }

        // A full disk can leave half a copy, which would later push out a good one.
        private void CopyWhole(string from, string to)
        {
            try
            {
                _files.Copy(from, to);
            }
            catch
            {
                _files.Delete(to);
                throw;
            }
        }

        // Several files may be kept in the same millisecond.
        private string FreeKeptPath(string reason)
        {
            DateTime time = _wallClock.UtcNow;
            while (true)
            {
                string name = $"shop.{time.ToString(TimeFormat, CultureInfo.InvariantCulture)}.{reason}.json";
                string path = Path.Combine(_folder, name);
                if (!_files.Exists(path))
                {
                    return path;
                }

                time = time.AddMilliseconds(1);
            }
        }

        private void DeleteOldKeptFiles()
        {
            IEnumerable<string> tooOld = _files.ListFiles(_folder)
                .Where(name => name.StartsWith(KeptPrefix, StringComparison.Ordinal) && !_keptNow.Contains(name))
                .OrderByDescending(name => name, StringComparer.Ordinal)
                .Skip(Math.Max(0, MaxKeptFiles - _keptNow.Count));
            foreach (string name in tooOld)
            {
                _files.Delete(Path.Combine(_folder, name));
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
                _log.Warning($"Save: could not {what}: {exception}");
                return false;
            }
        }
    }
}
