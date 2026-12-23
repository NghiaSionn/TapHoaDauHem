using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The balance numbers of the game clock. Immutable. Rules: design/gdd/day-night-clock.md, Formulas and Tuning
    /// Knobs. The clock may only use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float dayLength = tuning.Value.DayLength; // 240 in the MVP</code></example>
    public sealed class ClockTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        /// <example><code>
        /// var tuning = new ClockTuning(morningHold: 80f, afternoonHold: 50f, nightHold: 50f, blendLength: 20f,
        ///     awayResetMinutes: 10f, maxDelta: 0.25f, timeScale: 1f);
        /// </code></example>
        public ClockTuning(
            float morningHold,
            float afternoonHold,
            float nightHold,
            float blendLength,
            float awayResetMinutes,
            float maxDelta,
            float timeScale)
        {
            MorningHold = morningHold;
            AfternoonHold = afternoonHold;
            NightHold = nightHold;
            BlendLength = blendLength;
            AwayResetMinutes = awayResetMinutes;
            MaxDelta = maxDelta;
            TimeScale = timeScale;
        }

        /// <summary>Seconds the morning light stays the same.</summary>
        public float MorningHold { get; }

        /// <summary>Seconds the afternoon light stays the same.</summary>
        public float AfternoonHold { get; }

        /// <summary>Seconds the night light stays the same.</summary>
        public float NightHold { get; }

        /// <summary>Seconds each of the three turns between phases takes.</summary>
        public float BlendLength { get; }

        /// <summary>Away for this many minutes or more, the player comes back to a new morning.</summary>
        public float AwayResetMinutes { get; }

        /// <summary>The longest real time one frame may add, in seconds.</summary>
        public float MaxDelta { get; }

        /// <summary>Speed of the clock. 1 in real play.</summary>
        public float TimeScale { get; }

        /// <summary>Second of the day at which the turn to the afternoon starts.</summary>
        public float AfternoonStart => MorningHold;

        /// <summary>Second of the day at which dusk starts.</summary>
        public float NightStart => AfternoonStart + BlendLength + AfternoonHold;

        /// <summary>Second of the day at which dawn starts.</summary>
        public float DawnStart => NightStart + BlendLength + NightHold;

        /// <summary>Seconds in one day.</summary>
        public float DayLength => DawnStart + BlendLength;

        /// <summary>
        /// Adds an error for each number outside its range in the GDD's formulas, and a warning for each number
        /// that is only outside its safe range. A time scale other than 1 is a warning.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>ClockTuning.Check(Read(), name, problems);</code></example>
        public static void Check(ClockTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // GDD, sections Formulas (range) and Tuning Knobs (safe range). Change them together with it.
            check.Number("morning hold", tuning.MorningHold, 20f, 200f, 40f, 150f);
            check.Number("afternoon hold", tuning.AfternoonHold, 20f, 200f, 30f, 120f);
            check.Number("night hold", tuning.NightHold, 20f, 200f, 30f, 120f);
            check.Number("blend length", tuning.BlendLength, 1f, 60f, 10f, 40f);
            check.Number("away reset minutes", tuning.AwayResetMinutes, 1f, 120f, 5f, 60f);
            check.Number("max delta", tuning.MaxDelta, 0.1f, 0.5f, 0.1f, 0.5f);
            check.Number("time scale", tuning.TimeScale, 0.1f, 10f, 1f, 1f);
        }

        private readonly struct RangeCheck
        {
            private readonly string _source;
            private readonly List<DataProblem> _problems;

            public RangeCheck(string source, List<DataProblem> problems)
            {
                _source = source;
                _problems = problems;
            }

            public void Number(string label, float value, float min, float max, float safeMin, float safeMax)
            {
                if (!IsWithin(value, min, max))
                {
                    Add(Severity.Error, label, min, max);
                }
                else if (!IsWithin(value, safeMin, safeMax))
                {
                    Add(Severity.Warning, label, safeMin, safeMax);
                }
            }

            // False for NaN.
            private static bool IsWithin(float value, float min, float max) => value >= min && value <= max;

            private void Add(Severity severity, string label, float min, float max) =>
                _problems.Add(new DataProblem(severity, _source, $"{label} is outside {min} to {max}"));
        }
    }
}
