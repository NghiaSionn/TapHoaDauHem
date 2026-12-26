using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Feature
{
    /// <summary>A customer found a shelf empty.</summary>
    public readonly struct ShrugInfo
    {
        /// <summary>The customer.</summary>
        public readonly int CustomerId;

        /// <summary>The empty shelf.</summary>
        public readonly string ShelfId;

        internal ShrugInfo(int customerId, string shelfId)
        {
            CustomerId = customerId;
            ShelfId = shelfId;
        }
    }

    /// <summary>A heart rises over a customer.</summary>
    public readonly struct HeartInfo
    {
        /// <summary>The customer.</summary>
        public readonly int CustomerId;

        /// <summary><see cref="PlacedDecor.Id"/> of the piece the heart is for.</summary>
        public readonly int PlacedDecorId;

        internal HeartInfo(int customerId, int placedDecorId)
        {
            CustomerId = customerId;
            PlacedDecorId = placedDecorId;
        }
    }

    /// <summary>A customer has paid, or gives up with empty hands. The way out is still ahead.</summary>
    public readonly struct VisitInfo
    {
        /// <summary>The customer.</summary>
        public readonly int CustomerId;

        /// <summary>Whether goods go home too.</summary>
        public readonly bool Bought;

        /// <summary>How many shelves were empty.</summary>
        public readonly int EmptyShelves;

        /// <summary>From the last unit to the end of paying. Seconds of game time. 0 for empty hands.</summary>
        public readonly float Wait;

        /// <summary>Makes one. A test may too.</summary>
        public VisitInfo(int customerId, bool bought, int emptyShelves, float wait)
        {
            CustomerId = customerId;
            Bought = bought;
            EmptyShelves = emptyShelves;
            Wait = wait;
        }
    }

    /// <summary>A customer is gone from the alley.</summary>
    public readonly struct CustomerLeftInfo
    {
        /// <summary>The customer.</summary>
        public readonly int CustomerId;

        /// <summary>Whether goods went home too.</summary>
        public readonly bool Bought;

        internal CustomerLeftInfo(int customerId, bool bought)
        {
            CustomerId = customerId;
            Bought = bought;
        }
    }

    /// <summary>The customer who stands still at the counter.</summary>
    public readonly struct ReadyCustomer
    {
        /// <summary>The customer.</summary>
        public readonly int CustomerId;

        /// <summary>
        /// All units, in the order they were taken. The list stays the same until
        /// <see cref="ICustomerQueue.CompletePayment"/> has ended, whatever the hands still hold.
        /// </summary>
        public readonly IReadOnlyList<Ticket> Tickets;

        /// <summary>Where the customer stands.</summary>
        public readonly Vector2 Position;

        /// <summary>Makes one. A test may too.</summary>
        public ReadyCustomer(int customerId, IReadOnlyList<Ticket> tickets, Vector2 position)
        {
            CustomerId = customerId;
            Tickets = tickets;
            Position = position;
        }
    }
}
