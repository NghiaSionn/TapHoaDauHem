using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>Where the camera is and what it sees. Immutable. The default value is not a usable pose.</summary>
    /// <example><code>
    /// var pose = new CameraPose(new Vector2(1.2f, -5.7f), height: 6.6f, pitchDegrees: 50f, yawDegrees: 0f,
    ///     verticalFov: 60f);
    /// </code></example>
    public readonly struct CameraPose
    {
        /// <summary>The floor point right below the camera, in metres.</summary>
        public readonly Vector2 Floor;

        /// <summary>Height above the floor, in metres.</summary>
        public readonly float Height;

        /// <summary>How far the camera looks down: 0 is level, 90 is straight down.</summary>
        public readonly float PitchDegrees;

        /// <summary>Where the camera looks: 0 is along +z, clockwise from above. Always 0 in the MVP.</summary>
        public readonly float YawDegrees;

        /// <summary>The angle between the lower and the upper edge of the picture, in degrees.</summary>
        public readonly float VerticalFov;

        /// <summary>Creates a pose from its numbers.</summary>
        public CameraPose(Vector2 floor, float height, float pitchDegrees, float yawDegrees, float verticalFov)
        {
            Floor = floor;
            Height = height;
            PitchDegrees = pitchDegrees;
            YawDegrees = yawDegrees;
            VerticalFov = verticalFov;
        }
    }
}
