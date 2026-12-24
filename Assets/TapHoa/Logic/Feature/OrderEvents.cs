namespace TapHoa.Logic.Feature
{
    /// <summary>Whether goods can be ordered, or the first reason why not.</summary>
    public enum OrderResult : byte
    {
        /// <summary>It can be ordered, or it was.</summary>
        Ok,

        /// <summary>The game is still loading.</summary>
        NotLoaded,

        /// <summary>These goods are no longer sold, or never were.</summary>
        Discontinued,

        /// <summary>The pack of these goods is not open yet.</summary>
        Locked,

        /// <summary>Boxes on the way and boxes at the door take every place.</summary>
        DoorFull,

        /// <summary>A box costs more than the balance.</summary>
        NotEnoughMoney,
    }

    /// <summary>A box was ordered and paid.</summary>
    public readonly struct OrderPlacedInfo
    {
        /// <summary>Number of the order, never used twice in one shop.</summary>
        public readonly int OrderId;

        /// <summary>The goods.</summary>
        public readonly string GoodId;

        /// <summary>Game time when the box belongs to the door.</summary>
        public readonly double ArriveAt;

        internal OrderPlacedInfo(int orderId, string goodId, double arriveAt)
        {
            OrderId = orderId;
            GoodId = goodId;
            ArriveAt = arriveAt;
        }
    }

    /// <summary>A courier appears in the alley. Only a picture: no rule waits for it.</summary>
    public readonly struct DeliveryTrip
    {
        /// <summary>Game time when the courier stops at the door. No two trips have the same.</summary>
        public readonly double FirstArriveAt;

        /// <summary>Game time when the courier turns back.</summary>
        public readonly double LeaveAt;

        /// <summary>Boxes on the trip.</summary>
        public readonly int OrderCount;

        /// <summary>Copies the data.</summary>
        public DeliveryTrip(double firstArriveAt, double leaveAt, int orderCount)
        {
            FirstArriveAt = firstArriveAt;
            LeaveAt = leaveAt;
            OrderCount = orderCount;
        }
    }

    /// <summary>One box at the door.</summary>
    public readonly struct DoorBoxInfo
    {
        /// <summary>Its place, from 0.</summary>
        public readonly int Slot;

        /// <summary>The goods.</summary>
        public readonly string GoodId;

        internal DoorBoxInfo(int slot, string goodId)
        {
            Slot = slot;
            GoodId = goodId;
        }
    }
}
