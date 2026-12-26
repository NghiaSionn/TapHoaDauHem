using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>A guest who has eaten in the shop.</summary>
    /// <example><code>eatIn.Eaten += meal => money.Add(meal.Money, meal.Added, meal.Place);</code></example>
    public readonly struct EatenInfo
    {
        /// <summary>Who has eaten.</summary>
        public readonly int CustomerId;

        /// <summary>What the guest gives for the seat, in thousands of đồng.</summary>
        public readonly int Money;

        /// <summary>What the wallet had room for.</summary>
        public readonly int Added;

        /// <summary>The seat, in metres.</summary>
        public readonly Vector2 Place;

        /// <summary>One meal.</summary>
        public EatenInfo(int customerId, int money, int added, Vector2 place)
        {
            CustomerId = customerId;
            Money = money;
            Added = added;
            Place = place;
        }
    }

    /// <summary>One free seat for a guest.</summary>
    internal readonly struct Seat
    {
        public readonly int PieceId;
        public readonly Vector2 Beside;
        public readonly Vector2 Middle;
        public readonly float FacingDegrees;
        public readonly string FoodId;

        public Seat(int pieceId, Vector2 beside, Vector2 middle, float facingDegrees, string foodId)
        {
            PieceId = pieceId;
            Beside = beside;
            Middle = middle;
            FacingDegrees = facingDegrees;
            FoodId = foodId;
        }
    }

    /// <summary>
    /// The plastic stools that the player put in the shop: a guest with something to eat sits down and pays a little for
    /// it. design/gdd/eat-in.md. Main thread only.
    /// </summary>
    /// <example><code>customers.LetEat(new EatIn(layout, catalog, pathfinder, wallet, random, tuning));</code></example>
    public sealed class EatIn
    {
        // From the middle of a seat to the cell where a guest gets up: a cell and its corners.
        private const float BesideRadius = 1.1f;

        private readonly IShopLayoutRead _layout;
        private readonly IPathfinder _pathfinder;
        private readonly IWallet _wallet;
        private readonly IRandom _random;
        private readonly ITuned<EatTuning> _tuning;
        private readonly DecorNearby _decor;
        private readonly List<Vector2> _way = new List<Vector2>(64);

        // Who sits on which piece. Both lists always have the same length.
        private readonly List<int> _guests = new List<int>(8);
        private readonly List<Seat> _seats = new List<Seat>(8);

        /// <summary>With no guest on any seat.</summary>
        public EatIn(
            IShopLayoutRead layout, IItemCatalog catalog, IPathfinder pathfinder, IWallet wallet, IRandom random,
            ITuned<EatTuning> tuning)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _decor = new DecorNearby(layout, catalog ?? throw new ArgumentNullException(nameof(catalog)));
        }

        /// <summary>A guest sits down. The place, in metres.</summary>
        public event Action<Vector2> SatDown;

        /// <summary>A guest gets up and has paid for the seat.</summary>
        public event Action<EatenInfo> Eaten;

        /// <summary>How many seats are taken, also by somebody on the way.</summary>
        public int TakenCount => _guests.Count;

        internal float EatTime => _tuning.Value.EatTime;

        // Gives the guest the nearest free seat that can be reached.
        internal bool TryTake(int customerId, List<Ticket> tickets, Vector2 from, out Seat seat)
        {
            seat = default;
            string food = FindFood(tickets);
            if (food == null) return false;

            float best = float.PositiveInfinity;
            IReadOnlyList<PlacedDecor> placed = _layout.Placed;
            for (int i = 0; i < placed.Count; i++)
            {
                if (placed[i].DecorId != _tuning.Value.SeatDecor || IsTaken(placed[i].Id)) continue;

                Vector2 middle = _decor.MiddleOf(placed[i]);
                float distance = Vector2.DistanceSquared(from, middle);
                if (distance >= best || !_decor.TryFindPlaceBeside(middle, BesideRadius, from, out Vector2 beside)
                    || !_pathfinder.TryFindPath(from, beside, _way)) continue;

                best = distance;
                Vector2 look = TryFindTable(middle, out Vector2 table) ? table : beside;
                seat = new Seat(placed[i].Id, beside, middle, FloorMath.ToDegrees(look - middle), food);
            }

            // Drawn only when there is a seat, so a shop without one plays as before.
            if (float.IsPositiveInfinity(best) || _random.Next01() >= _tuning.Value.Chance) return false;

            _guests.Add(customerId);
            _seats.Add(seat);
            return true;
        }

        internal bool IsInBowl(string goodId) => _tuning.Value.IsInBowl(goodId);

        internal void SitDown(int customerId)
        {
            int index = _guests.IndexOf(customerId);
            if (index >= 0) SatDown?.Invoke(_seats[index].Middle);
        }

        internal void Finish(int customerId)
        {
            int index = _guests.IndexOf(customerId);
            if (index < 0) return;

            Vector2 middle = _seats[index].Middle;
            Leave(customerId);
            int money = TryFindTable(middle, out _) ? _tuning.Value.TablePay : _tuning.Value.Pay;
            int added = money > 0 ? _wallet.Add(money, MoneyReason.Seat) : 0;
            Eaten?.Invoke(new EatenInfo(customerId, money, added, middle));
        }

        internal void Leave(int customerId)
        {
            int index = _guests.IndexOf(customerId);
            if (index < 0) return;

            _guests.RemoveAt(index);
            _seats.RemoveAt(index);
        }

        private string FindFood(List<Ticket> tickets)
        {
            foreach (Ticket ticket in tickets)
            {
                if (_tuning.Value.IsFood(ticket.GoodId)) return ticket.GoodId;
            }

            return null;
        }

        private bool IsTaken(int pieceId)
        {
            foreach (Seat seat in _seats)
            {
                if (seat.PieceId == pieceId) return true;
            }

            return false;
        }

        // No foreach: over an interface it allocates.
        private bool TryFindTable(Vector2 middle, out Vector2 table)
        {
            table = default;
            float best = _tuning.Value.TableReach;
            bool isFound = false;
            IReadOnlyList<PlacedDecor> placed = _layout.Placed;
            for (int i = 0; i < placed.Count; i++)
            {
                if (placed[i].DecorId != _tuning.Value.TableDecor) continue;

                Vector2 center = _decor.MiddleOf(placed[i]);
                float distance = Vector2.Distance(center, middle);
                if (distance > best) continue;

                best = distance;
                table = center;
                isFound = true;
            }

            return isFound;
        }
    }
}
