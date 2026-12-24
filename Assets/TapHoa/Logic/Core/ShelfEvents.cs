namespace TapHoa.Logic.Core
{
    /// <summary>
    /// One unit in the hand of a customer who has not paid. It works once, for a sale or for putting the unit back.
    /// Rules: ADR-0009, section 2. Immutable.
    /// </summary>
    /// <example><code>if (shelves.MarkSold(ticket)) total += PriceOf(ticket.GoodId);</code></example>
    public readonly struct Ticket
    {
        /// <summary>1 or more, never used twice while the game runs. 0 is no ticket.</summary>
        public readonly int Id;

        /// <summary>The shelf that the unit came from.</summary>
        public readonly string ShelfId;

        /// <summary>What it is.</summary>
        public readonly string GoodId;

        /// <summary>What the shop paid for it, in thousands of dong.</summary>
        public readonly int UnitCost;

        internal Ticket(int id, string shelfId, string goodId, int unitCost)
        {
            Id = id;
            ShelfId = shelfId;
            GoodId = goodId;
            UnitCost = unitCost;
        }
    }

    /// <summary>A unit was added. It is flying to its slot.</summary>
    public readonly struct ShelfStocked
    {
        /// <summary>The shelf.</summary>
        public readonly string ShelfId;

        /// <summary>Where the unit goes, from 0.</summary>
        public readonly int Slot;

        internal ShelfStocked(string shelfId, int slot)
        {
            ShelfId = shelfId;
            Slot = slot;
        }
    }

    /// <summary>A customer took a unit. The last slot becomes empty.</summary>
    public readonly struct ShelfTaken
    {
        /// <summary>The shelf.</summary>
        public readonly string ShelfId;

        /// <summary>The slot that is empty now, from 0.</summary>
        public readonly int Slot;

        /// <summary>True when the unit of that slot was still on its way. It will not land.</summary>
        public readonly bool WasFlying;

        internal ShelfTaken(string shelfId, int slot, bool wasFlying)
        {
            ShelfId = shelfId;
            Slot = slot;
            WasFlying = wasFlying;
        }
    }

    /// <summary>One slot of one shelf.</summary>
    public readonly struct ShelfSlotInfo
    {
        /// <summary>The shelf.</summary>
        public readonly string ShelfId;

        /// <summary>The slot, from 0.</summary>
        public readonly int Slot;

        internal ShelfSlotInfo(string shelfId, int slot)
        {
            ShelfId = shelfId;
            Slot = slot;
        }
    }

    /// <summary>A shelf has another level now.</summary>
    public readonly struct ShelfLevelChanged
    {
        /// <summary>The shelf.</summary>
        public readonly string ShelfId;

        /// <summary>The new level.</summary>
        public readonly StockLevel Level;

        internal ShelfLevelChanged(string shelfId, StockLevel level)
        {
            ShelfId = shelfId;
            Level = level;
        }
    }
    /// <summary>A bare shelf sells other goods now.</summary>
    public readonly struct ShelfGoodChanged
    {
        /// <summary>The shelf.</summary>
        public readonly string ShelfId;

        /// <summary>What it sold before. No shelf sells it now.</summary>
        public readonly string OldGoodId;

        /// <summary>What it sells now.</summary>
        public readonly string NewGoodId;

        internal ShelfGoodChanged(string shelfId, string oldGoodId, string newGoodId)
        {
            ShelfId = shelfId;
            OldGoodId = oldGoodId;
            NewGoodId = newGoodId;
        }
    }
}
