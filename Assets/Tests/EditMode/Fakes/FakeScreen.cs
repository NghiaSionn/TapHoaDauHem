using System.Numerics;
using TapHoa.Logic.Core;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="IScreenMetrics"/> whose measures the test sets.</summary>
    /// <example><code>var screen = new FakeScreen { PixelsPerDp = 2.75f };</code></example>
    public sealed class FakeScreen : IScreenMetrics
    {
        /// <inheritdoc/>
        public float PixelsPerDp { get; set; } = 1f;

        /// <inheritdoc/>
        public Vector2 SizePixels { get; set; } = new Vector2(2400f, 1080f);

        /// <inheritdoc/>
        public float SafeBottomPixels { get; set; }

        /// <inheritdoc/>
        public ScreenRect SafeAreaPixels => new ScreenRect(new Vector2(0f, SafeBottomPixels), SizePixels);
    }
}
