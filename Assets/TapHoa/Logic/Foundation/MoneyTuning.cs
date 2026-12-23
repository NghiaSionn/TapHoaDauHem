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

        /// <summary>Copies a number that passed <see cref="Check"/>.</summary>
        /// <example><code>var tuning = new MoneyTuning(60);</code></example>
        public MoneyTuning(int startMoney)
        {
            StartMoney = startMoney;
        }

        /// <summary>The money of a new shop, in thousands of đồng.</summary>
        public int StartMoney { get; }

        /// <summary>
        /// Adds an error when the wallet cannot hold the start money, and a warning when it is outside the safe
        /// range.
        /// </summary>
        /// <param name="startMoney">The number to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problem is added here.</param>
        /// <example><code>MoneyTuning.Check(_startMoney, name, problems);</code></example>
        public static void Check(int startMoney, string source, List<DataProblem> problems)
        {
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
        }
    }
}
