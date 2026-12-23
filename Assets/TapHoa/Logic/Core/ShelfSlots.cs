using System.Collections.Generic;
using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>Where the slots of a shelf are. Rules: design/gdd/shelves.md, formula slot_position.</summary>
    public static class ShelfSlots
    {
        /// <summary>
        /// Returns the middle of a slot on its board: x to the right and y up, in metres from the middle of the
        /// shelf's foot. The slots go from left to right, the lowest board first.
        /// </summary>
        /// <param name="slot">0 or more, below the number of slots.</param>
        /// <param name="slotsPerRow">From <see cref="ShelfTuning.SlotsPerRow"/>.</param>
        /// <param name="rowWidth">Width of a board, in metres.</param>
        /// <param name="rowHeights">Height of each board, in metres, the lowest first.</param>
        /// <example><code>Vector2 place = ShelfSlots.Position(7, 6, 1.2f, heights); // -0.3, 0.68</code></example>
        public static Vector2 Position(int slot, int slotsPerRow, float rowWidth, IReadOnlyList<float> rowHeights)
        {
            int row = slot / slotsPerRow;
            int column = slot % slotsPerRow;
            return new Vector2(-rowWidth / 2f + (column + 0.5f) * rowWidth / slotsPerRow, rowHeights[row]);
        }
    }
}
