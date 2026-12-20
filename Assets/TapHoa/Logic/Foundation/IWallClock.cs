using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>The device's real date and time. Rules: ADR-0001, Key Interfaces.</summary>
    public interface IWallClock
    {
        /// <summary>The current time in UTC, with <see cref="DateTime.Kind"/> set to Utc.</summary>
        /// <example><code>TimeSpan away = wallClock.UtcNow - lastSaveTime;</code></example>
        DateTime UtcNow { get; }
    }
}
