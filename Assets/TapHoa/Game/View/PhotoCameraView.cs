using System;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Takes the photo of the day: draws the whole shop with a camera of its own, puts the paper frame around it, and
    /// gives the pixels to the album. The camera of the player does not move. Rules: design/gdd/shop-photo.md, core rules 2
    /// to 6; ADR-0013. Main thread only.
    /// </summary>
    /// <example><code>photoCameraView.LateTick(); // after every other view, so all of them are at their place</code></example>
    public sealed class PhotoCameraView : GameView
    {
        // The size of the file, and of the shop in it. The frame of the scene is laid out for exactly these.
        private const int Width = 1280;
        private const int Height = 720;
        private const int ShopWidth = 1232;
        private const int ShopHeight = 584;

        // The shop is drawn this much larger, and the edges get smooth when the frame takes it in.
        private const int Oversize = 2;
        private const int DepthBits = 24;

        [SerializeField, Tooltip("Looks at the shop. Switched off: it only draws on request.")]
        private Camera _shopCamera;

        [SerializeField, Tooltip("Looks at the frame, straight on. Switched off too.")]
        private Camera _frameCamera;

        [SerializeField, Tooltip("The paper with the photo, far below the shop. Switched off between photos.")]
        private Canvas _frame;

        [SerializeField, Tooltip("The shop on the paper.")]
        private RawImage _picture;

        [SerializeField, Tooltip("Shop photo of today.")]
        private TMP_Text _title;

        [SerializeField, Tooltip("The number of the day.")]
        private TMP_Text _day;

        [SerializeField, Tooltip("What a regular said.")]
        private TMP_Text _line;

        [SerializeField, Tooltip("Who said it.")]
        private TMP_Text _speaker;

        [SerializeField, Tooltip("The name of the shop.")]
        private TMP_Text _shopName;

        [SerializeField, Tooltip("Every text of the game.")]
        private UiTextAsset _texts;

        private PhotoMoment _moment;
        private PhotoAlbum _album;
        private IShopLayoutRead _layout;
        private ITuned<CameraTuning> _cameraTuning;
        private ITuned<PhotoTuning> _tuning;
        private ILog _log;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _shopCamera != null && _frameCamera != null && _frame != null && _picture != null
            && _title != null && _day != null && _line != null && _speaker != null && _shopName != null && _texts != null;

        /// <summary>Connects the view.</summary>
        public void Bind(
            PhotoMoment moment, PhotoAlbum album, IShopLayoutRead layout, ITuned<CameraTuning> cameraTuning,
            ITuned<PhotoTuning> tuning, ILog log)
        {
            _moment = moment;
            _album = album;
            _layout = layout;
            _cameraTuning = cameraTuning;
            _tuning = tuning;
            _log = log;
            _shopCamera.enabled = _frameCamera.enabled = false;
            _frame.gameObject.SetActive(false);
            _title.text = _texts.Get(UiTextId.PhotoTitle);
            _shopName.text = _texts.Get(UiTextId.ShopName);
        }

        /// <inheritdoc/>
        public override void Unbind() => _moment = null;

        /// <summary>Takes a photo when it is time. Call it once per frame, after every other view of the shop.</summary>
        public void LateTick()
        {
            if (_moment.TryTake(out PhotoNote note)) Take(note);
        }

        private void Take(PhotoNote note)
        {
            RenderTexture shop = GetTarget(ShopWidth * Oversize, ShopHeight * Oversize);
            RenderTexture photo = GetTarget(Width, Height);
            try
            {
                Aim();
                Write(note);
                _frame.gameObject.SetActive(true);
                _picture.texture = shop;
                Canvas.ForceUpdateCanvases();
                if (!TryDraw(_shopCamera, shop) || !TryDraw(_frameCamera, photo))
                {
                    _log.Error("Photo: this device cannot draw into a texture");
                    return;
                }

                Read(photo, note.Day);
            }
            finally
            {
                _picture.texture = null;
                _frame.gameObject.SetActive(false);
                RenderTexture.ReleaseTemporary(shop);
                RenderTexture.ReleaseTemporary(photo);
            }
        }

        private void Aim()
        {
            FloorRect map = CameraMath.MapOf(_layout);
            CameraTuning tuning = _cameraTuning.Value;
            const float aspect = (float)ShopWidth / ShopHeight;
            float fov = CameraMath.VerticalFov(tuning.BaseFov, aspect);
            CameraPose pose = CameraMath.Fit(map, tuning.DecorFitMargin, _tuning.Value.Pitch, fov, aspect, 0f);
            _shopCamera.transform.SetPositionAndRotation(
                FloorSpace.ToUnity(pose.Floor, pose.Height), Quaternion.Euler(pose.PitchDegrees, pose.YawDegrees, 0f));
            _shopCamera.fieldOfView = pose.VerticalFov;
            _shopCamera.aspect = aspect;
        }

        private void Write(PhotoNote note)
        {
            _day.SetText(_texts.Get(UiTextId.PhotoDay), note.Day);
            _line.text = note.Line ?? "";
            _speaker.text = note.Speaker ?? "";
        }

        private static RenderTexture GetTarget(int width, int height) =>
            RenderTexture.GetTemporary(width, height, DepthBits, GraphicsFormat.R8G8B8A8_SRGB);

        private static bool TryDraw(Camera camera, RenderTexture target)
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            if (!RenderPipeline.SupportsRenderRequest(camera, request)) return false;

            RenderPipeline.SubmitRenderRequest(camera, request);
            return true;
        }

        // The graphics chip works some frames behind. Waiting for it would stop the game.
        private void Read(RenderTexture photo, int day)
        {
            if (SystemInfo.supportsAsyncGPUReadback)
            {
                AsyncGPUReadback.Request(photo, 0, GraphicsFormat.R8G8B8A8_SRGB, result => OnRead(result, day));
                return;
            }

            var copy = new Texture2D(Width, Height, GraphicsFormat.R8G8B8A8_SRGB, TextureCreationFlags.None);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = photo;
            copy.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0, false);
            RenderTexture.active = before;
            Store(copy.GetRawTextureData(), day);
            Destroy(copy);
        }

        private void OnRead(AsyncGPUReadbackRequest result, int day)
        {
            // The shop was closed meanwhile.
            if (_moment == null) return;

            if (result.hasError) _log.Error("Photo: could not read the picture back");
            else Store(result.GetData<byte>().ToArray(), day);
        }

        private void Store(byte[] pixels, int day)
        {
            int quality = _tuning.Value.Quality;
            Func<byte[]> encode = () => ImageConversion.EncodeArrayToJPG(
                pixels, GraphicsFormat.R8G8B8A8_SRGB, Width, Height, 0, quality);
            if (!_album.TryAdd(day, encode)) _log.Warning("Photo: the one before is still being written");
        }
    }
}
