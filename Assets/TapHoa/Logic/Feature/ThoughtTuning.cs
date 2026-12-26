using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Numbers of what a guest thinks. design/gdd/guest-thoughts.md, Tuning Knobs.</summary>
    /// <example><code>double endsAt = now + tuning.ShownTime;</code></example>
    public sealed class ThoughtTuning
    {
        /// <summary>Takes the numbers as they are.</summary>
        public ThoughtTuning(float shownTime, float waitLimit, float tapTime, float tapSlop, float tapReach)
        {
            ShownTime = shownTime;
            WaitLimit = waitLimit;
            TapTime = tapTime;
            TapSlop = tapSlop;
            TapReach = tapReach;
        }

        /// <summary>How long the bubble stays, in seconds of play.</summary>
        public float ShownTime { get; }

        /// <summary>A guest who waits longer than this to pay is less happy. Seconds of play.</summary>
        public float WaitLimit { get; }

        /// <summary>A finger that is up again within this time was a tap. Seconds of real time.</summary>
        public float TapTime { get; }

        /// <summary>A finger that went further than this was no tap, in dp.</summary>
        public float TapSlop { get; }

        /// <summary>How far from the body a tap still counts, in dp.</summary>
        public float TapReach { get; }

        /// <summary>Reports numbers outside the ranges of the GDD.</summary>
        /// <example><code>ThoughtTuning.Check(tuning, "ThoughtTuning", problems);</code></example>
        public static void Check(ThoughtTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("shown time", tuning.ShownTime, 0.5f, 30f, 2f, 5f);
            check.Number("wait limit", tuning.WaitLimit, 0f, 600f, 8f, 25f);
            check.Number("tap time", tuning.TapTime, 0.05f, 2f, 0.2f, 0.4f);
            check.Number("tap slop", tuning.TapSlop, 1f, 60f, 8f, 20f);
            check.Number("tap reach", tuning.TapReach, 1f, 100f, 16f, 32f);
        }
    }
}
