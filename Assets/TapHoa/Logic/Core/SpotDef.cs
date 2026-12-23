using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>A place where the shopkeeper does something by standing there. Immutable.</summary>
    /// <example><code>var counter = new SpotDef("spot_counter", SpotKind.Counter, new Vector2(-1.2f, -2.6f));</code></example>
    public readonly struct SpotDef
    {
        /// <summary>Fixed ID, for example <c>spot_counter</c>.</summary>
        public readonly string Id;

        /// <summary>What the shopkeeper does here.</summary>
        public readonly SpotKind Kind;

        /// <summary>The middle, in metres on the floor.</summary>
        public readonly Vector2 Center;

        /// <summary>Copies the data. <see cref="InteractionRings"/> refuses a spot without an ID.</summary>
        public SpotDef(string id, SpotKind kind, Vector2 center)
        {
            Id = id;
            Kind = kind;
            Center = center;
        }
    }

    /// <summary>The shopkeeper went into a spot, started its work or left it.</summary>
    public readonly struct SpotEvent
    {
        /// <summary>The spot.</summary>
        public readonly string SpotId;

        /// <summary>What the shopkeeper does there.</summary>
        public readonly SpotKind Kind;

        /// <summary>
        /// True when the shopkeeper did not walk in or out: the game was loaded, or the clock stopped or went on.
        /// </summary>
        public readonly bool CausedByLock;

        internal SpotEvent(string spotId, SpotKind kind, bool causedByLock)
        {
            SpotId = spotId;
            Kind = kind;
            CausedByLock = causedByLock;
        }
    }
}
