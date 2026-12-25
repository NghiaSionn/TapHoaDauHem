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

        /// <summary>
        /// The price of the decor the shop owns, 0 or more. A successful <see cref="TrySpend"/> with
        /// <see cref="MoneyReason.DecorPurchase"/> adds its amount; <see cref="Add"/> with isDecor takes its
        /// amount off.
        /// </summary>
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
        /// With <paramref name="isDecor"/>, the whole <paramref name="amount"/> also comes off
        /// <see cref="DecorSpent"/>, even when the cap lets less be added; it stops at 0 with a warning.
        /// A decor refund at the cap changes <see cref="DecorSpent"/> without raising <see cref="BalanceChanged"/>.
        /// </summary>
        /// <param name="amount">Money to add, more than 0.</param>
        /// <param name="reason">Why it is added.</param>
        /// <param name="isDecor">The amount is the price of decor the shop no longer owns.</param>
        /// <returns>The amount really added, 0 if none.</returns>
        /// <example><code>
        /// int added = wallet.Add(12, MoneyReason.Sale);
        /// wallet.Add(60, MoneyReason.Refund, isDecor: true); // the tray refused the decor just bought
        /// </code></example>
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

        /// <summary>
        /// Takes the price of a pack or nothing, and remembers the pack in the money part of the save file. So the pack
        /// and its price can never be parted when another part of the file is damaged.
        /// </summary>
        /// <param name="packId">The pack that is bought.</param>
        /// <param name="price">Money to spend, more than 0.</param>
        /// <returns>True if the money was taken.</returns>
        /// <example><code>if (wallet.TryBuyPack("pack_coffee", 150)) OpenPack();</code></example>
        bool TryBuyPack(string packId, int price);

        /// <summary>
        /// The player gave a piece of decor away for money. Its whole price leaves <see cref="DecorSpent"/>. Returns what
        /// was added.
        /// </summary>
        /// <param name="pricePaid">What the piece cost, in thousands of đồng.</param>
        /// <param name="amount">What it brings now. More than 0.</param>
        /// <example><code>wallet.TakeBackDecor(80, 40);</code></example>
        int TakeBackDecor(int pricePaid, int amount);
    }
}
