namespace TapHoa.Logic.Core
{
    /// <summary>Where the camera has to be in this frame. Rules: ADR-0008, section 4. Main thread only.</summary>
    /// <example><code>if (!cameraRig.IsSettled) return; // no dragging while the camera moves</code></example>
    public interface ICameraRig
    {
        /// <summary>The pose of this frame. The default value until the screen has a size.</summary>
        CameraPose Pose { get; }

        /// <summary>
        /// False while the camera goes to or from the decorate view, from the moment the decorate mode starts or ends.
        /// </summary>
        bool IsSettled { get; }
    }
}
