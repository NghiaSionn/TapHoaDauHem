using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Numbers of the signs where guests pay by phone. design/gdd/qr-pay.md, Tuning Knobs.</summary>
    /// <example><code>bool isFew = tickets.Count &lt;= tuning.MaxUnits;</code></example>
    public sealed class QrPayTuning
    {
        /// <summary>Takes the numbers as they are.</summary>
        public QrPayTuning(string signDecor, int maxUnits, int minWaiting, float chance, float payTime)
        {
            SignDecor = signDecor;
            MaxUnits = maxUnits;
            MinWaiting = minWaiting;
            Chance = chance;
            PayTime = payTime;
        }

        /// <summary>The decor that is a sign.</summary>
        public string SignDecor { get; }

        /// <summary>A guest with more units goes to the counter.</summary>
        public int MaxUnits { get; }

        /// <summary>With fewer guests in the queue nobody pays alone.</summary>
        public int MinWaiting { get; }

        /// <summary>How likely a guest uses a free sign, 0 to 1.</summary>
        public float Chance { get; }

        /// <summary>How long a guest stands at the sign, in seconds of play.</summary>
        public float PayTime { get; }

        /// <summary>Reports numbers outside the ranges of the GDD.</summary>
        /// <example><code>QrPayTuning.Check(tuning, "QrPayTuning", problems);</code></example>
        public static void Check(QrPayTuning tuning, string source, List<DataProblem> problems)
        {
            if (string.IsNullOrEmpty(tuning.SignDecor))
            {
                problems.Add(new DataProblem(Severity.Error, source, "needs the decor that is a sign to pay at"));
            }

            var check = new RangeCheck(source, problems);
            check.Number("max units", tuning.MaxUnits, 1f, 20f, 2f, 6f);
            check.Number("min waiting", tuning.MinWaiting, 0f, 10f, 0f, 3f);
            check.Number("chance", tuning.Chance, 0f, 1f, 0.3f, 1f);
            check.Number("pay time", tuning.PayTime, 0f, 20f, 1f, 5f);
        }
    }
}
