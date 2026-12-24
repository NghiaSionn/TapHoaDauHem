using System.Collections.Generic;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Questions about all shelves together. Goods have no shelf when no shelf sells them now (design/gdd/unlocks.md, core
    /// rules 9 and 10). Allocates nothing.
    /// </summary>
    /// <example><code>bool canStock = shelves.FindShelfOf(box.GoodId) != null;</code></example>
    public static class ShelfSearch
    {
        /// <summary>Returns the one shelf that sells these goods, or null.</summary>
        public static ShelfInfo FindShelfOf(this IShelves shelves, string goodId)
        {
            IReadOnlyList<ShelfInfo> all = shelves.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].GoodId == goodId) return all[i];
            }

            return null;
        }

        /// <summary>True when at least one shelf can start to sell other goods.</summary>
        public static bool HasBareShelf(this IShelves shelves)
        {
            IReadOnlyList<ShelfInfo> all = shelves.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].IsBare) return true;
            }

            return false;
        }
    }
}
