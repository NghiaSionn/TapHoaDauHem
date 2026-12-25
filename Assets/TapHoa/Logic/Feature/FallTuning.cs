using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Numbers of the goods that fall from a shelf. Immutable. Rules: design/gdd/falling-goods.md, Tuning Knobs. A system
    /// may only use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>bool falls = random.Next01() &lt; tuning.Value.Chance;</code></example>
    public sealed class FallTuning
    {
        /// <summary>The most units that can lie on the floor.</summary>
        public const int MaxCount = 4;

        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public FallTuning(float chance, float gap, int count, float fallTime, float pickRadius, float patience)
        {
            Chance = chance;
            Gap = gap;
            Count = count;
            FallTime = fallTime;
            PickRadius = pickRadius;
            Patience = patience;
        }

        /// <summary>How likely goods fall when a customer takes a unit, 0 to 1.</summary>
        public float Chance { get; }

        /// <summary>Seconds of play between two falls.</summary>
        public float Gap { get; }

        /// <summary>Units that fall together.</summary>
        public int Count { get; }

        /// <summary>Seconds from the shelf until a unit lies still.</summary>
        public float FallTime { get; }

        /// <summary>How near the shopkeeper must come. Metres.</summary>
        public float PickRadius { get; }

        /// <summary>Seconds after which a unit goes back alone.</summary>
        public float Patience { get; }

        /// <summary>Adds an error for a number that breaks a rule, and a warning for one outside the safe range.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>FallTuning.Check(Read(), name, problems);</code></example>
        public static void Check(FallTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("chance", tuning.Chance, 0f, 1f, 0.03f, 0.3f);
            check.Number("gap", tuning.Gap, 0f, 3600f, 30f, 240f);
            check.Number("count", tuning.Count, 1f, MaxCount, 1f, 4f);
            check.Number("fall time", tuning.FallTime, 0.1f, 5f, 0.6f, 1.4f);
            check.Number("pick radius", tuning.PickRadius, 0.1f, 5f, 0.6f, 1.3f);
            check.Number("patience", tuning.Patience, 1f, 3600f, 15f, 90f);
        }
    }
}
