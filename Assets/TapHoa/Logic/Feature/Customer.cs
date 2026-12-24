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
    }

    /// <summary>
    /// One customer: what the outside sees, the plan, and the way there. Used again after leaving, so walking makes no
    /// garbage. <see cref="Customers"/> decides, this class only moves and remembers.
    /// </summary>
    internal sealed class Customer
    {
        private readonly List<Vector2> _way = new List<Vector2>(32);
        private int _nextPoint;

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
        public List<Ticket> Tickets { get; } = new List<Ticket>(4);

        public int HeartsGiven { get; set; }

        /// <summary>Stands and looks at a new piece of decor. The state goes on afterwards.</summary>
        public bool IsLooking { get; set; }

        public int LookedAtId { get; set; }

        public Vector2 LookedAtPlace { get; set; }

        /// <summary>Where a special guest stands before buying.</summary>
        public GuestStop Stop { get; set; }

        /// <summary>The piece of the stop was moved or put away meanwhile.</summary>
        public bool IsStopOff { get; set; }

        /// <summary>Has reached a place in the queue in this visit.</summary>
        public bool HasStoodInQueue { get; set; }

        public double LookEndsAt { get; set; }

        /// <summary>The piece was moved or put away meanwhile.</summary>
        public bool IsLookOff { get; set; }

        public Vector2 Goal { get; private set; }

        /// <summary>The face turns towards this while standing.</summary>
        public float StandFacing { get; set; }

        public bool IsWalking =>
            State == CustomerState.Entering || State == CustomerState.ToShelf || State == CustomerState.ToQueue
            || State == CustomerState.Strolling || State == CustomerState.ToDoor || State == CustomerState.ToAlley
            || State == CustomerState.ToStop;

        public void Begin(int id, int looksSeed, Vector2 position, float facingDegrees)
        {
            Info.Begin(id, looksSeed, position, facingDegrees);
            StandFacing = facingDegrees;
            Wants = Shrugs = HeartsGiven = 0;
            Shelf = -1;
            EmptyShelves.Clear();
            Tickets.Clear();
            IsLooking = HasStoodInQueue = IsStopOff = false;
            Stop = default;
            LookedAtId = 0;
            _way.Clear();
            _nextPoint = 0;
        }

        /// <summary>Finds the way to a place on the floor. With no way it goes straight, so nobody is ever stuck.</summary>
        public void SetGoal(Vector2 goal, IPathfinder pathfinder)
        {
            Goal = goal;
            _nextPoint = 0;
            if (pathfinder.TryFindPath(Info.Position, goal, _way)) return;

            _way.Clear();
            _way.Add(goal);
        }

        /// <summary>Goes this far at most. Returns true when the end of the way is reached.</summary>
        public bool Walk(float distance)
        {
            Vector2 start = Info.Position;
            while (_nextPoint < _way.Count)
            {
                Vector2 point = _way[_nextPoint];
                float left = Vector2.Distance(Info.Position, point);
                Info.Position = FloorMath.MoveTowards(Info.Position, point, distance);
                if (Info.Position != point) break;

                distance -= left;
                _nextPoint++;
            }

            Vector2 step = Info.Position - start;
            if (step != Vector2.Zero) StandFacing = FloorMath.ToDegrees(step);
            return _nextPoint >= _way.Count;
        }
    }
}
