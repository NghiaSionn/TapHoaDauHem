using System;

namespace TapHoa.Logic.Feature
{
    /// <summary>One kind of guests, such as the regulars. <see cref="SpecialGuests"/> asks it whose turn it is.</summary>
    /// <example><code>if (kind.IsDue) return kind.Come(customerId);</code></example>
    public interface IGuestKind : IGuestEvents
    {
        /// <summary>Whether it is the turn of this kind.</summary>
        bool IsDue { get; }

        /// <summary>One more customer appears, whoever it is.</summary>
        void CountDown();

        /// <summary>The customer is one of this kind. Never null.</summary>
        SpecialGuest Come(int customerId);
    }

    /// <summary>
    /// Every kind of guests together: at most one guest is in the shop, and when two kinds are due the first in the list
    /// comes. Rules: design/gdd/regular-customers.md, core rule 3. Main thread only.
    /// </summary>
    /// <example><code>var guests = new SpecialGuests(funnyGuests, regulars);</code></example>
    public sealed class SpecialGuests : ISpecialGuests
    {
        private readonly IGuestKind[] _kinds;

        // The one who is here now. 0 and null for nobody.
        private int _customerId;
        private IGuestKind _kind;

        /// <summary>Joins them.</summary>
        /// <param name="kinds">The first one goes first when several are due.</param>
        public SpecialGuests(params IGuestKind[] kinds)
        {
            _kinds = kinds ?? throw new ArgumentNullException(nameof(kinds));
        }

        /// <inheritdoc/>
        public SpecialGuest Arrive(int customerId)
        {
            foreach (IGuestKind kind in _kinds) kind.CountDown();
            if (_kind != null) return null;

            foreach (IGuestKind kind in _kinds)
            {
                if (!kind.IsDue) continue;

                _kind = kind;
                _customerId = customerId;
                return kind.Come(customerId);
            }

            return null;
        }

        /// <inheritdoc/>
        public bool TryGetStop(int customerId, out GuestStop stop)
        {
            stop = default;
            return IsHere(customerId) && _kind.TryGetStop(customerId, out stop);
        }

        /// <inheritdoc/>
        public void ReachedStop(int customerId)
        {
            if (IsHere(customerId)) _kind.ReachedStop(customerId);
        }

        /// <inheritdoc/>
        public void LostStop(int customerId)
        {
            if (IsHere(customerId)) _kind.LostStop(customerId);
        }

        /// <inheritdoc/>
        public void TookFirstUnit(int customerId, string goodId)
        {
            if (IsHere(customerId)) _kind.TookFirstUnit(customerId, goodId);
        }

        /// <inheritdoc/>
        public void FoundEmptyShelf(int customerId)
        {
            if (IsHere(customerId)) _kind.FoundEmptyShelf(customerId);
        }

        /// <inheritdoc/>
        public void StandsFirst(int customerId)
        {
            if (IsHere(customerId)) _kind.StandsFirst(customerId);
        }

        /// <inheritdoc/>
        public void Paid(int customerId)
        {
            if (IsHere(customerId)) _kind.Paid(customerId);
        }

        /// <inheritdoc/>
        public void MomentEnded(int customerId)
        {
            if (IsHere(customerId)) _kind.MomentEnded(customerId);
        }

        /// <inheritdoc/>
        public void Left(int customerId)
        {
            if (!IsHere(customerId)) return;

            _kind.Left(customerId);
            _kind = null;
            _customerId = 0;
        }

        private bool IsHere(int customerId) => _kind != null && customerId == _customerId;
    }
}
