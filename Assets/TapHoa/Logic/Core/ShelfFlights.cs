using System;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The units of one shelf that are still on their way, by slot. Rules: ADR-0009, section 2.
    /// </summary>
    internal sealed class ShelfFlights
    {
        private const double NotFlying = double.NaN;

        private readonly double[] _landsAt;

        // The slot of the unit that filled the shelf, or -1.
        private int _fillingSlot = -1;

        public ShelfFlights(int capacity)
        {
            _landsAt = new double[capacity];
            Clear();
        }

        public void Clear()
        {
            Array.Fill(_landsAt, NotFlying);
            _fillingSlot = -1;
        }

        public bool IsFlying(int slot) => !double.IsNaN(_landsAt[slot]);

        /// <summary>When the unit of a flying slot lands, in seconds of game time.</summary>
        public double LandsAt(int slot) => _landsAt[slot];

        public void Start(int slot, double landsAt, bool fillsShelf)
        {
            _landsAt[slot] = landsAt;
            if (fillsShelf) _fillingSlot = slot;
        }

        /// <summary>Ends a flight, by landing or on the way. Returns whether it was the unit that filled the shelf.</summary>
        public bool End(int slot)
        {
            _landsAt[slot] = NotFlying;
            if (_fillingSlot != slot) return false;

            _fillingSlot = -1;
            return true;
        }

        /// <summary>The shelf has space again, so no landing makes it full.</summary>
        public void ForgetFilling() => _fillingSlot = -1;
    }
}
