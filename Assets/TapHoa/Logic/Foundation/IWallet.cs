using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The shop's money, in whole thousands of đồng, from 0 to 9,999,999. The only owner of the balance.
    /// Rules: design/gdd/money.md; ADR-0009. Not thread-safe: main thread only.
    /// </summary>
    /// <example><code>
    /// if (wallet.TrySpend(36, MoneyReason.Restock))
    /// {
    ///     OrderBox();
    /// }
    /// </code></example>
    public interface IWallet
    {
        /// <summary>The money the shop has now.</summary>
        /// <example><code>bool canAfford = wallet.Balance >= price;</code></example>
        int Balance { get; }

        /// <summary>Money spent on decor. Not counted yet: always 0.</summary>
        /// <example><code>int spent = wallet.DecorSpent;</code></example>
        int DecorSpent { get; }

        /// <summary>
        /// Raised once by each command that changes <see cref="Balance"/>, after the change. A listener must not
        /// call <see cref="Add"/> or <see cref="TrySpend"/> while it is being called (ADR-0001).
        /// </summary>
        /// <example><code>wallet.BalanceChanged += OnBalanceChanged;</code></example>
        event Action<MoneyChange> BalanceChanged;

        /// <summary>
        /// Adds money, up to the cap; the rest is dropped with a warning. An amount of 0 or less changes
        /// nothing and logs an error. The caller picks a reason that fits adding.
        /// </summary>
        /// <param name="amount">Money to add, more than 0.</param>
        /// <param name="reason">Why it is added.</param>
        /// <param name="isDecor">The money belongs to decor. Has no effect yet.</param>
        /// <returns>The amount really added, 0 if none.</returns>
        /// <example><code>int added = wallet.Add(12, MoneyReason.Sale);</code></example>
        int Add(int amount, MoneyReason reason, bool isDecor = false);

        /// <summary>
        /// Takes all of <paramref name="amount"/> or nothing. Too little money is normal play and is not logged.
        /// An amount of 0 or less changes nothing and logs an error.
        /// </summary>
        /// <param name="amount">Money to spend, more than 0.</param>
        /// <param name="reason">Why it is spent.</param>
        /// <returns>True if the money was taken.</returns>
        /// <example><code>bool isPaid = wallet.TrySpend(36, MoneyReason.Restock);</code></example>
        bool TrySpend(int amount, MoneyReason reason);
    }
}
