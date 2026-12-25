using System;

namespace TapHoa.Logic.Presentation
{
    /// <summary>Whether the photos are on the screen. The joystick stops meanwhile. Main thread only.</summary>
    /// <example><code>stick.IsEnabled = !photos.IsOpen;</code></example>
    public interface IPhotoScreen
    {
        /// <summary>Whether the photos are on the screen.</summary>
        bool IsOpen { get; }

        /// <summary>Raised after the screen opened or closed.</summary>
        event Action OpenChanged;
    }
}
