using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>Checks the numbers of one tuning asset against the ranges in its GDD.</summary>
    internal readonly struct RangeCheck
    {
        private readonly string _source;
        private readonly List<DataProblem> _problems;

        /// <summary>Problems go into <paramref name="problems"/>, under the name of the asset.</summary>
        public RangeCheck(string source, List<DataProblem> problems)
        {
            _source = source;
            _problems = problems;
        }

        /// <summary>Adds an error when the number is outside its range.</summary>
        public void Number(string label, float value, float min, float max) =>
            Number(label, value, min, max, min, max);

        /// <summary>Adds an error outside the range, or a warning when only outside the safe range.</summary>
        public void Number(string label, float value, float min, float max, float safeMin, float safeMax)
        {
            if (!IsWithin(value, min, max))
            {
                Add(Severity.Error, label, min, max);
            }
            else if (!IsWithin(value, safeMin, safeMax))
            {
                Add(Severity.Warning, label, safeMin, safeMax);
            }
        }

        // False for NaN.
        private static bool IsWithin(float value, float min, float max) => value >= min && value <= max;

        private void Add(Severity severity, string label, float min, float max) =>
            _problems.Add(new DataProblem(severity, _source, $"{label} is outside {min} to {max}"));
    }
}
