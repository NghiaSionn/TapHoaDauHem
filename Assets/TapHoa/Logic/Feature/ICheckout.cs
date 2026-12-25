using System;
using System.Numerics;

namespace TapHoa.Logic.Feature
{
    /// <summary>A unit went over the scanner.</summary>
    public readonly struct ItemScannedInfo
    {
        /// <summary>The goods.</summary>
        public readonly string GoodId;

        /// <summary>Which unit of this customer, from 0.</summary>
        public readonly int Index;

        /// <summary>The customer.</summary>
        public readonly int CustomerId;

        internal ItemScannedInfo(string goodId, int index, int customerId)
        {
            GoodId = goodId;
            Index = index;
            CustomerId = customerId;
        }
    }

    /// <summary>A customer has paid more than nothing.</summary>
    public readonly struct PaidInfo
    {
        /// <summary>What the units cost together.</summary>
        public readonly int Total;

        /// <summary>What went into the wallet: less than <see cref="Total"/> when the wallet is full.</summary>
        public readonly int Added;

        /// <summary>The customer.</summary>
        public readonly int CustomerId;

        /// <summary>Where the customer stands.</summary>
        public readonly Vector2 Position;

        /// <summary>How many payments came close together with this one, from 1.</summary>
        public readonly int Streak;

        /// <summary>What the guest gave on top, already in the wallet. Often 0.</summary>
        public readonly int Tip;

        internal PaidInfo(int total, int added, int customerId, Vector2 position, int streak, int tip = 0)
        {
            Tip = tip;
            Total = total;
            Added = added;
            CustomerId = customerId;
            Position = position;
            Streak = streak;
        }
    }

    /// <summary>The checkout for the eyes and the ears. Rules: design/gdd/checkout.md. Main thread only.</summary>
    /// <example><code>checkout.Paid += paid => FlyCoins(paid.Position, paid.Added);</code></example>
    public interface ICheckout
    {
        /// <summary>Whether a customer is served right now. False while the shopkeeper is away.</summary>
        bool IsServing { get; }

        /// <summary>A unit went over the scanner.</summary>
        event Action<ItemScannedInfo> ItemScanned;

        /// <summary>A customer has paid. The money is in the wallet already.</summary>
        event Action<PaidInfo> Paid;
    }
}
