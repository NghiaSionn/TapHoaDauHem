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

        /// <summary>Goods sold while the game was closed.</summary>
        OfflineSale,

        /// <summary>Decor from the tray sold again, for less than it cost.</summary>
        Resale,

        /// <summary>A guest liked the shop and gave a little more.</summary>
        Tip,

        /// <summary>A turn of the gift machine.</summary>
        GiftTurn,

        /// <summary>Thanks for a favour, when the gift machine is empty.</summary>
        Errand,

        /// <summary>Something for whoever knocks at the door.</summary>
        Knock,

        /// <summary>Added: goods got a cup on their shelf.</summary>
        Trophy,

        /// <summary>Added: a guest ate in the shop.</summary>
        Seat,

        /// <summary>Added: the red envelope of a festival day.</summary>
        Festival,
    }
}
