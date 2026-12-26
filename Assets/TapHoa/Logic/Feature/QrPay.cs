using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>The sign a guest goes to, to pay alone.</summary>
    internal readonly struct PaySpot
    {
        public readonly int PieceId;
        public readonly Vector2 Beside;
        public readonly Vector2 Middle;

        public PaySpot(int pieceId, Vector2 beside, Vector2 middle)
        {
            PieceId = pieceId;
            Beside = beside;
            Middle = middle;
        }
    }

    /// <summary>
    /// Signs with a code to pay by phone: a guest with few units pays there alone, when the counter is busy. One guest at
    /// a sign. The player still earns more at the counter: only there are rows of payments and tips.
    /// Rules: design/gdd/qr-pay.md. Main thread only.
    /// </summary>
    /// <example><code>
    /// var qrPay = new QrPay(layout, catalog, pathfinder, checkout, random, tuning);
    /// customers.LetPayAlone(qrPay);
    /// </code></example>
    public sealed class QrPay
    {
        // From the middle of a sign to the cell where a guest stands: a cell and its corners.
        private const float BesideRadius = 1.1f;

        private readonly IShopLayoutRead _layout;
        private readonly IPathfinder _pathfinder;
        private readonly Checkout _checkout;
        private readonly IRandom _random;
        private readonly ITuned<QrPayTuning> _tuning;
        private readonly DecorNearby _decor;
        private readonly List<Vector2> _way = new List<Vector2>(64);

        // Who pays where, also on the way to it. Both lists always have the same length.
        private readonly List<int> _guests = new List<int>(4);
        private readonly List<PaySpot> _spots = new List<PaySpot>(4);

        /// <summary>Connects the signs to the shop.</summary>
        /// <param name="layout">Where the signs stand.</param>
        /// <param name="catalog">How big a sign is.</param>
        /// <param name="pathfinder">A sign that cannot be reached is not used.</param>
        /// <param name="checkout">Takes the money.</param>
        /// <param name="random">Who likes to pay alone. Asked only when a sign is free.</param>
        /// <param name="tuning">The numbers.</param>
        public QrPay(
            IShopLayoutRead layout, IItemCatalog catalog, IPathfinder pathfinder, Checkout checkout, IRandom random,
            ITuned<QrPayTuning> tuning)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _checkout = checkout ?? throw new ArgumentNullException(nameof(checkout));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _decor = new DecorNearby(layout, catalog ?? throw new ArgumentNullException(nameof(catalog)));
        }

        /// <summary>A guest holds the phone at the sign in this place.</summary>
        public event Action<Vector2> Scanned;

        /// <summary>How many signs are in use, also by a guest on the way.</summary>
        public int UsedCount => _guests.Count;

        internal float PayTime => _tuning.Value.PayTime;

        // Keeps the nearest free sign for the guest.
        internal bool TryTake(int customerId, int unitCount, int waitingCount, Vector2 from, out PaySpot spot)
        {
            spot = default;
            QrPayTuning tuning = _tuning.Value;
            if (unitCount > tuning.MaxUnits || waitingCount < tuning.MinWaiting) return false;

            float best = float.PositiveInfinity;
            IReadOnlyList<PlacedDecor> placed = _layout.Placed;
            for (int i = 0; i < placed.Count; i++)
            {
                if (placed[i].DecorId != tuning.SignDecor || IsUsed(placed[i].Id)) continue;

                Vector2 middle = _decor.MiddleOf(placed[i]);
                float distance = Vector2.DistanceSquared(from, middle);
                if (distance >= best || !_decor.TryFindPlaceBeside(middle, BesideRadius, from, out Vector2 beside)
                    || !_pathfinder.TryFindPath(from, beside, _way)) continue;

                best = distance;
                spot = new PaySpot(placed[i].Id, beside, middle);
            }

            // Drawn only when there is a sign, so a shop without one plays as before.
            if (float.IsPositiveInfinity(best) || _random.Next01() >= tuning.Chance) return false;

            _guests.Add(customerId);
            _spots.Add(spot);
            return true;
        }

        // The guest has come to the sign.
        internal void Scan(int customerId)
        {
            int index = _guests.IndexOf(customerId);
            if (index >= 0) Scanned?.Invoke(_spots[index].Middle);
        }

        // The money is there: the sign is free for the next one.
        internal void Pay(int customerId, IReadOnlyList<Ticket> tickets, Vector2 place)
        {
            Leave(customerId);
            _checkout.PayAtTheSign(customerId, tickets, place);
        }

        // Nothing happens for a guest who has no sign.
        internal void Leave(int customerId)
        {
            int index = _guests.IndexOf(customerId);
            if (index < 0) return;

            _guests.RemoveAt(index);
            _spots.RemoveAt(index);
        }

        private bool IsUsed(int pieceId)
        {
            foreach (PaySpot spot in _spots)
            {
                if (spot.PieceId == pieceId) return true;
            }

            return false;
        }
    }
}
