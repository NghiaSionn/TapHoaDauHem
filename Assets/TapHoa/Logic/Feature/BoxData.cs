namespace TapHoa.Logic.Feature
{
    /// <summary>What is in a box, wherever the box is. Rules: ADR-0009, section 4. Immutable.</summary>
    /// <example><code>var box = new BoxData("good_noodle", count: 6, unitCost: 3, opened: false);</code></example>
    public readonly struct BoxData
    {
        /// <summary>The goods.</summary>
        public readonly string GoodId;

        /// <summary>Units still in the box, 1 or more.</summary>
        public readonly int Count;

        /// <summary>What the shop paid for one unit, in thousands of dong. 0 for a gift.</summary>
        public readonly int UnitCost;

        /// <summary>True once a unit left it for a shelf.</summary>
        public readonly bool Opened;

        /// <summary>Copies the data. Nothing is checked here.</summary>
        public BoxData(string goodId, int count, int unitCost, bool opened)
        {
            GoodId = goodId;
            Count = count;
            UnitCost = unitCost;
            Opened = opened;
        }
    }

    /// <summary>A box at the door. Immutable.</summary>
    public readonly struct DoorBox
    {
        /// <summary>Its place at the door, from 0.</summary>
        public readonly int Slot;

        /// <summary>What is in it.</summary>
        public readonly BoxData Box;

        /// <summary>Game time when it touches the ground. Nobody can pick it up before that.</summary>
        public readonly double LandsAt;

        /// <summary>
        /// <see cref="DeliveryTrip.FirstArriveAt"/> of the trip that brought it, or <see cref="NoTrip"/>.
        /// </summary>
        public readonly double TripAt;

        /// <summary>The <see cref="TripAt"/> of a box that no courier brought. It just stands there.</summary>
        public const double NoTrip = -1e6;

        internal DoorBox(int slot, BoxData box, double landsAt, double tripAt)
        {
            Slot = slot;
            Box = box;
            LandsAt = landsAt;
            TripAt = tripAt;
        }
    }

    /// <summary>A box that a courier is bringing, for drawing. Immutable.</summary>
    public readonly struct IncomingBox
    {
        /// <summary>The place it will get, as things are now.</summary>
        public readonly int ExpectedSlot;

        /// <summary>What is in it.</summary>
        public readonly BoxData Box;

        /// <summary>See <see cref="DoorBox.LandsAt"/>.</summary>
        public readonly double LandsAt;

        /// <summary>See <see cref="DoorBox.TripAt"/>.</summary>
        public readonly double TripAt;

        internal IncomingBox(int expectedSlot, BoxData box, double landsAt, double tripAt)
        {
            ExpectedSlot = expectedSlot;
            Box = box;
            LandsAt = landsAt;
            TripAt = tripAt;
        }
    }
}
