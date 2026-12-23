using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="IWallClock"/> that stands still until the test moves it.</summary>
    /// <example><code>wallClock.UtcNow = wallClock.UtcNow.AddMinutes(5);</code></example>
    public sealed class FakeWallClock : IWallClock
    {
        /// <inheritdoc/>
        public DateTime UtcNow { get; set; } = new DateTime(2026, 12, 23, 20, 0, 0, DateTimeKind.Utc);
    }
}
