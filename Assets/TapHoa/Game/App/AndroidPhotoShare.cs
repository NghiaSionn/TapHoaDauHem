using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using UnityEngine.Android;

namespace TapHoa.Game.App
{
    /// <summary>
    /// Puts a photo into the gallery with MediaStore and opens the share sheet of Android. An app may add its own pictures
    /// without a permission from Android 10 (API 29) on. Rules: design/gdd/shop-photo.md, core rules 13 to 15. Main thread
    /// only.
    /// </summary>
    /// <example><code>IPhotoShare share = new AndroidPhotoShare(log);</code></example>
    public sealed class AndroidPhotoShare : IPhotoShare
    {
        private const int FirstVersion = 29;
        private const string JpegType = "image/jpeg";
        private const string Folder = "Pictures/TapHoaDauHem";

        // Intent.FLAG_GRANT_READ_URI_PERMISSION
        private const int MayRead = 1;

        private readonly ILog _log;

        // Where each photo of this session went, so a second share does not save it again.
        private readonly Dictionary<string, string> _saved = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Asks the device for its version once.</summary>
        public AndroidPhotoShare(ILog log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            if (Application.platform != RuntimePlatform.Android) return;

            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            IsSupported = version.GetStatic<int>("SDK_INT") >= FirstVersion;
        }

        /// <inheritdoc/>
        public bool IsSupported { get; }

        /// <inheritdoc/>
        public bool TryShare(string name, byte[] picture)
        {
            if (!IsSupported) return false;

            // Everything here is Java, and any of it may throw.
            try
            {
                using AndroidJavaObject activity = AndroidApplication.currentActivity;
                if (!_saved.TryGetValue(name, out string address))
                {
                    address = Save(activity, name, picture);
                    _saved.Add(name, address);
                }

                OpenSheet(activity, address);
                return true;
            }
            catch (Exception exception)
            {
                // The player may have deleted the picture from the gallery. The next try saves it again.
                _saved.Remove(name);
                _log.Warning("Photo: could not share it: " + exception);
                return false;
            }
        }

        // The picture is pending until it is whole, so no other app sees half of it.
        private static string Save(AndroidJavaObject activity, string name, byte[] picture)
        {
            using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
            using var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media");
            using var images = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
            using var about = new AndroidJavaObject("android.content.ContentValues");
            about.Call("put", "_display_name", name);
            about.Call("put", "mime_type", JpegType);
            about.Call("put", "relative_path", Folder);
            PutNumber(about, "is_pending", 1);

            using var address = resolver.Call<AndroidJavaObject>("insert", images, about);
            if (address == null) throw new InvalidOperationException("the gallery gave no place");

            try
            {
                var bytes = new sbyte[picture.Length];
                Buffer.BlockCopy(picture, 0, bytes, 0, picture.Length);
                using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", address))
                {
                    stream.Call("write", bytes);
                    stream.Call("close");
                }

                about.Call("clear");
                PutNumber(about, "is_pending", 0);
                resolver.Call<int>("update", address, about, null, null);
                return address.Call<string>("toString");
            }
            catch
            {
                resolver.Call<int>("delete", address, null, null);
                throw;
            }
        }

        private static void PutNumber(AndroidJavaObject about, string key, int value)
        {
            using var number = new AndroidJavaObject("java.lang.Integer", value);
            about.Call("put", key, number);
        }

        private static void OpenSheet(AndroidJavaObject activity, string address)
        {
            using var intents = new AndroidJavaClass("android.content.Intent");
            using var addresses = new AndroidJavaClass("android.net.Uri");
            using var clips = new AndroidJavaClass("android.content.ClipData");
            using var uri = addresses.CallStatic<AndroidJavaObject>("parse", address);
            using var send = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
            using var clip = clips.CallStatic<AndroidJavaObject>("newRawUri", "", uri);
            send.Call<AndroidJavaObject>("setType", JpegType).Dispose();
            send.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri).Dispose();

            // Some apps only get the right to read what is in here.
            send.Call("setClipData", clip);
            send.Call<AndroidJavaObject>("addFlags", MayRead).Dispose();
            using var sheet = intents.CallStatic<AndroidJavaObject>("createChooser", send, null);
            activity.Call("startActivity", sheet);
        }
    }
}
