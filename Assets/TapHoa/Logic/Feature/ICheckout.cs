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

        /// <summary>True when the helper scanned it, not the shopkeeper.</summary>
        public readonly bool IsByHelper;

        /// <summary>True when the guest did it alone at the sign with the code: the unit never saw the counter.</summary>
        public readonly bool IsBySign;

        internal ItemScannedInfo(
            string goodId, int index, int customerId, bool isByHelper = false, bool isBySign = false)
        {
            IsBySign = isBySign;
            IsByHelper = isByHelper;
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

        /// <summary>True when the guest paid alone at the sign with the code, far from the counter.</summary>
        public readonly bool IsBySign;

        internal PaidInfo(
            int total, int added, int customerId, Vector2 position, int streak, int tip = 0, bool isBySign = false)
        {
            IsBySign = isBySign;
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
        /// <summary>Whether the shopkeeper serves a customer right now.</summary>
        bool IsServing { get; }

        /// <summary>Whether the helper serves a customer right now. Never together with <see cref="IsServing"/>.</summary>
        bool IsHelperServing { get; }

        /// <summary>A unit went over the scanner, or was paid at the sign with the code.</summary>
        event Action<ItemScannedInfo> ItemScanned;

        /// <summary>A customer has paid. The money is in the wallet already.</summary>
        event Action<PaidInfo> Paid;
    }
}
