using System.Collections.Generic;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Feature
{
    /// <summary>What the bubble above the shopkeeper says about the carried goods.</summary>
    public enum HandHint : byte
    {
        /// <summary>No bubble.</summary>
        None,

        /// <summary>The goods have no shelf, and none is empty.</summary>
        NeedsBareShelf,

        /// <summary>A shelf gets bare as soon as a customer has paid.</summary>
        NeedsCheckout,
    }

    /// <summary>Finds the <see cref="HandHint"/>. Rules: design/gdd/unlocks.md, core rule 14. Allocates nothing.</summary>
    /// <example><code>bool isShown = swap.FindHint(shelves, carry) != HandHint.None;</code></example>
    public static class HandHints
    {
        /// <summary>Looks at every shelf.</summary>
        /// <example><code>HandHint hint = swap.FindHint(shelves, carry);</code></example>
        public static HandHint FindHint(this IShelfSwap swap, IShelves shelves, ICarryStack carry)
        {
            if (swap.HomelessGoodId == null) return HandHint.None;

            var hint = HandHint.NeedsBareShelf;
            IReadOnlyList<ShelfInfo> all = shelves.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (swap.IsOffered(all[i])) return HandHint.None;

                bool waitsForCheckout = all[i].OnShelf == 0 && all[i].Held > 0;
                if (waitsForCheckout && !carry.IsHolding(all[i].GoodId)) hint = HandHint.NeedsCheckout;
            }

            return hint;
        }
    }
}
