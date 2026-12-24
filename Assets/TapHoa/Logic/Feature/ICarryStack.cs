using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The boxes in the hands of the shopkeeper. There is no command: walking does everything. Events come after the
    /// change. A listener must not count the stock of the whole shop. Rules: design/gdd/carry-stock.md; ADR-0009,
    /// section 4. Main thread only.
    /// </summary>
    /// <example><code>
    /// carry.ItemFlew += item => PlayTick(item.GoodId);
    /// bool hasFullHands = carry.Boxes.Count == 2;
    /// </code></example>
    public interface ICarryStack
    {
        /// <summary>The boxes, the lowest first. The same list each time, with new content.</summary>
        IReadOnlyList<BoxData> Boxes { get; }

        /// <summary>Finds the box that is emptied first: an opened one, then the highest. False for empty hands.</summary>
        /// <example><code>if (carry.TryGetNextBox(out BoxData box)) PointAtShelfOf(box.GoodId);</code></example>
        bool TryGetNextBox(out BoxData box);

        /// <summary>
        /// True for a place at the door whose box was put down in this visit. It cannot be picked up before the shopkeeper
        /// has left.
        /// </summary>
        /// <example><code>bool canPoint = !carry.IsBoxLocked(box.Slot);</code></example>
        bool IsBoxLocked(int doorSlot);

        /// <summary>Raised when a box was picked up at the door.</summary>
        event Action<BoxPickedInfo> BoxPickedUp;

        /// <summary>Raised for each unit that left a box for a shelf.</summary>
        event Action<ItemFlewInfo> ItemFlew;

        /// <summary>Raised after <see cref="ItemFlew"/> of the last unit of a box.</summary>
        event Action<BoxEmptiedInfo> BoxEmptied;

        /// <summary>Raised when an opened box went back to the door.</summary>
        event Action<BoxDroppedInfo> BoxDropped;

        /// <summary>
        /// Raised with the goods when the door has no place for an opened box. At most once for each visit.
        /// </summary>
        event Action<string> ReturnRejected;
    }
}
