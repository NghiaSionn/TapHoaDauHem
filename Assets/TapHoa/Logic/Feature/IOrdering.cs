using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Boxes on order and boxes at the door. Every command is refused until the game is loaded, and a refused command
    /// changes nothing. Events come after the change. A listener must not ask <see cref="CanOrder"/> or
    /// <see cref="UsedDoorSlots"/>, nor count stock: money or goods may be between two owners. Rules:
    /// design/gdd/ordering.md; ADR-0009, section 3. Main thread only.
    /// </summary>
    /// <example><code>
    /// button.interactable = ordering.CanOrder("good_noodle") == OrderResult.Ok;
    /// ordering.TryOrder("good_noodle");
    /// </code></example>
    public interface IOrdering
    {
        /// <summary>Looks if one box can be ordered now. Changes nothing.</summary>
        OrderResult CanOrder(string goodId);

        /// <summary>What one box costs now, with what a better shelf saves. 0 for goods that are not there.</summary>
        int BoxCostOf(string goodId);

        /// <summary>Pays one box and orders it, or changes nothing and says why.</summary>
        /// <example><code>if (ordering.TryOrder(goodId) != OrderResult.Ok) Shake();</code></example>
        OrderResult TryOrder(string goodId);

        /// <summary>The most boxes that may be on order and at the door together.</summary>
        int MaxDoorBoxes { get; }

        /// <summary>
        /// Boxes on order and at the door. More than <see cref="MaxDoorBoxes"/> only after loading an odd file.
        /// </summary>
        int UsedDoorSlots { get; }

        /// <summary>The boxes at the door, the lowest slot first. The same list each time, with new content.</summary>
        IReadOnlyList<DoorBox> DoorBoxes { get; }

        /// <summary>
        /// Boxes that a courier is bringing, in the order they come, as of the last frame step. Only for drawing. The
        /// same list each time, with new content.
        /// </summary>
        IReadOnlyList<IncomingBox> Incoming { get; }

        /// <summary>Takes a box from the door. False when the slot is empty or the box is still falling.</summary>
        /// <example><code>if (ordering.TryTakeBox(slot, out BoxData box)) hands.Add(box);</code></example>
        bool TryTakeBox(int slot, out BoxData box);

        /// <summary>
        /// Puts a box back to the first free slot. False when boxes on order and at the door take every place.
        /// </summary>
        /// <param name="box">The box, with its opened flag.</param>
        /// <param name="slot">Where it stands now. -1 when it is refused.</param>
        /// <example><code>if (ordering.TryReturnBox(box, out int slot)) hands.Remove(box);</code></example>
        bool TryReturnBox(BoxData box, out int slot);

        /// <summary>Raised when a box was ordered.</summary>
        event Action<OrderPlacedInfo> OrderPlaced;

        /// <summary>Raised when a courier appears, a moment before the first box of the trip arrives.</summary>
        event Action<DeliveryTrip> CourierArriving;

        /// <summary>Raised when an ordered box belongs to the door. It may still be in the air.</summary>
        event Action<DoorBoxInfo> BoxArrived;

        /// <summary>Raised when a box that a courier brought touches the ground.</summary>
        event Action<DoorBoxInfo> BoxLanded;

        /// <summary>Raised with the slot when a box was picked up.</summary>
        event Action<int> DoorBoxTaken;

        /// <summary>Raised when a box was put back.</summary>
        event Action<DoorBoxInfo> DoorBoxReturned;
    }

    /// <summary>Takes boxes that did not fit in the hands, while the game is loading. No event.</summary>
    public interface IDoorBoxLoad
    {
        /// <summary>Puts the box to the first free slot. False when every place is taken.</summary>
        bool TryPlaceLoaded(BoxData box);
    }
}
