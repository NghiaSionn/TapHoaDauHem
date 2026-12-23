using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The <see cref="IWallet"/> of the game. A new wallet holds 0. Rules: design/gdd/money.md; ADR-0009.
    /// Not thread-safe: main thread only. Allocates nothing after construction, except when it logs.
    /// </summary>
    /// <example><code>
    /// var wallet = new Wallet(log);
    /// wallet.Add(60, MoneyReason.Sale);
    /// bool isPaid = wallet.TrySpend(36, MoneyReason.Restock); // Balance is 24
    /// </code></example>
    public sealed class Wallet : IWallet
    {
        // A fixed rule, not a balance value: design/gdd/money.md, Tuning Knobs, max_balance.
        private const int MaxBalance = 9_999_999;

        private readonly ILog _log;

        /// <summary>Makes an empty wallet.</summary>
        /// <param name="log">Where refused amounts and money lost at the cap are reported.</param>
        /// <exception cref="ArgumentNullException"><paramref name="log"/> is null.</exception>
        /// <example><code>var wallet = new Wallet(log);</code></example>
        public Wallet(ILog log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <inheritdoc/>
        public int Balance { get; private set; }

        /// <inheritdoc/>
        public int DecorSpent { get; private set; }

        /// <inheritdoc/>
        public event Action<MoneyChange> BalanceChanged;

        /// <inheritdoc/>
        public int Add(int amount, MoneyReason reason, bool isDecor = false)
        {
            if (amount <= 0)
            {
                _log.Error($"Wallet: cannot add {amount} ({reason}), the amount must be more than 0");
                return 0;
            }

            // Compared with the room left, so a huge amount cannot overflow.
            int added = Math.Min(amount, MaxBalance - Balance);
            if (added < amount)
            {
                _log.Warning($"Wallet: adding {amount} ({reason}) passes the cap, only {added} added");
            }

            // The whole amount, even when the cap takes less: the item is no longer owned.
            // Changed before the balance, so a BalanceChanged listener reads both new numbers.
            if (isDecor)
            {
                if (amount > DecorSpent)
                {
                    _log.Warning($"Wallet: taking {amount} ({reason}) off decor spent {DecorSpent}, kept at 0");
                }

                DecorSpent = Math.Max(DecorSpent - amount, 0);
            }

            if (added > 0)
            {
                SetBalance(Balance + added, reason);
            }

            return added;
        }

        /// <inheritdoc/>
        public bool TrySpend(int amount, MoneyReason reason)
        {
            if (amount <= 0)
            {
                _log.Error($"Wallet: cannot spend {amount} ({reason}), the amount must be more than 0");
                return false;
            }

            if (amount > Balance)
            {
                return false;
            }

            if (reason == MoneyReason.DecorPurchase)
            {
                DecorSpent += amount;
            }

            SetBalance(Balance - amount, reason);
            return true;
        }

        private void SetBalance(int newBalance, MoneyReason reason)
        {
            int oldBalance = Balance;
            Balance = newBalance;
            BalanceChanged?.Invoke(new MoneyChange(oldBalance, newBalance, reason));
        }
    }
}
