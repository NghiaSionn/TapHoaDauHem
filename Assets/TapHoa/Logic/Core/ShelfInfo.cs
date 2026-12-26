using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>How much is left on a shelf, as the player sees it.</summary>
    public enum StockLevel : byte
    {
        /// <summary>Nothing.</summary>
        Empty,

        /// <summary>Fewer units than <see cref="ShelfTuning.LowStock"/>.</summary>
        Low,

        /// <summary>Enough.</summary>
        Stocked,
    }

    /// <summary>
    /// What one shelf holds now. There is one object for each shelf, and it always shows the present state, so keep it
    /// and read it again. Only <see cref="Shelves"/> changes it. Main thread only.
    /// </summary>
    /// <example><code>int units = Math.Min(box.Count, shelf.FreeSpace);</code></example>
    public sealed class ShelfInfo
    {
        internal ShelfInfo(ShelfDef def, int capacity)
        {
            Id = def.Id;
            GoodId = DefaultGoodId = def.GoodId;
            StockSpot = def.StockSpot;
            PickSpot = def.PickSpot;
            PickFacingDegrees = def.PickFacingDegrees;
            Capacity = capacity;
        }

        /// <summary>Fixed ID, for example <c>shelf_noodle</c>.</summary>
        public string Id { get; }

        /// <summary>The only kind of goods on this shelf. It can change while the shelf is bare.</summary>
        public string GoodId { get; internal set; }

        /// <summary>What the shelf sells in a new shop.</summary>
        internal string DefaultGoodId { get; }

        /// <summary>Units that fit on the shelf.</summary>
        public int Capacity { get; }

        /// <summary>Units on the shelf, also those that are still flying to it.</summary>
        public int OnShelf { get; internal set; }

        /// <summary>Units in the hands of customers who have not paid. Each one still keeps its place.</summary>
        public int Held { get; internal set; }

        /// <summary>Units that can still be added.</summary>
        public int FreeSpace => Capacity - OnShelf - Held;

        /// <summary>
        /// True when no unit is on the shelf and no customer holds one of it. Only then can it start to sell other goods.
        /// </summary>
        public bool IsBare => FreeSpace == Capacity;

        /// <summary>How much is left, as the player sees it.</summary>
        public StockLevel Level { get; internal set; }

        /// <summary>Where the shopkeeper stands to fill the shelf, in metres on the floor.</summary>
        public Vector2 StockSpot { get; internal set; }

        /// <summary>Where a customer stands to take goods, in metres on the floor.</summary>
        public Vector2 PickSpot { get; internal set; }

        /// <summary>
        /// Where a customer at <see cref="PickSpot"/> looks. 0 is +z, and it grows clockwise as seen from above.
        /// </summary>
        public float PickFacingDegrees { get; }
    }
}
