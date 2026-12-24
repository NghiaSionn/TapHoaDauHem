using System.Collections.Generic;

namespace TapHoa.Logic.Feature
{
    /// <summary>Questions about the carried boxes. Allocates nothing.</summary>
    /// <example><code>bool fillsItself = carry.IsHolding(shelf.GoodId);</code></example>
    public static class HandSearch
    {
        /// <summary>True when one of the carried boxes has these goods.</summary>
        /// <example><code>if (carry.IsHolding("good_noodle")) PointAtTheShelf();</code></example>
        public static bool IsHolding(this ICarryStack carry, string goodId)
        {
            IReadOnlyList<BoxData> boxes = carry.Boxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (boxes[i].GoodId == goodId) return true;
            }

            return false;
        }
    }
}
