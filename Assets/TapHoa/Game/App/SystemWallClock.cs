using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Game.App
{
    /// <summary>The game's <see cref="IWallClock"/>. Reads the device clock. Thread-safe, allocates nothing.</summary>
    /// <example><code>IWallClock wallClock = new SystemWallClock();</code></example>
    public sealed class SystemWallClock : IWallClock
    {
        /// <inheritdoc/>
        public DateTime UtcNow => DateTime.UtcNow;
    }
}
