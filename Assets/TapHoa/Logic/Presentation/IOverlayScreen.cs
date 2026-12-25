using System;

namespace TapHoa.Logic.Presentation
{
    /// <summary>A screen over the shop, such as the photos. The joystick stops meanwhile. Main thread only.</summary>
    /// <example><code>stick.IsEnabled = !photos.IsOpen;</code></example>
    public interface IOverlayScreen
    {
        /// <summary>Whether it is on the screen.</summary>
        bool IsOpen { get; }

        /// <summary>Raised after it opened or closed.</summary>
        event Action OpenChanged;
    }
}
