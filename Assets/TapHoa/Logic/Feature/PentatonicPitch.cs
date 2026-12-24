using System;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Pitches that always fit the music of the game. Rules: design/gdd/asmr-audio.md, core rules 6 and 8, and
    /// design/gdd/checkout.md, formula ting_pitch. Thread-safe.
    /// </summary>
    /// <example><code>source.pitch = PentatonicPitch.OfPayment(paid.Streak, tuning.Value.StreakCap);</code></example>
    public static class PentatonicPitch
    {
        private static readonly int[] Semitones = { 0, 2, 4, 7, 9, 12, 14, 16 };

        /// <summary>Number of steps.</summary>
        public static int StepCount => Semitones.Length;

        /// <summary>Returns the factor on the base pitch of one step, from 0. Outside the scale it takes the end.</summary>
        public static float Ratio(int step) =>
            MathF.Pow(2f, Semitones[Math.Min(Math.Max(step, 0), Semitones.Length - 1)] / 12f);

        /// <summary>Returns the factor for a payment: the first of a streak has the base pitch.</summary>
        /// <param name="streak">From 1.</param>
        /// <param name="cap">The highest step.</param>
        public static float OfPayment(int streak, int cap) => Ratio(Math.Min(streak - 1, cap));
    }
}
