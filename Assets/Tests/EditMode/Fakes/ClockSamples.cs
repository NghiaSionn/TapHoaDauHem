using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>Clock numbers for tests.</summary>
    /// <example><code>ClockTuning fast = ClockSamples.Tuning(maxDelta: 0.5f, timeScale: 10f);</code></example>
    public static class ClockSamples
    {
        /// <summary>Returns the numbers of the MVP, except for those given.</summary>
        public static ClockTuning Tuning(
            float morningHold = 80f,
            float afternoonHold = 50f,
            float nightHold = 50f,
            float blendLength = 20f,
            float awayResetMinutes = 10f,
            float maxDelta = 0.25f,
            float timeScale = 1f) =>
            new ClockTuning(
                morningHold, afternoonHold, nightHold, blendLength, awayResetMinutes, maxDelta, timeScale);

        /// <summary>Returns the clock's save data.</summary>
        public static string Save(double timeOfDay, int dayCount = 1, double gameTime = 0) =>
            System.FormattableString.Invariant(
                $"{{\"v\":1,\"game_time\":{gameTime:R},\"time_of_day\":{timeOfDay:R},\"day_count\":{dayCount}}}");
    }
}
