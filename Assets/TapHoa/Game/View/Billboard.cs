using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>Places a picture in the shop that faces the camera with the same size on every screen. Main thread only.</summary>
    /// <example><code>Billboard.Place(icon, above, camera.Pose, screen, widthDp: 40f, liftDp: 0f);</code></example>
    internal static class Billboard
    {
        // The picture is drawn this much nearer to the camera, so no wall cuts it. Metres.
        private const float Pull = 1.2f;

        /// <summary>Puts the lower edge of the picture at <paramref name="place"/>, or a little higher.</summary>
        /// <param name="picture">Must have a sprite.</param>
        /// <param name="place">In the shop. Metres.</param>
        /// <param name="pose">The camera of this frame.</param>
        /// <param name="screen">Gives the size of a dp.</param>
        /// <param name="widthDp">Width of the whole sprite.</param>
        /// <param name="liftDp">How far above the place.</param>
        public static void Place(
            SpriteRenderer picture, Vector3 place, in CameraPose pose, IScreenMetrics screen, float widthDp, float liftDp)
        {
            Vector3 near = Vector3.MoveTowards(place, FloorSpace.ToUnity(pose.Floor, pose.Height), Pull);
            var point = new System.Numerics.Vector3(near.x, near.y, near.z);
            float metresPerDp = CameraMath.MetresPerPixel(pose, point, screen.SizePixels.Y) * screen.PixelsPerDp;
            Vector3 size = picture.sprite.bounds.size;
            float scale = widthDp * metresPerDp / size.x;
            Quaternion facing = Quaternion.Euler(pose.PitchDegrees, pose.YawDegrees, 0f);
            Vector3 middle = near + facing * Vector3.up * (size.y * scale / 2f + liftDp * metresPerDp);
            picture.transform.SetPositionAndRotation(middle, facing);
            picture.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
