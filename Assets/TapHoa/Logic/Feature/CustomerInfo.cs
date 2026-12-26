using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Feature
{
    /// <summary>What a customer shows with the body, on top of walking or standing.</summary>
    /// <example><code>bool isGlad = customer.Act == CustomerAct.Happy;</code></example>
    public enum CustomerAct : byte
    {
        /// <summary>Nothing special.</summary>
        None,

        /// <summary>The shelf was empty.</summary>
        Shrug,

        /// <summary>Leaves without goods, and is fine with it.</summary>
        Wave,

        /// <summary>Has paid.</summary>
        Happy,

        /// <summary>Sits on a stool and eats.</summary>
        Eat,
    }

    /// <summary>
    /// What the outside may know about one customer. A live object: it always shows the present, and it is used again
    /// for a later customer with another <see cref="Id"/>. Only <see cref="Customers"/> writes it.
    /// </summary>
    /// <example><code>for (int i = 0; i &lt; customers.All.Count; i++) Draw(customers.All[i]);</code></example>
    public sealed class CustomerInfo
    {
        /// <summary>A moment before everything, for things that never happened. Game time.</summary>
        public const double Never = -1e6;

        /// <summary>Number of shirts an ordinary customer can wear (art bible, section 4).</summary>
        public const int ShirtCount = 5;

        private const float LeastHeight = 0.9f;

        private readonly List<Ticket> _hand = new List<Ticket>(8);

        internal CustomerInfo()
        {
        }

        /// <summary>Different for every customer since the game was opened, from 1.</summary>
        public int Id { get; private set; }

        /// <summary>On the floor.</summary>
        public Vector2 Position { get; internal set; }

        /// <summary>Where the face points. 0 is +z, and it grows clockwise as seen from above.</summary>
        public float FacingDegrees { get; internal set; }

        /// <summary>Whether the feet move in this frame.</summary>
        public bool IsMoving { get; internal set; }

        /// <summary>Steps since the walk began. The whole numbers are the moments a foot comes down.</summary>
        public float StepPhase { get; internal set; }

        /// <summary>What the body shows.</summary>
        public CustomerAct Act { get; internal set; }

        /// <summary>Game time when <see cref="Act"/> began.</summary>
        public double ActStartedAt { get; internal set; }

        /// <summary>How long eating takes, in seconds of play.</summary>
        public float EatTime { get; private set; }

        /// <summary>What is eaten. Null when nobody eats.</summary>
        public string FoodId { get; private set; }

        /// <summary>True when it is eaten from a bowl.</summary>
        public bool HasBowl { get; private set; }

        /// <summary>Game time when the last heart rose, or <see cref="Never"/>.</summary>
        public double HeartShownAt { get; internal set; }

        /// <summary>Who it is, such as reg_co_ba, or null for an ordinary customer.</summary>
        public string GuestId { get; private set; }

        /// <summary>Which shirt, 0 to 4. A guest has clothes of their own.</summary>
        public int ShirtIndex { get; private set; }

        /// <summary>Height as a part of the full height, 0.9 to 1.</summary>
        public float Height { get; private set; }

        /// <summary>What stands out over an ordinary head, such as a hen. Metres.</summary>
        public float Above { get; private set; }

        /// <summary>The units in the hands, the lowest first.</summary>
        public IReadOnlyList<Ticket> Hand => _hand;

        /// <summary>Game time when the last unit came from a shelf, or <see cref="Never"/>.</summary>
        public double LastTakenAt { get; private set; }

        /// <summary>Whether <see cref="Hand"/> is in a basket. Until everything is paid.</summary>
        public bool HasBasket { get; internal set; }

        /// <summary>Units in the paper bag.</summary>
        public int BagCount { get; private set; }

        // The looks do not come from IRandom, so they cannot change what a customer does.
        internal void Begin(int id, int looksSeed, Vector2 position, float facingDegrees)
        {
            Id = id;
            Position = position;
            FacingDegrees = facingDegrees;
            IsMoving = false;
            StepPhase = 0f;
            Act = CustomerAct.None;
            ActStartedAt = HeartShownAt = LastTakenAt = Never;
            BagCount = 0;
            HasBasket = false;
            GuestId = null;
            Above = 0f;
            _hand.Clear();

            uint mix = Mix(unchecked((uint)id * 2654435761u ^ (uint)looksSeed));
            ShirtIndex = (int)(mix % ShirtCount);
            Height = LeastHeight + (1f - LeastHeight) * ((mix >> 8) % 1001 / 1000f);
        }

        internal void BecomeGuest(SpecialGuest guest)
        {
            GuestId = guest.Id;
            Height = guest.Height;
            Above = guest.Above;
        }

        internal void AddToHand(Ticket ticket, double now)
        {
            _hand.Add(ticket);
            LastTakenAt = now;
        }

        internal bool MoveToBag(int ticketId)
        {
            for (int i = 0; i < _hand.Count; i++)
            {
                if (_hand[i].Id != ticketId) continue;

                _hand.RemoveAt(i);
                BagCount++;
                return true;
            }

            return false;
        }

        internal void Eat(string foodId, bool hasBowl, float seconds, double now)
        {
            FoodId = foodId;
            HasBowl = hasBowl;
            EatTime = seconds;
            SetAct(CustomerAct.Eat, now);
        }

        internal void SetAct(CustomerAct act, double now)
        {
            Act = act;
            ActStartedAt = now;
        }

        private static uint Mix(uint value)
        {
            unchecked
            {
                value = (value ^ (value >> 16)) * 0x45d9f3bu;
                value = (value ^ (value >> 16)) * 0x45d9f3bu;
                return value ^ (value >> 16);
            }
        }
    }
}
