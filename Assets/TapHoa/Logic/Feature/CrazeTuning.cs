using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Numbers of the craze for one good. design/gdd/craze.md, Tuning Knobs.</summary>
    /// <example><code>double endsAt = now + tuning.Length;</code></example>
    public sealed class CrazeTuning
    {
        /// <summary>Takes the numbers as they are.</summary>
        public CrazeTuning(float chance, float delay, float length, float pull, int level)
        {
            Chance = chance;
            Delay = delay;
            Length = length;
            Pull = pull;
            Level = level;
        }

        /// <summary>How likely a part of the day has a craze, 0 to 1.</summary>
        public float Chance { get; }

        /// <summary>It starts so long after the part of the day did, in seconds of play.</summary>
        public float Delay { get; }

        /// <summary>How long it lasts, in seconds of play.</summary>
        public float Length { get; }

        /// <summary>The shelf draws so many times more guests than a plain one.</summary>
        public float Pull { get; }

        /// <summary>The first level of the shop that has a craze.</summary>
        public int Level { get; }

        /// <summary>Reports numbers outside the ranges of the GDD.</summary>
        /// <example><code>CrazeTuning.Check(tuning, "CrazeTuning", problems);</code></example>
        public static void Check(CrazeTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("chance", tuning.Chance, 0f, 1f, 0.3f, 0.8f);
            check.Number("delay", tuning.Delay, 0f, 60f, 3f, 20f);
            check.Number("length", tuning.Length, 1f, 240f, 25f, 60f);
            check.Number("pull", tuning.Pull, 1f, 20f, 3f, 8f);
            check.Number("level", tuning.Level, 1f, 100f, 2f, 5f);
        }
    }
}
