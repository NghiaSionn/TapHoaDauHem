namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Keeps the player from running out of ways to earn money. Rules: design/gdd/money.md, core rule 9; ADR-0009,
    /// section 7. It counts the stock when asked, so do not call it from an event listener. Main thread only.
    /// </summary>
    /// <example><code>
    /// if (wallet.Balance &lt; price) return DecorBuyResult.NotEnoughMoney;  // first
    /// if (!recovery.CanBuyDecor(price)) return DecorBuyResult.WouldStrand;  // then
    /// </code></example>
    public interface IMoneyRecovery
    {
        /// <summary>
        /// True when the shop could still pay for the cheapest box on sale after buying decor at
        /// <paramref name="price"/> and selling all its stock. With no goods on sale, enough money is enough.
        /// False when the balance is below the price, so check the money first: the player sees a different
        /// button for each reason. A price of 0 or less gives false and logs an error.
        /// </summary>
        /// <example><code>bool canBuy = wallet.Balance >= price &amp;&amp; recovery.CanBuyDecor(price);</code></example>
        bool CanBuyDecor(int price);

        /// <summary>
        /// Gives the shop a free box of the cheapest goods on sale when its money and stock cannot pay for one,
        /// and logs a warning. Call it once while loading, after the refunds. Changes no money. Does nothing when
        /// no goods are on sale.
        /// </summary>
        /// <example><code>recovery.ApplySafetyNet();</code></example>
        void ApplySafetyNet();
    }
}
