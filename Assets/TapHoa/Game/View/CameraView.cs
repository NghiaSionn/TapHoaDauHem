using TapHoa.Logic.Core;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Puts the camera of the shop where <see cref="ICameraRig"/> says. The only place that sets its transform and its
    /// field of view. Rules: ADR-0008, sections 4 and 5. Main thread only.
    /// </summary>
    /// <example><code>
    /// _cameraView.Bind(cameraRig);
    /// _cameraView.LateTick(); // every LateUpdate, after the rig and before every other view
    /// </code></example>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraView : GameView, ICameraView
    {
        private ICameraRig _rig;
        private Camera _camera;

        /// <inheritdoc/>
        public float YawDegrees => transform.eulerAngles.y;

        /// <summary>Connects the view.</summary>
        public void Bind(ICameraRig rig)
        {
            _rig = rig;
            _camera = GetComponent<Camera>();
        }

        /// <inheritdoc/>
        public override void Unbind() => _rig = null;

        /// <summary>Moves the camera. Call it once per frame, after the rig.</summary>
        public void LateTick()
        {
            CameraPose pose = _rig.Pose;

            // The screen has had no size yet. The camera stays where the scene has it.
            if (pose.VerticalFov <= 0f) return;

            transform.SetPositionAndRotation(
                FloorSpace.ToUnity(pose.Floor, pose.Height), Quaternion.Euler(pose.PitchDegrees, pose.YawDegrees, 0f));
            _camera.fieldOfView = pose.VerticalFov;
        }

        /// <inheritdoc/>
        public bool TryScreenToFloor(NVector2 screen, out NVector2 floor)
        {
            Ray ray = _camera.ScreenPointToRay(new Vector3(screen.X, screen.Y));
            if (ray.direction.y >= 0f)
            {
                floor = NVector2.Zero;
                return false;
            }

            floor = FloorSpace.ToFloor(ray.GetPoint(ray.origin.y / -ray.direction.y));
            return true;
        }

        /// <inheritdoc/>
        public NVector2 FloorToScreen(NVector2 floor, float height)
        {
            Vector3 pixels = _camera.WorldToScreenPoint(FloorSpace.ToUnity(floor, height));
            return new NVector2(pixels.x, pixels.y);
        }
    }
}
