using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Which packs of the catalog are open, and so which items the player can buy. An open pack never closes again.
    /// Rules: design/gdd/unlocks.md. Main thread only.
    /// </summary>
    /// <example><code>
    /// if (!unlocks.IsOpen(good.PackId)) return OrderResult.Locked;
    /// </code></example>
    public interface IUnlocks
    {
        /// <summary>True for an open pack, and for null: an item without a pack is open from the start.</summary>
        /// <example><code>bool canBuy = unlocks.IsOpen(decor.PackId);</code></example>
        bool IsOpen(string packId);

        /// <summary>How many packs the player has opened.</summary>
        int OpenPackCount { get; }

        /// <summary>The goods on sale that are open, in the order of the panel. A new list after each opening.</summary>
        IReadOnlyList<GoodDef> OpenGoods { get; }

        /// <summary>The decor on sale that is open, in the order of the panel. A new list after each opening.</summary>
        IReadOnlyList<DecorDef> OpenDecor { get; }

        /// <summary>
        /// The packs that can still be opened, in the order of the panel. A pack with nothing on sale is not among them.
        /// </summary>
        IReadOnlyList<PackDef> ClosedPacks { get; }

        /// <summary>A pack was opened by the player. Carries its ID. Loading raises nothing.</summary>
        event Action<string> PackOpened;
    }
}
