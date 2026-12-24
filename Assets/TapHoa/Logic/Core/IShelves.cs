using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The goods on the shelves and in the hands of customers. Every command is refused until the game is loaded, and a
    /// refused command changes nothing. Events come after the change. A listener must not give a command to the
    /// shelves, or the next listeners hear of it in the wrong order. It must not count the stock of the whole shop
    /// either: a unit may be between two owners. Rules: design/gdd/shelves.md; ADR-0009. Main thread only.
    /// </summary>
    /// <example><code>
    /// if (shelves.TryTake("shelf_noodle", out Ticket ticket)) hand.Add(ticket);
    /// shelves.MarkSold(ticket);
    /// </code></example>
    public interface IShelves
    {
        /// <summary>Every shelf, always in the same order. Each object shows the present state.</summary>
        IReadOnlyList<ShelfInfo> All { get; }

        /// <summary>
        /// Adds one unit. False when the shelf is full, counting the units that customers hold, or sells something
        /// else.
        /// </summary>
        /// <param name="shelfId">The shelf.</param>
        /// <param name="goodId">What the unit is.</param>
        /// <param name="unitCost">What the shop paid for it, in thousands of dong.</param>
        /// <param name="slot">Where the unit goes, from 0. -1 when it is refused.</param>
        /// <example><code>if (shelves.TryStock(shelf.Id, box.GoodId, box.UnitCost, out int slot)) Fly(slot);</code></example>
        bool TryStock(string shelfId, string goodId, int unitCost, out int slot);

        /// <summary>Moves the oldest unit into the hand of a customer. False when the shelf is empty.</summary>
        /// <example><code>bool gotOne = shelves.TryTake(shelf.Id, out Ticket ticket);</code></example>
        bool TryTake(string shelfId, out Ticket ticket);

        /// <summary>Removes a held unit for good. False when the ticket was already used.</summary>
        /// <example><code>if (shelves.MarkSold(ticket)) total += price;</code></example>
        bool MarkSold(Ticket ticket);

        /// <summary>Puts a held unit back on its shelf, at once. False when the ticket was already used.</summary>
        /// <example><code>shelves.PutBack(ticket);</code></example>
        bool PutBack(Ticket ticket);

        /// <summary>
        /// Lets a bare shelf sell other goods. False when a unit of the old goods is left, when a shelf sells the new ones
        /// already, or when nobody knows them.
        /// </summary>
        /// <example><code>if (shelves.TrySetGood(shelf.Id, box.GoodId)) FillTheShelf();</code></example>
        bool TrySetGood(string shelfId, string goodId);

        /// <summary>Raised when a shelf sells other goods now. Not raised while loading.</summary>
        event Action<ShelfGoodChanged> GoodChanged;

        /// <summary>Raised for each unit that was added.</summary>
        event Action<ShelfStocked> Stocked;

        /// <summary>Raised for each unit that a customer took.</summary>
        event Action<ShelfTaken> Taken;

        /// <summary>Raised when a shelf gets another <see cref="StockLevel"/>.</summary>
        event Action<ShelfLevelChanged> LevelChanged;

        /// <summary>Raised with the shelf ID when a new unit took the last place.</summary>
        event Action<string> Filled;

        /// <summary>
        /// Raised when a new unit arrives in its slot, the flying time after <see cref="Stocked"/>. Never raised for a
        /// unit that was taken on the way or put back.
        /// </summary>
        event Action<ShelfSlotInfo> ItemLanded;

        /// <summary>
        /// Raised with the shelf ID after the landing of the unit that filled the shelf, when it is still full.
        /// </summary>
        event Action<string> FullLanded;
    }
}
