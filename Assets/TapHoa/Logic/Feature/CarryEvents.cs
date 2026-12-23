namespace TapHoa.Logic.Feature
{
    // HandIndex counts from the lowest box, as it was before the event took a box away.

    /// <summary>A box went from the door into the hands, on top of the others.</summary>
    public readonly struct BoxPickedInfo
    {
        /// <summary>The goods.</summary>
        public readonly string GoodId;

        /// <summary>Where it stood at the door.</summary>
        public readonly int DoorSlot;

        /// <summary>Its place in the hands, 0 is the lowest.</summary>
        public readonly int HandIndex;

        internal BoxPickedInfo(string goodId, int doorSlot, int handIndex)
        {
            GoodId = goodId;
            DoorSlot = doorSlot;
            HandIndex = handIndex;
        }
    }

    /// <summary>A unit left a box for a shelf.</summary>
    public readonly struct ItemFlewInfo
    {
        /// <summary>The goods.</summary>
        public readonly string GoodId;

        /// <summary>The shelf that owns the unit now.</summary>
        public readonly string ShelfId;

        /// <summary>Where the unit goes on that shelf, from 0.</summary>
        public readonly int Slot;

        /// <summary>The box in the hands, 0 is the lowest.</summary>
        public readonly int HandIndex;

        internal ItemFlewInfo(string goodId, string shelfId, int slot, int handIndex)
        {
            GoodId = goodId;
            ShelfId = shelfId;
            Slot = slot;
            HandIndex = handIndex;
        }
    }

    /// <summary>A box lost its last unit and is gone.</summary>
    public readonly struct BoxEmptiedInfo
    {
        /// <summary>The goods.</summary>
        public readonly string GoodId;

        /// <summary>Its place in the hands until now, 0 is the lowest.</summary>
        public readonly int HandIndex;

        internal BoxEmptiedInfo(string goodId, int handIndex)
        {
            GoodId = goodId;
            HandIndex = handIndex;
        }
    }

    /// <summary>An opened box went back to the door.</summary>
    public readonly struct BoxDroppedInfo
    {
        /// <summary>The goods.</summary>
        public readonly string GoodId;

        /// <summary>Where it stands at the door now.</summary>
        public readonly int Slot;

        /// <summary>Its place in the hands until now, 0 is the lowest.</summary>
        public readonly int HandIndex;

        internal BoxDroppedInfo(string goodId, int slot, int handIndex)
        {
            GoodId = goodId;
            Slot = slot;
            HandIndex = handIndex;
        }
    }
}
