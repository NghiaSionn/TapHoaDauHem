using TapHoa.Logic.Core;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Reads where the shop camera looks. The view of the camera epic takes its place. Main thread only.
    /// </summary>
    internal sealed class CameraYaw : ICameraView
    {
        private readonly Transform _camera;

        /// <summary>The camera must live as long as this object.</summary>
        public CameraYaw(Camera camera)
        {
            _camera = camera.transform;
        }

        /// <inheritdoc/>
        public float YawDegrees => _camera.eulerAngles.y;
    }
}
