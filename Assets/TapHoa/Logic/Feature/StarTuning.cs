using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Numbers of what the guests think of the shop. Immutable. Rules: design/gdd/shop-stars.md, Tuning Knobs. A system may
    /// only use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float clean = 1f - (float)litter.Count / tuning.Value.DirtyCount;</code></example>
    public sealed class StarTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public StarTuning(
            int dirtyCount, int prettyPoints, float waitFine, float waitLong, float opinionWeight, float complaintBelow,
            float complaintGap, float fewGuests, float manyGuests)
        {
            DirtyCount = dirtyCount;
            PrettyPoints = prettyPoints;
            WaitFine = waitFine;
            WaitLong = waitLong;
            OpinionWeight = opinionWeight;
            ComplaintBelow = complaintBelow;
            ComplaintGap = complaintGap;
            FewGuests = fewGuests;
            ManyGuests = manyGuests;
        }

        /// <summary>With so many pieces of litter the floor is as dirty as it gets.</summary>
        public int DirtyCount { get; }

        /// <summary>With so many points of decor the shop is as pretty as it gets.</summary>
        public int PrettyPoints { get; }

        /// <summary>Nobody minds so short a wait. Seconds of game time.</summary>
        public float WaitFine { get; }

        /// <summary>The worst wait. Seconds of game time.</summary>
        public float WaitLong { get; }

        /// <summary>How much one guest moves the marks of the shop, 0 to 1.</summary>
        public float OpinionWeight { get; }

        /// <summary>A guest with a lower mark shows why.</summary>
        public float ComplaintBelow { get; }

        /// <summary>The least time between two such pictures. Seconds of game time.</summary>
        public float ComplaintGap { get; }

        /// <summary>How many guests come with one star, where 1 is the usual number.</summary>
        public float FewGuests { get; }

        /// <summary>How many come with five stars.</summary>
        public float ManyGuests { get; }

        /// <summary>Adds an error for a number that breaks a rule, and a warning for one outside the safe range.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>StarTuning.Check(Read(), name, problems);</code></example>
        public static void Check(StarTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("dirty count", tuning.DirtyCount, 1f, LitterTuning.MaxCount, 3f, 6f);
            check.Number("pretty points", tuning.PrettyPoints, 1f, 200f, 10f, 30f);
            check.Number("wait fine", tuning.WaitFine, 0f, 300f, 8f, 20f);
            check.Number("wait long", tuning.WaitLong, tuning.WaitFine + 1f, 600f, 25f, 60f);
            check.Number("opinion weight", tuning.OpinionWeight, 0.01f, 1f, 0.04f, 0.2f);
            check.Number("complaint below", tuning.ComplaintBelow, 0f, 1f, 0.3f, 0.6f);
            check.Number("complaint gap", tuning.ComplaintGap, 0f, 300f, 6f, 30f);
            check.Number("few guests", tuning.FewGuests, 0.5f, 1f, 0.8f, 1f);
            check.Number("many guests", tuning.ManyGuests, 1f, 2f, 1f, 1.4f);
        }
    }
}
