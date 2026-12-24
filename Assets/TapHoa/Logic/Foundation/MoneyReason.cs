namespace TapHoa.Logic.Foundation
{
    /// <summary>Why the balance changes. Rules: design/gdd/money.md; ADR-0009.</summary>
    /// <example><code>wallet.Add(12, MoneyReason.Sale);</code></example>
    public enum MoneyReason
    {
        /// <summary>A customer paid for goods.</summary>
        Sale,

        /// <summary>Goods bought for the shop.</summary>
        Restock,

        /// <summary>Decor bought for the shop.</summary>
        DecorPurchase,

        /// <summary>Money given back.</summary>
        Refund,

        /// <summary>A pack opened for good.</summary>
        Unlock,
    }
}
