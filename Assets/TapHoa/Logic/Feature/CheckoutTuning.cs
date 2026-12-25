using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Balance numbers of the checkout. Immutable. Rules: design/gdd/checkout.md, Tuning Knobs. A system may only use
    /// numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float seconds = units * tuning.Value.ScanTime + tuning.Value.CloseTime;</code></example>
    public sealed class CheckoutTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public CheckoutTuning(
            float scanTime, float closeTime, float streakWindow, int streakCap, float tipHalfPoints = 20f,
            float tipShare = 0.3f)
        {
            ScanTime = scanTime;
            CloseTime = closeTime;
            StreakWindow = streakWindow;
            StreakCap = streakCap;
            TipHalfPoints = tipHalfPoints;
            TipShare = tipShare;
        }

        /// <summary>Seconds of game time to scan one unit.</summary>
        public float ScanTime { get; }

        /// <summary>Seconds of game time from the last unit to the payment.</summary>
        public float CloseTime { get; }

        /// <summary>Payments at most this many seconds of game time apart belong together.</summary>
        public float StreakWindow { get; }

        /// <summary>The sound of a payment rises this many steps at most.</summary>
        public int StreakCap { get; }

        /// <summary>With this many points of decor every second guest gives a tip.</summary>
        public float TipHalfPoints { get; }

        /// <summary>A tip is this part of the bill.</summary>
        public float TipShare { get; }

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of
        /// the GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>CheckoutTuning.Check(Read(), name, problems);</code></example>
        public static void Check(CheckoutTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // Zero would divide by zero in the progress.
            check.Number("scan time", tuning.ScanTime, 0.01f, 10f, 0.12f, 0.35f);
            check.Number("close time", tuning.CloseTime, 0f, 10f, 0.1f, 0.3f);
            check.Number("streak window", tuning.StreakWindow, 0f, 60f, 1.4f, 3f);
            check.Number("streak cap", tuning.StreakCap, 0f, PentatonicPitch.StepCount - 1, 2f, 4f);
            check.Number("tip half points", tuning.TipHalfPoints, 1f, 1000f, 8f, 60f);
            check.Number("tip share", tuning.TipShare, 0f, 2f, 0.1f, 0.6f);
        }
    }
}
