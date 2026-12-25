using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Draws the small photo in the corner and the screen with the photos, and passes touches on to
    /// <see cref="PhotoViewer"/>. Rules: design/gdd/shop-photo.md, core rules 9 to 13; ADR-0012. Main thread only.
    /// </summary>
    /// <example><code>photoScreenView.LateTick(); // after PanelView</code></example>
    public sealed class PhotoScreenView : GameView
    {
        // The look, in seconds, dp and parts of the screen.
        private const float PopTime = 0.2f;
        private const float OpenTime = 0.2f;
        private const float TurnTime = 0.15f;
        private const float ShakeTime = 0.3f;
        private const float ShakeWay = 6f;
        private const float BackAlpha = 0.6f;
        private const float PhotoShare = 0.8f;
        private const float PhotoAspect = 16f / 9f;
        private const float ButtonRoom = 152f; // a round button with air, on both sides

        [SerializeField, Tooltip("Switched off when there is nothing to see.")]
        private Canvas _canvas;

        [SerializeField, Tooltip("Off when nothing here can be touched.")]
        private GraphicRaycaster _raycaster;

        [SerializeField, Tooltip("The small photo. Its pivot is its middle.")]
        private Button _thumb;

        [SerializeField, Tooltip("The picture of the small photo.")]
        private RawImage _thumbPicture;

        [SerializeField, Tooltip("Everything of the big screen.")]
        private GameObject _screen;

        [SerializeField, Tooltip("The dark sheet. A tap on it closes the screen.")]
        private Button _back;

        [SerializeField, Tooltip("The photo and its edge.")]
        private RectTransform _photo;

        [SerializeField, Tooltip("The picture of the big photo.")]
        private RawImage _photoPicture;

        [SerializeField, Tooltip("One photo back.")]
        private Button _older;

        [SerializeField, Tooltip("One photo forward.")]
        private Button _newer;

        [SerializeField, Tooltip("Saves the photo to the device and shares it.")]
        private Button _share;

        [SerializeField, Tooltip("Closes the screen.")]
        private Button _close;

        private PhotoViewer _viewer;
        private PhotoPictures _pictures;
        private IScreenMetrics _metrics;
        private IRealTime _time;
        private ICommandRunner _commands;

        private bool _wasThumbShown;
        private TimedMotion _thumbMotion;
        private bool _wasOpen;
        private TimedMotion _openMotion;
        private PhotoFile _drawn;
        private TimedMotion _turnMotion;
        private TimedMotion _shake;
        private float _shareX;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _canvas != null && _raycaster != null && _thumb != null && _thumbPicture != null
            && _screen != null && _back != null && _photo != null && _photoPicture != null && _older != null
            && _newer != null && _share != null && _close != null;

        /// <summary>Connects the view.</summary>
        public void Bind(
            PhotoViewer viewer, PhotoPictures pictures, IScreenMetrics metrics, IRealTime time, ICommandRunner commands)
        {
            _viewer = viewer;
            _pictures = pictures;
            _metrics = metrics;
            _time = time;
            _commands = commands;
            _shareX = ((RectTransform)_share.transform).anchoredPosition.x;
            _canvas.enabled = _raycaster.enabled = false;
            _thumb.gameObject.SetActive(false);
            _screen.SetActive(false);
            _thumb.onClick.AddListener(OnOpen);
            _back.onClick.AddListener(OnClose);
            _close.onClick.AddListener(OnClose);
            _older.onClick.AddListener(OnOlder);
            _newer.onClick.AddListener(OnNewer);
            _share.onClick.AddListener(OnShare);
            _viewer.ShareFailed += OnShareFailed;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_viewer == null) return;

            _thumb.onClick.RemoveListener(OnOpen);
            _back.onClick.RemoveListener(OnClose);
            _close.onClick.RemoveListener(OnClose);
            _older.onClick.RemoveListener(OnOlder);
            _newer.onClick.RemoveListener(OnNewer);
            _share.onClick.RemoveListener(OnShare);
            _viewer.ShareFailed -= OnShareFailed;
            _viewer = null;
        }

        /// <summary>Draws both. Call it once per frame.</summary>
        public void LateTick()
        {
            DrawThumb();
            DrawScreen();
            bool isAnything = _thumb.gameObject.activeSelf || _screen.activeSelf;
            if (_canvas.enabled != isAnything) _canvas.enabled = isAnything;
            bool isTouchable = _viewer.IsThumbShown || _viewer.IsOpen;
            if (_raycaster.enabled != isTouchable) _raycaster.enabled = isTouchable;
        }

        private void DrawThumb()
        {
            bool isShown = _viewer.IsThumbShown;
            if (isShown && !_wasThumbShown)
            {
                if (!_pictures.TryGetNewest(out Texture2D picture)) return;

                _thumbPicture.texture = picture;
            }

            if (isShown != _wasThumbShown)
            {
                _wasThumbShown = isShown;
                _thumbMotion = new TimedMotion(_time.RealTime, PopTime);
            }

            float progress = _thumbMotion.Progress(_time.RealTime);
            bool isThere = isShown || progress < 1f && !_viewer.IsOpen && _thumb.gameObject.activeSelf;
            UiParts.Show(_thumb.gameObject, isThere);
            if (isThere) UiParts.Scale(_thumb.transform, isShown ? Ease.OutBack(progress) : 1f - Ease.Smooth(progress));
        }

        private void DrawScreen()
        {
            // First: it may close the screen, when no photo can be read any more.
            bool hasPicture = _pictures.TryGetCurrent(out Texture2D picture);
            bool isOpen = _viewer.IsOpen && hasPicture;
            UiParts.Show(_screen, isOpen);
            if (!isOpen)
            {
                _wasOpen = false;
                return;
            }

            double now = _time.RealTime;
            if (!_wasOpen)
            {
                _wasOpen = true;
                _openMotion = new TimedMotion(now, OpenTime);
                _drawn = _viewer.Current;
                _turnMotion = default;
            }
            else if (!_drawn.Equals(_viewer.Current))
            {
                _drawn = _viewer.Current;
                _turnMotion = new TimedMotion(now, TurnTime);
            }

            if (_photoPicture.texture != picture) _photoPicture.texture = picture;
            PlacePhoto();
            float open = _openMotion.Progress(now);
            Color dark = _back.image.color;
            dark.a = BackAlpha * open;
            if (_back.image.color != dark) _back.image.color = dark;
            UiParts.Scale(_photo, Ease.OutBack(open) * (0.94f + 0.06f * Ease.Smooth(_turnMotion.Progress(now))));
            UiParts.Show(_older.gameObject, _viewer.HasOlder);
            UiParts.Show(_newer.gameObject, _viewer.HasNewer);
            UiParts.Show(_share.gameObject, _viewer.CanShare);

            var share = (RectTransform)_share.transform;
            float x = _shareX + UiParts.Shake(_shake.Progress(now)) * ShakeWay;
            if (share.anchoredPosition.x != x) share.anchoredPosition = new Vector2(x, share.anchoredPosition.y);
        }

        // As high as it may be, unless the buttons beside it would leave the screen.
        private void PlacePhoto()
        {
            ScreenRect safe = _metrics.SafeAreaPixels;
            float dp = _metrics.PixelsPerDp;
            float height = Mathf.Min(
                (safe.Max.Y - safe.Min.Y) / dp * PhotoShare,
                ((safe.Max.X - safe.Min.X) / dp - ButtonRoom) / PhotoAspect);
            var size = new Vector2(height * PhotoAspect, height);
            if (_photo.sizeDelta != size) _photo.sizeDelta = size;
        }

        private void OnOpen() => _commands.Run(_viewer.OpenNewest);

        private void OnClose() => _commands.Run(_viewer.Close);

        private void OnOlder() => _commands.Run(_viewer.ShowOlder);

        private void OnNewer() => _commands.Run(_viewer.ShowNewer);

        private void OnShare() => _commands.Run(_viewer.Share);

        private void OnShareFailed() => _shake = new TimedMotion(_time.RealTime, ShakeTime);
    }
}
