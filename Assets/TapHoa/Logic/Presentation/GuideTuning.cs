using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// The numbers of the guide arrow. The game reads them from GuideTuningAsset. Values and safe ranges:
    /// design/gdd/guide-hints.md, Tuning Knobs.
    /// </summary>
    /// <example><code>float seconds = tuning.Value.IdleNudge;</code></example>
    public sealed class GuideTuning
    {
        /// <summary>Creates a set of numbers. The parameters are in the order of the properties.</summary>
        public GuideTuning(
            float targetHold, float idleNudge, float bobHeight, float bobTime, float arrowSize, float edgeMargin,
            float boxSwitch)
        {
            TargetHold = targetHold;
            IdleNudge = idleNudge;
            BobHeight = bobHeight;
            BobTime = bobTime;
            ArrowSize = arrowSize;
            EdgeMargin = edgeMargin;
            BoxSwitch = boxSwitch;
        }

        /// <summary>The arrow stays this long after its reason has gone. Seconds.</summary>
        public float TargetHold { get; }

        /// <summary>Standing still this long brings a hint. Seconds.</summary>
        public float IdleNudge { get; }

        /// <summary>How high the arrow hops. In dp.</summary>
        public float BobHeight { get; }

        /// <summary>One hop. Seconds.</summary>
        public float BobTime { get; }

        /// <summary>Width and height of the arrow. In dp.</summary>
        public float ArrowSize { get; }

        /// <summary>From the edge of the safe area to an arrow that points off the screen. In dp.</summary>
        public float EdgeMargin { get; }

        /// <summary>Another box must be this much nearer before the arrow goes there. Metres.</summary>
        public float BoxSwitch { get; }

        /// <summary>
        /// Adds an Error for a number the game cannot work with and a Warning for one outside the safe range of the
        /// GDD.
        /// </summary>
        /// <param name="tuning">The numbers to check.</param>
        /// <param name="source">Name of the asset, for the messages.</param>
        /// <param name="problems">Gets the problems.</param>
        /// <example><code>GuideTuning.Check(asset.Read(), asset.name, problems);</code></example>
        public static void Check(GuideTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("target hold", tuning.TargetHold, 0f, 60f, 1f, 6f);
            check.Number("idle nudge", tuning.IdleNudge, 1f, 600f, 12f, 45f);
            check.Number("bob height", tuning.BobHeight, 0f, 100f, 4f, 14f);
            check.Number("bob time", tuning.BobTime, 0.1f, 10f, 0.5f, 1.2f);
            check.Number("arrow size", tuning.ArrowSize, 1f, 200f, 24f, 44f);
            check.Number("edge margin", tuning.EdgeMargin, 0f, 150f, 16f, 48f);
            check.Number("box switch", tuning.BoxSwitch, 0f, 10f, 0.3f, 1f);
        }
    }
}
