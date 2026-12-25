using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// The small photo in the corner and the screen that shows the photos. The game goes on behind it. Rules:
    /// design/gdd/shop-photo.md, core rules 9 to 13. Main thread only.
    /// </summary>
    /// <example><code>
    /// viewer.OpenNewest();
    /// if (viewer.HasOlder) viewer.ShowOlder();
    /// viewer.Close();
    /// </code></example>
    public sealed class PhotoViewer : IOverlayScreen
    {
        // The list of apps needs a moment to come up. A second tap before that must not open a second one.
        private const double ShareLockTime = 1.0;

        private readonly PhotoAlbum _album;
        private readonly IComputerPanel _panel;
        private readonly IDecorSession _decor;
        private readonly IPhotoShare _share;
        private readonly IRealTime _time;
        private readonly ITuned<PhotoTuning> _tuning;

        private bool _isThumbWaiting;
        private double _thumbSince;
        private double _shareLockedUntil = double.NegativeInfinity;

        /// <summary>Starts closed.</summary>
        public PhotoViewer(
            PhotoAlbum album, IComputerPanel panel, IDecorSession decor, IPhotoShare share, IRealTime time,
            ITuned<PhotoTuning> tuning)
        {
            _album = album ?? throw new ArgumentNullException(nameof(album));
            _panel = panel ?? throw new ArgumentNullException(nameof(panel));
            _decor = decor ?? throw new ArgumentNullException(nameof(decor));
            _share = share ?? throw new ArgumentNullException(nameof(share));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _album.Added += photo => _isThumbWaiting = true;
        }

        /// <summary>Whether the newest photo is in the corner now.</summary>
        public bool IsThumbShown { get; private set; }

        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <summary>The photo on the screen, while <see cref="IsOpen"/>.</summary>
        public PhotoFile Current { get; private set; }

        /// <summary>Whether there is any photo to look at.</summary>
        public bool HasPhotos => _album.Photos.Count > 0;

        /// <summary>The photo of the corner and of the computer panel, while <see cref="HasPhotos"/>.</summary>
        public PhotoFile Newest => _album.Photos[_album.Photos.Count - 1];

        /// <summary>Whether there is an older photo than <see cref="Current"/>.</summary>
        public bool HasOlder => IsOpen && TryFind(-1, out _);

        /// <summary>Whether there is a newer photo than <see cref="Current"/>.</summary>
        public bool HasNewer => IsOpen && TryFind(1, out _);

        /// <summary>Whether this device can share.</summary>
        public bool CanShare => _share.IsSupported;

        /// <inheritdoc/>
        public event Action OpenChanged;

        /// <summary>Raised when sharing failed.</summary>
        public event Action ShareFailed;

        /// <summary>Opens the screen at the newest photo. Does nothing without a photo.</summary>
        public void OpenNewest()
        {
            if (IsOpen || !HasPhotos) return;

            Current = Newest;
            IsOpen = true;
            IsThumbShown = _isThumbWaiting = false;
            OpenChanged?.Invoke();
        }

        /// <summary>Goes one photo back.</summary>
        public void ShowOlder() => Turn(-1);

        /// <summary>Goes one photo forward.</summary>
        public void ShowNewer() => Turn(1);

        /// <summary>Closes the screen.</summary>
        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            OpenChanged?.Invoke();
        }

        /// <summary>Saves the photo to the gallery of the device and lets the player pick an app to send it with.</summary>
        public void Share()
        {
            if (!IsOpen || !CanShare || _time.RealTime < _shareLockedUntil) return;

            _shareLockedUntil = _time.RealTime + ShareLockTime;
            if (!_album.TryRead(Current, out byte[] picture) || !_share.TryShare(Current.Name, picture))
            {
                ShareFailed?.Invoke();
            }
        }

        /// <summary>Goes on to another photo, for the file of this one is no picture. Closes when there is none.</summary>
        public void SkipBroken(PhotoFile photo)
        {
            _album.Forget(photo);
            if (!HasPhotos) IsThumbShown = false;
            if (!IsOpen || !Current.Equals(photo)) return;

            if (TryFind(-1, out PhotoFile other) || TryFind(1, out other)) Current = other;
            else Close();
        }

        /// <summary>Shows and hides the small photo. Call it once per frame, after the panel.</summary>
        public void Tick()
        {
            bool isFree = _panel.State == PanelState.Closed && !_decor.IsActive && !IsOpen;
            double now = _time.RealTime;
            if (IsThumbShown && !isFree)
            {
                // It had not had its whole time, so it comes again.
                IsThumbShown = false;
                _isThumbWaiting = true;
            }

            if (_isThumbWaiting && isFree && HasPhotos)
            {
                _isThumbWaiting = false;
                IsThumbShown = true;
                _thumbSince = now;
            }

            if (IsThumbShown && now - _thumbSince >= _tuning.Value.ThumbTime) IsThumbShown = false;
        }

        private void Turn(int way)
        {
            if (IsOpen && TryFind(way, out PhotoFile photo)) Current = photo;
        }

        // By time, not by place: the photo on the screen may have left the album.
        private bool TryFind(int way, out PhotoFile found)
        {
            found = default;
            bool isFound = false;
            for (int i = 0; i < _album.Photos.Count; i++)
            {
                PhotoFile photo = _album.Photos[i];
                if (way < 0 ? photo.Taken >= Current.Taken : photo.Taken <= Current.Taken) continue;
                if (isFound && (way < 0 ? photo.Taken < found.Taken : photo.Taken > found.Taken)) continue;

                found = photo;
                isFound = true;
            }

            return isFound;
        }
    }
}
