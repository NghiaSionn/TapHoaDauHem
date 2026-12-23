using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// What save sections report while loading, so money for dropped items can be refunded once.
    /// Use a new report for each load attempt. Rules: ADR-0004. Not thread-safe.
    /// </summary>
    /// <example><code>
    /// var report = new LoadReport();
    /// report.AddRefund(90);
    /// int refund = report.Refund;
    /// </code></example>
    public sealed class LoadReport
    {
        /// <summary>Total value of dropped goods and decor.</summary>
        public int Refund { get; private set; }

        /// <summary>Total price of all decor in the loaded layout, dropped pieces included.</summary>
        public int LoadedDecorValue { get; private set; }

        /// <summary>Total price of the decor that stayed.</summary>
        public int KeptDecorValue { get; private set; }

        /// <summary>Adds the value of dropped goods or decor to <see cref="Refund"/>.</summary>
        public void AddRefund(int amount) => Refund = Sum(Refund, amount);

        /// <summary>Adds the price of a loaded piece, dropped or not, to <see cref="LoadedDecorValue"/>.</summary>
        public void AddLoadedDecorValue(int amount) => LoadedDecorValue = Sum(LoadedDecorValue, amount);

        /// <summary>Adds the price of a piece that stayed to <see cref="KeptDecorValue"/>.</summary>
        public void AddKeptDecorValue(int amount) => KeptDecorValue = Sum(KeptDecorValue, amount);

        /// <summary>Adds all three totals of <paramref name="other"/> to these.</summary>
        /// <example><code>if (section.TryRestore(json, attempt)) total.Add(attempt);</code></example>
        public void Add(LoadReport other)
        {
            AddRefund(other.Refund);
            AddLoadedDecorValue(other.LoadedDecorValue);
            AddKeptDecorValue(other.KeptDecorValue);
        }

        // Stops at the end instead of turning negative: an edited file may hold any number of dear pieces.
        private static int Sum(int total, int amount) => (int)Math.Min((long)total + amount, int.MaxValue);
    }
}
