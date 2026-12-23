using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Why the game clock is stopped. It runs only when there is no reason left. Rules: ADR-0002, section 2.
    /// </summary>
    [Flags]
    public enum PauseReason
    {
        /// <summary>No reason: the clock runs.</summary>
        None = 0,

        /// <summary>The player is decorating. Only the decorate mode adds and removes it.</summary>
        Decor = 1,

        /// <summary>The app is in the background. Only GameRoot adds and removes it.</summary>
        Background = 2,

        /// <summary>The settings screen is open. Not used in the MVP.</summary>
        Settings = 4,
    }
}
