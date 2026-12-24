using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>Real time that the test sets.</summary>
    /// <example><code>time.RealTime += 0.3;</code></example>
    public sealed class FakeRealTime : IRealTime
    {
        public float RealDelta { get; set; }

        public double RealTime { get; set; } = 100;
    }
}
