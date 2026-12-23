using TapHoa.Game.View;
using TapHoa.Logic.Core;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Cameras
{
    /// <summary>
    /// Works out where a point is on the screen, from Unity's own matrices and not from CameraMath: the tests must not
    /// check the formulas with themselves. On the screen -1 is left or bottom, 1 is right or top.
    /// </summary>
    /// <example><code>Vector2 onScreen = new TestEye(pose, 16f / 9f).Project(new Vector3(2f, 0f, 1f));</code></example>
    internal sealed class TestEye
    {
        private readonly Vector3 _position;
        private readonly Quaternion _rotation;
        private readonly Matrix4x4 _projection;

        public TestEye(CameraPose pose, float aspect)
        {
            _position = FloorSpace.ToUnity(pose.Floor, pose.Height);
            _rotation = Quaternion.Euler(pose.PitchDegrees, pose.YawDegrees, 0f);
            _projection = Matrix4x4.Perspective(pose.VerticalFov, aspect, 0.1f, 1000f);
        }

        public Vector2 Project(Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(_rotation) * (point - _position);
            return local.z <= 0f
                ? new Vector2(float.NaN, float.NaN)
                : (Vector2)_projection.MultiplyPoint(new Vector3(local.x, local.y, -local.z));
        }

        public bool Sees(Vector3 point)
        {
            Vector2 onScreen = Project(point);
            return Mathf.Abs(onScreen.x) <= 1f && Mathf.Abs(onScreen.y) <= 1f;
        }

        /// <summary>Returns the ray through a point of the screen.</summary>
        public Ray RayThrough(float x, float y)
        {
            Vector3 local = _projection.inverse.MultiplyPoint(new Vector3(x, y, 0f));
            return new Ray(_position, _rotation * new Vector3(local.x, local.y, -local.z));
        }
    }
}
