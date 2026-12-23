namespace TapHoa.Logic.Foundation
{
    /// <summary>One change of the balance, as <see cref="IWallet.BalanceChanged"/> sends it. Immutable.</summary>
    /// <example><code>
    /// void ShowChange(MoneyChange change) => label.Show(change.New, change.Delta);
    /// </code></example>
    public readonly struct MoneyChange
    {
        /// <summary>The balance before the change.</summary>
        public readonly int Old;

        /// <summary>The balance after the change.</summary>
        public readonly int New;

        /// <summary><see cref="New"/> minus <see cref="Old"/>: negative when money was spent.</summary>
        public readonly int Delta;

        /// <summary>Why the balance changed.</summary>
        public readonly MoneyReason Reason;

        /// <summary>Describes a change from <paramref name="oldBalance"/> to <paramref name="newBalance"/>.</summary>
        /// <example><code>var change = new MoneyChange(60, 70, MoneyReason.Sale); // Delta is 10</code></example>
        public MoneyChange(int oldBalance, int newBalance, MoneyReason reason)
        {
            Old = oldBalance;
            New = newBalance;
            Delta = newBalance - oldBalance;
            Reason = reason;
        }
    }
}
