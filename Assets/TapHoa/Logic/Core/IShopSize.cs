using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// What a bigger shop gives. It is read while the save file loads, after the wallet, the packs and the layout. Rules:
    /// design/gdd/shop-tier.md.
    /// </summary>
    /// <example><code>int open = size.ShelfCount;</code></example>
    public interface IShopSize
    {
        /// <summary>How many shelves the shop has now. They are the first ones of the scene's list.</summary>
        int ShelfCount { get; }

        /// <summary>Customers come this many times as often as in the small shop. 1 or more.</summary>
        float GuestFactor { get; }

        /// <summary>Whether a new shelf may start with these goods.</summary>
        /// <param name="good">The goods.</param>
        bool CanSell(GoodDef good);
    }
}
