using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Numbers of the loudspeaker. design/gdd/street-call.md, Tuning Knobs.</summary>
    /// <example><code>float guests = tuning.GuestFactor;</code></example>
    public sealed class CallTuning
    {
        /// <summary>Times in seconds of play, radius in metres.</summary>
        public CallTuning(string decor, float radius, float callTime, float restTime, float guestFactor)
        {
            Decor = decor;
            Radius = radius;
            CallTime = callTime;
            RestTime = restTime;
            GuestFactor = guestFactor;
        }

        /// <summary>The decor that calls.</summary>
        public string Decor { get; }

        /// <summary>The shopkeeper switches it on from this near, in metres.</summary>
        public float Radius { get; }

        /// <summary>How long it calls, in seconds of play.</summary>
        public float CallTime { get; }

        /// <summary>How long it then rests, in seconds of play.</summary>
        public float RestTime { get; }

        /// <summary>So many times more guests come while it calls.</summary>
        public float GuestFactor { get; }

        /// <summary>Reports numbers outside the ranges of the GDD.</summary>
        public static void Check(CallTuning tuning, string source, List<DataProblem> problems)
        {
            if (string.IsNullOrEmpty(tuning.Decor)) problems.Add(new DataProblem(Severity.Error, source, "has no decor"));

            var check = new RangeCheck(source, problems);
            check.Number("radius", tuning.Radius, 0.1f, 5f, 0.9f, 1.8f);
            check.Number("call time", tuning.CallTime, 1f, 600f, 20f, 60f);
            check.Number("rest time", tuning.RestTime, 0f, 3600f, 90f, 300f);
            check.Number("guest factor", tuning.GuestFactor, 1f, 5f, 1.2f, 2f);
        }
    }
}
