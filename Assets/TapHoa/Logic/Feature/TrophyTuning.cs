using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Numbers of the cups. design/gdd/trophies.md, Tuning Knobs.</summary>
    /// <example><code>Cup cup = tuning.CupFor(260);</code></example>
    public sealed class TrophyTuning
    {
        /// <summary>How many cups there are: bronze, silver and gold.</summary>
        public const int CupCount = 3;

        /// <summary>Both lists begin with bronze.</summary>
        public TrophyTuning(IReadOnlyList<int> units, IReadOnlyList<int> rewards)
        {
            Units = units ?? Array.Empty<int>();
            Rewards = rewards ?? Array.Empty<int>();
        }

        /// <summary>So many sold units bring each cup.</summary>
        public IReadOnlyList<int> Units { get; }

        /// <summary>What each cup brings, in thousands of đồng.</summary>
        public IReadOnlyList<int> Rewards { get; }

        /// <summary>The best cup for so many sold units.</summary>
        public Cup CupFor(int sold)
        {
            int cup = 0;
            while (cup < Units.Count && sold >= Units[cup]) cup++;
            return (Cup)cup;
        }

        /// <summary>What a cup brings, in thousands of đồng.</summary>
        public int RewardFor(Cup cup) => cup == Cup.None || (int)cup > Rewards.Count ? 0 : Rewards[(int)cup - 1];

        /// <summary>Reports numbers outside the ranges of the GDD.</summary>
        public static void Check(TrophyTuning tuning, string source, List<DataProblem> problems)
        {
            if (tuning.Units.Count != CupCount || tuning.Rewards.Count != CupCount)
            {
                problems.Add(new DataProblem(Severity.Error, source, $"needs {CupCount} numbers of units and of rewards"));
                return;
            }

            var check = new RangeCheck(source, problems);
            check.Number("bronze units", tuning.Units[0], 1f, 1000000f, 20f, 100f);
            check.Number("silver units", tuning.Units[1], tuning.Units[0] + 1f, 1000000f, 150f, 500f);
            check.Number("gold units", tuning.Units[2], tuning.Units[1] + 1f, 1000000f, 600f, 3000f);
            for (int i = 0; i < CupCount; i++) check.Number("reward", tuning.Rewards[i], 0f, 100000f, 0f, 1000f);
        }
    }
}
