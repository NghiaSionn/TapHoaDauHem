namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Time that keeps running while the game clock is stopped, for the shopkeeper, the camera and the UI.
    /// Updated once per frame, before any rule system ticks. Rules: ADR-0002, section 1. Main thread only.
    /// </summary>
    public interface IRealTime
    {
        /// <summary>Seconds since the previous frame, from 0 to 0.1.</summary>
        /// <example><code>position += velocity * realTime.RealDelta;</code></example>
        float RealDelta { get; }

        /// <summary>Sum of every <see cref="RealDelta"/> since the scene started, in seconds. Never saved.</summary>
        /// <example><code>bool isOver = realTime.RealTime >= _hideAt;</code></example>
        double RealTime { get; }
    }
}
