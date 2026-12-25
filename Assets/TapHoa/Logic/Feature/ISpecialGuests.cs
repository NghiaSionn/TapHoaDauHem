using System.Numerics;

namespace TapHoa.Logic.Feature
{
    /// <summary>Somebody the player can recognise. Always looks the same. Immutable.</summary>
    /// <example><code>var aunt = new SpecialGuest("reg_co_ba", 0.97f);</code></example>
    public sealed class SpecialGuest
    {
        /// <summary>Makes one.</summary>
        /// <param name="id">Never changes: it is in the save file.</param>
        /// <param name="height">As a part of the full height, 0 to 1.</param>
        /// <param name="above">What stands out over an ordinary head, such as a hen. Metres.</param>
        public SpecialGuest(string id, float height, float above = 0f)
        {
            Id = id;
            Height = height;
            Above = above;
        }

        /// <summary>Such as reg_co_ba.</summary>
        public string Id { get; }

        /// <summary>Height as a part of the full height.</summary>
        public float Height { get; }

        /// <summary>What stands out over an ordinary head. Metres.</summary>
        public float Above { get; }
    }

    /// <summary>Where a special guest stands for a while before buying.</summary>
    public readonly struct GuestStop
    {
        /// <summary>On the floor.</summary>
        public readonly Vector2 Place;

        /// <summary>The guest looks at this.</summary>
        public readonly Vector2 LookAt;

        /// <summary>Of game time.</summary>
        public readonly float Seconds;

        /// <summary>The piece of decor it is about: without it, or when it moves, there is no stop. 0 for none.</summary>
        public readonly int PlacedDecorId;

        /// <summary>Makes one.</summary>
        public GuestStop(Vector2 place, Vector2 lookAt, float seconds, int placedDecorId)
        {
            Place = place;
            LookAt = lookAt;
            Seconds = seconds;
            PlacedDecorId = placedDecorId;
        }
    }

    /// <summary>What a special guest does. Each call has the customer it is about.</summary>
    /// <example><code>guests.Paid(customerId);</code></example>
    public interface IGuestEvents
    {
        /// <summary>A customer goes through the door. Returns false when that customer goes to a shelf at once.</summary>
        bool TryGetStop(int customerId, out GuestStop stop);

        /// <summary>The customer stands at the stop now.</summary>
        void ReachedStop(int customerId);

        /// <summary>The piece of decor was moved or put away, so the customer goes to a shelf.</summary>
        void LostStop(int customerId);

        /// <summary>The customer has the first unit of the visit.</summary>
        void TookFirstUnit(int customerId, string goodId);

        /// <summary>The customer found a shelf empty.</summary>
        void FoundEmptyShelf(int customerId);

        /// <summary>The customer stands before the counter now. Again when everybody finds the way once more.</summary>
        void StandsFirst(int customerId);

        /// <summary>The customer has paid and goes home.</summary>
        void Paid(int customerId);

        /// <summary>What the customer did last is over: a stop, a unit, a shrug, or the way to a shelf.</summary>
        void MomentEnded(int customerId);

        /// <summary>The customer is gone from the alley.</summary>
        void Left(int customerId);
    }

    /// <summary>
    /// Decides which customers are special and hears what they do. <see cref="Customers"/> calls it and does everything
    /// else, so a special guest buys like all others. Rules: design/gdd/regular-customers.md, core rules 2 to 6. Main
    /// thread only.
    /// </summary>
    /// <example><code>SpecialGuest guest = guests.Arrive(customerId);</code></example>
    public interface ISpecialGuests : IGuestEvents
    {
        /// <summary>A customer appears in the alley. Returns null for an ordinary one.</summary>
        SpecialGuest Arrive(int customerId);
    }
}
