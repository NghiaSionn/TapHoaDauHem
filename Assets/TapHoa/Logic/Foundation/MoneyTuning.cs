using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The balance numbers of the wallet. Immutable. Rules: design/gdd/money.md, Tuning Knobs. Check the number
    /// with <see cref="Check"/> before making one.
    /// </summary>
    /// <example><code>int startMoney = tuning.Value.StartMoney;</code></example>
    public sealed class MoneyTuning
    {
        // The safe range of start_money in the GDD, section Tuning Knobs. Change them together with it.
        private const int MinUsualStartMoney = 30;
        private const int MaxUsualStartMoney = 120;

        /// <summary>Copies numbers that passed <see cref="Check"/>.</summary>
        /// <example><code>var tuning = new MoneyTuning(60);</code></example>
        public MoneyTuning(
            int startMoney, float offlineRate = 0.5f, float offlineCapMinutes = 120f, float resellRate = 0.5f,
            float offlineHelperRate = 0.25f)
        {
            StartMoney = startMoney;
            OfflineRate = offlineRate;
            OfflineCapMinutes = offlineCapMinutes;
            ResellRate = resellRate;
            OfflineHelperRate = offlineHelperRate;
        }

        /// <summary>Units more in each minute away, for every helper with work.</summary>
        public float OfflineHelperRate { get; }

        /// <summary>The money of a new shop, in thousands of đồng.</summary>
        public int StartMoney { get; }

        /// <summary>Units sold in each minute the game is closed.</summary>
        public float OfflineRate { get; }

        /// <summary>Minutes away that count at most.</summary>
        public float OfflineCapMinutes { get; }

        /// <summary>The share of its price that a piece of decor from the tray brings back.</summary>
        public float ResellRate { get; }

        /// <summary>
        /// Adds an error for each number the game cannot use, and a warning for each one outside its safe range.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problem is added here.</param>
        /// <example><code>MoneyTuning.Check(Read(), name, problems);</code></example>
        public static void Check(MoneyTuning tuning, string source, List<DataProblem> problems)
        {
            int startMoney = tuning.StartMoney;
            if (startMoney < 0 || startMoney > Wallet.MaxBalance)
            {
                problems.Add(new DataProblem(
                    Severity.Error, source, "start money is outside 0 to " + Wallet.MaxBalance));
            }
            else if (startMoney < MinUsualStartMoney || startMoney > MaxUsualStartMoney)
            {
                problems.Add(new DataProblem(
                    Severity.Warning, source,
                    "start money is outside " + MinUsualStartMoney + " to " + MaxUsualStartMoney));
            }

            // Selling back must always lose, or buying and selling would make money.
            var check = new RangeCheck(source, problems);
            check.Number("offline rate", tuning.OfflineRate, 0f, 10f, 0.1f, 2f);
            check.Number("offline helper rate", tuning.OfflineHelperRate, 0f, 10f, 0.1f, 0.5f);
            check.Number("offline cap minutes", tuning.OfflineCapMinutes, 0f, 1440f, 30f, 480f);
            check.Number("resell rate", tuning.ResellRate, 0f, 0.95f, 0.25f, 0.75f);
        }
    }
}
