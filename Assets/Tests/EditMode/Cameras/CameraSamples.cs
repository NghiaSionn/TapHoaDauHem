using TapHoa.Logic.Core;

namespace TapHoa.Tests.EditMode.Cameras
{
    /// <summary>The numbers of the MVP for the tests of the camera.</summary>
    /// <example><code>CameraTuning slow = CameraSamples.Numbers(followRate: 3f);</code></example>
    internal static class CameraSamples
    {
        /// <summary>The whole map of tier 1.</summary>
        public static readonly FloorRect Map = new FloorRect(-4f, 8f, -3.5f, 3.25f);

        /// <summary>Where the camera may look on tier 1.</summary>
        public static readonly FloorRect Frame = new FloorRect(-2f, 5f, -2.8f, 1.8f);

        /// <summary>The numbers of the MVP. The test names the ones it changes.</summary>
        public static CameraTuning Numbers(
            float pitch = 50f, float height = 6.6f, float back = 5.4f, float baseFov = 60f, float followRate = 5f,
            float decorPitch = 64f, float decorFitMargin = 0.04f) =>
            new CameraTuning(pitch, height, back, baseFov, followRate, decorPitch, decorFitMargin);
    }
}
