using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Numbers of the litter on the floor. Immutable. Rules: design/gdd/litter.md, Tuning Knobs. A system may only use
    /// numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>bool drops = random.Next01() &lt; tuning.Value.Chance;</code></example>
    public sealed class LitterTuning
    {
        /// <summary>The most pieces that can ever lie on the floor.</summary>
        public const int MaxCount = 8;

        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        /// <param name="bins">IDs of the decor that takes litter.</param>
        public LitterTuning(
            float chance, int max, float sweepRadius, float binRadius, float cleanTime, float tipCut,
            IReadOnlyList<string> bins)
        {
            Chance = chance;
            Max = max;
            SweepRadius = sweepRadius;
            BinRadius = binRadius;
            CleanTime = cleanTime;
            TipCut = tipCut;
            Bins = bins;
        }

        /// <summary>How likely a guest who paid drops something, 0 to 1.</summary>
        public float Chance { get; }

        /// <summary>With so many pieces on the floor the guests keep theirs.</summary>
        public int Max { get; }

        /// <summary>How near the shopkeeper must come. Metres.</summary>
        public float SweepRadius { get; }

        /// <summary>A guest so near to a bin uses it. Metres.</summary>
        public float BinRadius { get; }

        /// <summary>The helper needs so long for a piece. Seconds of game time.</summary>
        public float CleanTime { get; }

        /// <summary>Each piece on the floor takes this part of the chance for a tip.</summary>
        public float TipCut { get; }

        /// <summary>IDs of the decor that takes litter.</summary>
        public IReadOnlyList<string> Bins { get; }

        /// <summary>Adds an error for a number that breaks a rule, and a warning for one outside the safe range.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>LitterTuning.Check(Read(), name, problems);</code></example>
        public static void Check(LitterTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("chance", tuning.Chance, 0f, 1f, 0.1f, 0.4f);
            check.Number("max", tuning.Max, 0f, MaxCount, 3f, 8f);
            check.Number("sweep radius", tuning.SweepRadius, 0.1f, 5f, 0.4f, 0.9f);
            check.Number("bin radius", tuning.BinRadius, 0f, 20f, 1.5f, 4f);
            check.Number("clean time", tuning.CleanTime, 0.1f, 60f, 0.6f, 2f);
            check.Number("tip cut", tuning.TipCut, 0f, 1f, 0f, 0.15f);
        }
    }
}
