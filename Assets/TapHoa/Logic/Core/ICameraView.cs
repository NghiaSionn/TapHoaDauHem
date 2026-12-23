namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The camera as the rules see it, implemented by a view. The camera epic adds the change between a screen point
    /// and the floor. Rules: ADR-0008, section 5. Main thread only.
    /// </summary>
    public interface ICameraView
    {
        /// <summary>
        /// Where the camera looks, from the last frame: 0 is along +z, clockwise from above. Always 0 in the MVP.
        /// </summary>
        float YawDegrees { get; }
    }
}
