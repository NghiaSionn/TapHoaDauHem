using System;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The sides of a body where something fills the empty floor up to the next free cell, so nobody seems to stop in
    /// front of nothing. Rules: ADR-0003, section 5.
    /// </summary>
    [Flags]
    public enum FilledSides : byte
    {
        /// <summary>Nothing stands there.</summary>
        None = 0,

        /// <summary>Towards -x.</summary>
        Left = 1,

        /// <summary>Towards +x.</summary>
        Right = 2,

        /// <summary>Towards the camera, -z.</summary>
        Near = 4,

        /// <summary>Away from the camera, +z.</summary>
        Far = 8,
    }
}
