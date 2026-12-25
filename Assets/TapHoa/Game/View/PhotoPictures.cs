using System;
using TapHoa.Logic.Presentation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Photos as textures. It holds two at most: the newest one, and the one on the screen when that is another. Main
    /// thread only.
    /// </summary>
    /// <example><code>if (pictures.TryGetNewest(out Texture2D picture)) image.texture = picture;</code></example>
    public sealed class PhotoPictures : IDisposable
    {
        private readonly PhotoAlbum _album;
        private readonly PhotoViewer _viewer;
        private readonly Slot _newest = new Slot();
        private readonly Slot _shown = new Slot();

        /// <summary>Loads nothing yet.</summary>
        public PhotoPictures(PhotoAlbum album, PhotoViewer viewer)
        {
            _album = album ?? throw new ArgumentNullException(nameof(album));
            _viewer = viewer ?? throw new ArgumentNullException(nameof(viewer));
        }

        /// <summary>Returns the newest photo that is a picture. False when there is none.</summary>
        public bool TryGetNewest(out Texture2D picture)
        {
            while (_viewer.HasPhotos)
            {
                if (TryLoad(_newest, _viewer.Newest, out picture)) return true;
            }

            picture = null;
            return false;
        }

        /// <summary>
        /// Returns the photo on the screen. One that is no picture is skipped, and the screen closes when none is left.
        /// </summary>
        public bool TryGetCurrent(out Texture2D picture)
        {
            while (_viewer.IsOpen)
            {
                PhotoFile photo = _viewer.Current;
                Slot slot = _newest.Holds(photo) ? _newest : _shown;
                if (TryLoad(slot, photo, out picture)) return true;
            }

            picture = null;
            return false;
        }

        /// <summary>Gives the memory back.</summary>
        public void Dispose()
        {
            _newest.Clear();
            _shown.Clear();
        }

        private bool TryLoad(Slot slot, PhotoFile photo, out Texture2D picture)
        {
            picture = slot.Texture;
            if (slot.Holds(photo)) return true;

            if (_album.TryRead(photo, out byte[] bytes) && slot.Load(photo, bytes))
            {
                picture = slot.Texture;
                return true;
            }

            _viewer.SkipBroken(photo);
            return false;
        }

        private sealed class Slot
        {
            private PhotoFile _photo;
            private bool _isFilled;

            public Texture2D Texture { get; private set; }

            public bool Holds(PhotoFile photo) => _isFilled && Texture != null && _photo.Equals(photo);

            public bool Load(PhotoFile photo, byte[] bytes)
            {
                Clear();
                Texture = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = "Photo", wrapMode = TextureWrapMode.Clamp };
                _photo = photo;
                _isFilled = Texture.LoadImage(bytes, true);
                if (!_isFilled) Clear();
                return _isFilled;
            }

            public void Clear()
            {
                if (Texture != null)
                {
                    if (Application.isPlaying) Object.Destroy(Texture);
                    else Object.DestroyImmediate(Texture);
                }

                Texture = null;
                _isFilled = false;
            }
        }
    }
}
