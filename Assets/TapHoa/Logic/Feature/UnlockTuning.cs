using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Balance numbers of changing what a shelf sells. The price of a pack is in its own asset. Immutable. Rules:
    /// design/gdd/unlocks.md, Tuning Knobs. A system may only use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>double changesAt = startedAt + tuning.Value.SwapHold;</code></example>
    public sealed class UnlockTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public UnlockTuning(float swapHold)
        {
            SwapHold = swapHold;
        }

        /// <summary>Seconds of game time that the shopkeeper stands still before a bare shelf sells other goods.</summary>
        public float SwapHold { get; }

        /// <summary>Adds an error for a number that breaks a rule, and a warning for one outside the safe range.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>UnlockTuning.Check(Read(), name, problems);</code></example>
        public static void Check(UnlockTuning tuning, string source, List<DataProblem> problems) =>
            new RangeCheck(source, problems).Number("swap hold", tuning.SwapHold, 0.1f, 5f, 0.5f, 1.5f);
    }
}
