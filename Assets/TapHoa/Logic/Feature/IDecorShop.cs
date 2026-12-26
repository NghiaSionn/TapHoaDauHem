using System;

namespace TapHoa.Logic.Feature
{
    /// <summary>Whether a piece of decor can be bought, or the first reason why not.</summary>
    public enum DecorBuyResult : byte
    {
        /// <summary>It can be bought, or it was.</summary>
        Ok,

        /// <summary>The game is still loading.</summary>
        NotLoaded,

        /// <summary>It is no longer sold, or never was.</summary>
        Discontinued,

        /// <summary>The pack of the piece is not open yet.</summary>
        Locked,

        /// <summary>The player owns the most decor allowed.</summary>
        TooManyOwned,

        /// <summary>It costs more than the balance.</summary>
        NotEnoughMoney,

        /// <summary>The player could not buy goods any more.</summary>
        WouldStrand,

        /// <summary>A bug: the tray refused the piece. The money is back.</summary>
        TrayRejected,

        /// <summary>Another shelf would have nothing to sell: the player must open a pack first.</summary>
        NoGoodsLeft,
    }

    /// <summary>Sells decor. Rules: design/gdd/computer-panel.md, core rule 10. Main thread only.</summary>
    /// <example><code>if (shop.TryBuy("decor_rug") == DecorBuyResult.Ok) FlyToTheButton();</code></example>
    public interface IDecorShop
    {
        /// <summary>Asks without buying. Do not call it while an event about goods or money is being raised.</summary>
        DecorBuyResult CanBuy(string decorId);

        /// <summary>Takes the money and puts the piece in the tray.</summary>
        DecorBuyResult TryBuy(string decorId);

        /// <summary>Raised with the item after it was paid and is in the tray.</summary>
        event Action<string> DecorBought;
    }
}
