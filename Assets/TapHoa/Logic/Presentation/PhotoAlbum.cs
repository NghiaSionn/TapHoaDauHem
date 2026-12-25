using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// The last photos of the shop. The files are the only record: nothing of it is in the save file. Rules:
    /// design/gdd/shop-photo.md, core rules 6 to 8. Main thread only.
    /// </summary>
    /// <example><code>
    /// album.TryAdd(day, () => encoder.Encode(pixels));
    /// album.Tick(); // every frame: raises Added when the file is there
    /// </code></example>
    public sealed class PhotoAlbum
    {
        private readonly IPhotoStorage _storage;
        private readonly IWallClock _wallClock;
        private readonly ITuned<PhotoTuning> _tuning;
        private readonly ILog _log;
        private readonly List<PhotoFile> _photos = new List<PhotoFile>();

        private PhotoFile _writing;

        /// <summary>Finds the photos that are there.</summary>
        public PhotoAlbum(IPhotoStorage storage, IWallClock wallClock, ITuned<PhotoTuning> tuning, ILog log)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _wallClock = wallClock ?? throw new ArgumentNullException(nameof(wallClock));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _log = log ?? throw new ArgumentNullException(nameof(log));

            foreach (string name in _storage.ListNames())
            {
                if (PhotoFile.TryParse(name, out PhotoFile photo)) _photos.Add(photo);
            }

            _photos.Sort((a, b) => a.Taken.CompareTo(b.Taken));
        }

        /// <summary>Every photo, the oldest first.</summary>
        public IReadOnlyList<PhotoFile> Photos => _photos;

        /// <summary>Raised when a new photo is stored. It is the last one of <see cref="Photos"/>.</summary>
        public event Action<PhotoFile> Added;

        /// <summary>
        /// Stores a photo. Returns false when the one before is still being written; then this one is lost.
        /// </summary>
        /// <param name="day">The day of the shop.</param>
        /// <param name="makePicture">Makes the bytes of the file. It runs on the writing thread.</param>
        public bool TryAdd(int day, Func<byte[]> makePicture)
        {
            if (_storage.IsWriting) return false;

            // The clock of the device may have gone back, and the order of the photos must not.
            long now = new DateTimeOffset(_wallClock.UtcNow).ToUnixTimeMilliseconds();
            if (_photos.Count > 0) now = Math.Max(now, _photos[_photos.Count - 1].Taken + 1);

            _writing = new PhotoFile(now, day);
            _storage.BeginWrite(_writing.Name, makePicture);
            return true;
        }

        /// <summary>Reads a photo. One that cannot be read leaves the list, but its file stays.</summary>
        public bool TryRead(PhotoFile photo, out byte[] picture)
        {
            if (_storage.TryRead(photo.Name, out picture)) return true;

            Forget(photo);
            return false;
        }

        /// <summary>Takes a photo that is no picture out of the list. Its file stays.</summary>
        public void Forget(PhotoFile photo) => _photos.Remove(photo);

        /// <summary>Looks if a write has ended. Call it once per frame.</summary>
        public void Tick()
        {
            if (!_storage.TryTakeResult(out string problem)) return;

            if (problem != null)
            {
                _log.Error("Photo: could not store it: " + problem);
                return;
            }

            _photos.Add(_writing);
            while (_photos.Count > _tuning.Value.Keep)
            {
                _storage.Delete(_photos[0].Name);
                _photos.RemoveAt(0);
            }

            Added?.Invoke(_writing);
        }
    }
}
