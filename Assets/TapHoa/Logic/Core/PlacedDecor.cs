namespace TapHoa.Logic.Core
{
    /// <summary>
    /// One piece of decor on the floor. Rules: design/gdd/shop-layout.md, core rule 4. Immutable: after a change
    /// read it again from <see cref="IShopLayoutRead.Placed"/>.
    /// </summary>
    /// <example><code>
    /// for (int i = 0; i &lt; layout.Placed.Count; i++) Draw(layout.Placed[i]);
    /// </code></example>
    public readonly struct PlacedDecor
    {
        /// <summary>From 1 up, never used again for another piece.</summary>
        public readonly int Id;

        /// <summary>The item's ID in the catalog.</summary>
        public readonly string DecorId;

        /// <summary>The near left cell of the piece as it is turned now.</summary>
        public readonly Cell Origin;

        /// <summary>How the piece is turned.</summary>
        public readonly Facing Facing;

        /// <summary>What the player paid, in thousands of dong.</summary>
        public readonly int PricePaid;

        /// <summary>Hearts customers may still give this piece.</summary>
        public readonly int HeartsLeft;

        internal PlacedDecor(int id, string decorId, Cell origin, Facing facing, int pricePaid, int heartsLeft)
        {
            Id = id;
            DecorId = decorId;
            Origin = origin;
            Facing = facing;
            PricePaid = pricePaid;
            HeartsLeft = heartsLeft;
        }
    }

    /// <summary>One piece of decor that was bought and is not on the floor. Immutable.</summary>
    /// <example><code>int count = layout.Tray.Count;</code></example>
    public readonly struct TrayItem
    {
        /// <summary>The item's ID in the catalog.</summary>
        public readonly string DecorId;

        /// <summary>What the player paid, in thousands of dong.</summary>
        public readonly int PricePaid;

        internal TrayItem(string decorId, int pricePaid)
        {
            DecorId = decorId;
            PricePaid = pricePaid;
        }
    }
}
