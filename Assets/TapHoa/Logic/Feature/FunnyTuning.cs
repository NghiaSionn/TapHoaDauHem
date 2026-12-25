using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Balance numbers of the funny guests. Immutable. Rules: design/gdd/funny-customers.md, Tuning Knobs. A system may
    /// only use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float seconds = tuning.Value.TrickTime;</code></example>
    public sealed class FunnyTuning
    {
        // A trick must be over for this long before it begins again. Seconds.
        private const float LeastBreak = 1.5f;

        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public FunnyTuning(
            int gapMin, int gapMax, int firstFunny, float trickTime, float trickRepeat, float stageDepth)
        {
            GapMin = gapMin;
            GapMax = gapMax;
            FirstFunny = firstFunny;
            TrickTime = trickTime;
            TrickRepeat = trickRepeat;
            StageDepth = stageDepth;
        }

        /// <summary>Fewest customers from one to the next.</summary>
        public int GapMin { get; }

        /// <summary>Most customers from one to the next.</summary>
        public int GapMax { get; }

        /// <summary>In a new shop this customer is the first one.</summary>
        public int FirstFunny { get; }

        /// <summary>How long a trick takes. Seconds.</summary>
        public float TrickTime { get; }

        /// <summary>At the counter, from the start of a trick to the start of the next one. Seconds.</summary>
        public float TrickRepeat { get; }

        /// <summary>From the door into the shop, to the place of the first trick. Metres.</summary>
        public float StageDepth { get; }

        /// <summary>Adds an error for each impossible number and a warning for each one outside its safe range.</summary>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <example><code>FunnyTuning.Check(asset.Read(), asset.name, problems);</code></example>
        public static void Check(FunnyTuning tuning, string source, List<DataProblem> problems)
        {
            if (tuning.GapMin < 1) Add(Severity.Error, "gap min must be at least 1");
            else if (tuning.GapMin < 12) Add(Severity.Warning, "gap min is outside 12 to 60");
            if (tuning.GapMax < tuning.GapMin) Add(Severity.Error, "gap max is less than gap min");
            else if (tuning.GapMax > 60) Add(Severity.Warning, "gap max is outside 12 to 60");
            if (tuning.FirstFunny < 1) Add(Severity.Error, "first funny must be at least 1");
            else if (tuning.FirstFunny < 8 || tuning.FirstFunny > 30) Add(Severity.Warning, "first funny is outside 8 to 30");

            CheckNumber("trick time", tuning.TrickTime, 1.5f, 3.5f);
            CheckNumber("trick repeat", tuning.TrickRepeat, 4f, 12f);
            CheckNumber("stage depth", tuning.StageDepth, 0.5f, 2.5f);
            if (tuning.TrickRepeat < tuning.TrickTime + LeastBreak)
            {
                Add(Severity.Error, $"trick repeat must be {Numbers.Text(LeastBreak)} more than trick time");
            }

            void CheckNumber(string name, float value, float min, float max)
            {
                if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f) Add(Severity.Error, name + " must be more than 0");
                else if (value < min || value > max) Add(Severity.Warning, $"{name} is outside {Numbers.Text(min)} to {Numbers.Text(max)}");
            }

            void Add(Severity severity, string message) => problems.Add(new DataProblem(severity, source, message));
        }

        private static class Numbers
        {
            public static string Text(float value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
