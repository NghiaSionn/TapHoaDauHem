using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Balance numbers of the regulars and of the speech bubble. Immutable. Rules: design/gdd/regular-customers.md, Tuning
    /// Knobs. A system may only use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float seconds = tuning.Value.BubbleTime;</code></example>
    public sealed class RegularTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public RegularTuning(
            int gapMin, int gapMax, int firstRegular, float stopTime, float oldDecorChance, float bubbleTime)
        {
            GapMin = gapMin;
            GapMax = gapMax;
            FirstRegular = firstRegular;
            StopTime = stopTime;
            OldDecorChance = oldDecorChance;
            BubbleTime = bubbleTime;
        }

        /// <summary>Fewest customers from one regular to the next.</summary>
        public int GapMin { get; }

        /// <summary>Most customers from one regular to the next.</summary>
        public int GapMax { get; }

        /// <summary>In a new shop this customer is the first regular.</summary>
        public int FirstRegular { get; }

        /// <summary>Seconds a regular stands before a piece of decor.</summary>
        public float StopTime { get; }

        /// <summary>Chance to talk about decor when none is new, 0 to 1.</summary>
        public float OldDecorChance { get; }

        /// <summary>Seconds that a line stays.</summary>
        public float BubbleTime { get; }

        /// <summary>Adds an error for a number that breaks a rule, and a warning for one outside the safe range.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>RegularTuning.Check(Read(), name, problems);</code></example>
        public static void Check(RegularTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("gap min", tuning.GapMin, 1f, 100f, 3f, 10f);
            check.Number("gap max", tuning.GapMax, 1f, 100f, 3f, 10f);
            check.Number("first regular", tuning.FirstRegular, 1f, 100f, 1f, 8f);
            check.Number("stop time", tuning.StopTime, 0f, 10f, 1.5f, 4f);
            check.Number("old decor chance", tuning.OldDecorChance, 0f, 1f);
            check.Number("bubble time", tuning.BubbleTime, 0.5f, 10f, 2.5f, 5f);
            if (tuning.GapMax < tuning.GapMin)
            {
                problems.Add(new DataProblem(Severity.Error, source, "gap max is less than gap min"));
            }
        }
    }
}
