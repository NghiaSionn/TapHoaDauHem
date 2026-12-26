using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What a customer is doing. Looking at decor comes on top, see <see cref="Customer.IsLooking"/>.</summary>
    internal enum CustomerState : byte
    {
        Entering,
        ToShelf,
        Picking,
        Shrugging,
        Waving,
        ToQueue,
        InQueue,
        Strolling,
        AtStrollSpot,
        Happy,
        ToDoor,
        ToAlley,
        ToStop,
        AtStop,

        /// <summary>On the way to a free stool.</summary>
        ToSeat,

        /// <summary>Sits and eats.</summary>
        Eating,

        /// <summary>On the way to a stack of baskets.</summary>
        ToBasket,

        /// <summary>Takes a basket from the stack.</summary>
        AtBasket,

        /// <summary>On the way to the sign with the code.</summary>
        ToPaySpot,

        /// <summary>Holds the phone at the sign.</summary>
        AtPaySpot,
    }

    /// <summary>
    /// One customer: what the outside sees, the plan, and the way there. Used again after leaving, so walking makes no
    /// garbage. <see cref="Customers"/> decides, this class only moves and remembers.
    /// </summary>
    internal sealed class Customer
    {
        private readonly FloorWay _way = new FloorWay();

        public CustomerInfo Info { get; } = new CustomerInfo();

        public CustomerState State { get; set; }

        /// <summary>Game time when the standing around of <see cref="State"/> is over.</summary>
        public double StateEndsAt { get; set; }

        public int Wants { get; set; }

        public int Shrugs { get; set; }

        /// <summary>Empty shelves of this visit, by their place in the list of shelves.</summary>
        public List<int> EmptyShelves { get; } = new List<int>(8);

        /// <summary>By the place in the list of shelves.</summary>
        public int Shelf { get; set; }

        /// <summary>Everything taken, until the visit is over.</summary>
        public List<Ticket> Tickets { get; } = new List<Ticket>(8);

        /// <summary>Game time when nothing more was wanted. Only while there are units.</summary>
        public double WaitsSince { get; set; }

        /// <summary>Has thought about one more unit of a cold shelf in this visit.</summary>
        public bool WasTempted { get; set; }

        /// <summary>Has thought about the jars at the counter in this visit.</summary>
        public bool HasPassedTheJar { get; set; }

        public int HeartsGiven { get; set; }

        /// <summary>Stands and looks at a new piece of decor. The state goes on afterwards.</summary>
        public bool IsLooking { get; set; }

        public int LookedAtId { get; set; }

        public Vector2 LookedAtPlace { get; set; }

        /// <summary>Where a special guest stands before buying.</summary>
        public GuestStop Stop { get; set; }

        /// <summary>The piece of the stop was moved or put away meanwhile.</summary>
        public bool IsStopOff { get; set; }

        /// <summary>The stool. Only in the two states of eating.</summary>
        public Seat Seat { get; set; }

        /// <summary>The stool was moved or put away.</summary>
        public bool IsSeatOff { get; set; }

        /// <summary>The stack. Only in the two states of taking a basket.</summary>
        public BasketStack Stack { get; set; }

        /// <summary>The stack was moved or put away.</summary>
        public bool IsStackOff { get; set; }

        /// <summary>Has reached a place in the queue in this visit.</summary>
        public bool HasStoodInQueue { get; set; }

        /// <summary>The sign where the customer pays alone.</summary>
        public PaySpot PaySpot { get; set; }

        /// <summary>The sign was moved or put away.</summary>
        public bool IsPaySpotOff { get; set; }

        public double LookEndsAt { get; set; }

        /// <summary>The piece was moved or put away meanwhile.</summary>
        public bool IsLookOff { get; set; }

        public Vector2 Goal => _way.Goal;

        /// <summary>The face turns towards this while standing.</summary>
        public float StandFacing { get; set; }

        public bool IsWalking =>
            State == CustomerState.Entering || State == CustomerState.ToShelf || State == CustomerState.ToQueue
            || State == CustomerState.Strolling || State == CustomerState.ToDoor || State == CustomerState.ToAlley
            || State == CustomerState.ToStop || State == CustomerState.ToSeat
            || State == CustomerState.ToBasket || State == CustomerState.ToPaySpot;

        public void Begin(int id, int looksSeed, Vector2 position, float facingDegrees)
        {
            Info.Begin(id, looksSeed, position, facingDegrees);
            StandFacing = facingDegrees;
            Wants = Shrugs = HeartsGiven = 0;
            Shelf = -1;
            EmptyShelves.Clear();
            Tickets.Clear();
            IsLooking = HasStoodInQueue = IsStopOff = IsSeatOff = IsStackOff = IsPaySpotOff = WasTempted = HasPassedTheJar = false;
            Stop = default;
            Seat = default;
            Stack = default;
            PaySpot = default;
            LookedAtId = 0;
            _way.Clear();
        }

        /// <summary>Finds the way to a place on the floor. With no way it goes straight, so nobody is ever stuck.</summary>
        public void SetGoal(Vector2 goal, IPathfinder pathfinder) => _way.Find(Info.Position, goal, pathfinder);

        /// <summary>Goes this far at most. Returns true when the end of the way is reached.</summary>
        public bool Walk(float distance)
        {
            Vector2 start = Info.Position;
            Vector2 place = start;
            bool isThere = _way.Walk(ref place, distance);
            Info.Position = place;
            Vector2 step = Info.Position - start;
            if (step != Vector2.Zero) StandFacing = FloorMath.ToDegrees(step);
            return isThere;
        }
    }
}
