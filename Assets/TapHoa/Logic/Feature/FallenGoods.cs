using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Now and then a few units fall when a customer takes one, and hop back when the shopkeeper comes near. For the
    /// shelves they are units in a hand, so no unit is ever lost and nothing of this is saved. Main thread only.
    /// Rules: design/gdd/falling-goods.md.
    /// </summary>
    /// <example><code>
    /// fallen.Tick();
    /// foreach (FallenUnit unit in fallen.Units) Draw(unit);
    /// </code></example>
    public sealed class FallenGoods
    {
        // One unit after the other. Seconds.
        private const double Beat = 0.12;

        // How far a place may be from the drawn one. Metres.
        private const float Jitter = 0.1f;

        // What falls out of a hand lands so far from the feet. Metres.
        private const float SpillReach = 0.45f;

        // Around the place where customers stand to take goods: x to the side, y away from the shelf. Metres.
        private static readonly IReadOnlyList<Vector2> Places = Array.AsReadOnly(new[]
        {
            new Vector2(-0.55f, 0.1f), new Vector2(0.1f, 0.5f), new Vector2(0.6f, 0.2f), new Vector2(-0.35f, 0.65f),
        });

        private readonly IShelves _shelves;
        private readonly ICustomersRead _customers;
        private readonly IShopLayoutRead _layout;
        private readonly IShopkeeper _shopkeeper;
        private readonly IGameClock _clock;
        private readonly IRandom _random;
        private readonly HashSet<string> _clumsyGuests;
        private readonly ITuned<FallTuning> _tuning;
        private readonly ITuned<ShelfTuning> _shelfTuning;
        private readonly ITuned<SharedTuning> _shared;
        private readonly FallenUnit[] _units = new FallenUnit[FallTuning.MaxCount];

        // Where a customer took a unit since the last Tick.
        private string _takenFrom;

        // The takes of this object are not those of a customer.
        private bool _isTaking;

        // Game time of the last unit that went back. NaN until the first Tick: opening the game counts as one.
        private double _lastEnd = double.NaN;

        /// <summary>Listens to the shelves from now on.</summary>
        /// <param name="shelves">Where units fall from and go back to.</param>
        /// <param name="customers">Who took goods.</param>
        /// <param name="layout">Where a unit can lie.</param>
        /// <param name="shopkeeper">Who picks up.</param>
        /// <param name="clock">Nothing moves while it stands still.</param>
        /// <param name="random">Of its own, so it changes nothing for the customers.</param>
        /// <param name="clumsyGuests">IDs of the guests who always bump into the shelf.</param>
        /// <param name="tuning">The numbers of this system.</param>
        /// <param name="shelfTuning">For the low stock.</param>
        /// <param name="shared">For the fly time.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public FallenGoods(
            IShelves shelves, ICustomersRead customers, IShopLayoutRead layout, IShopkeeper shopkeeper, IGameClock clock,
            IRandom random, IEnumerable<string> clumsyGuests, ITuned<FallTuning> tuning,
            ITuned<ShelfTuning> shelfTuning, ITuned<SharedTuning> shared)
        {
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _customers = customers ?? throw new ArgumentNullException(nameof(customers));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _shopkeeper = shopkeeper ?? throw new ArgumentNullException(nameof(shopkeeper));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _clumsyGuests = new HashSet<string>(
                clumsyGuests ?? throw new ArgumentNullException(nameof(clumsyGuests)), StringComparer.Ordinal);
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _shelfTuning = shelfTuning ?? throw new ArgumentNullException(nameof(shelfTuning));
            _shared = shared ?? throw new ArgumentNullException(nameof(shared));
            for (int i = 0; i < _units.Length; i++) _units[i] = new FallenUnit();
            _shelves.Taken += OnTaken;
        }

        /// <summary>A unit touched the floor for the first time.</summary>
        public event Action<FallenUnitInfo> Landed;

        /// <summary>A unit left the floor and flies back.</summary>
        public event Action<FallenUnitInfo> PickedUp;

        /// <summary>Every unit, also those that do nothing now. Always the same objects.</summary>
        public IReadOnlyList<FallenUnit> Units => _units;

        /// <summary>Call it once in each frame, after the customers.</summary>
        /// <example><code>fallen.Tick();</code></example>
        public void Tick()
        {
            if (double.IsNaN(_lastEnd)) _lastEnd = _clock.GameTime;
            string shelfId = _takenFrom;
            _takenFrom = null;
            if (_clock.IsPaused) return;

            if (shelfId != null && CanFall(shelfId, out ShelfInfo shelf)) Drop(shelf);
            foreach (FallenUnit unit in _units) Move(unit);
        }

        /// <summary>
        /// Somebody lets go of a unit: it falls to the floor and goes back like the others. With no room for it on the
        /// floor it is on its shelf at once.
        /// </summary>
        /// <param name="ticket">From <see cref="IShelves.TryTake"/>. It belongs to this object now.</param>
        /// <param name="from">Where the hands are, in metres on the floor.</param>
        /// <example><code>foreach (Ticket ticket in sack) fallen.Spill(ticket, thief.Position);</code></example>
        public void Spill(Ticket ticket, Vector2 from)
        {
            foreach (FallenUnit unit in _units)
            {
                if (unit.State != FallState.None) continue;

                Vector2 aside = FloorMath.Rotate(new Vector2(0f, SpillReach), _random.Next01() * 360f);
                unit.Ticket = ticket;
                unit.From = from;
                unit.Slot = 0;
                unit.Place = IsFree(from + aside) ? from + aside : from;
                unit.Turn = _random.Next01() * 360f;
                unit.Motion = new TimedMotion(_clock.GameTime, _tuning.Value.FallTime);
                unit.HasLanded = false;
                unit.State = FallState.Falling;
                return;
            }

            _shelves.PutBack(ticket);
        }

        private bool CanFall(string shelfId, out ShelfInfo shelf)
        {
            shelf = Find(shelfId);
            FallTuning tuning = _tuning.Value;
            foreach (FallenUnit unit in _units)
            {
                if (unit.State != FallState.None) return false;
            }

            return shelf != null
                && shelf.OnShelf >= _shelfTuning.Value.LowStock + tuning.Count
                && Deadline.IsReached(_clock.GameTime, _lastEnd + tuning.Gap)
                && (IsClumsyHand() || _random.Next01() < tuning.Chance);
        }

        private bool IsClumsyHand()
        {
            IReadOnlyList<CustomerInfo> all = _customers.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].GuestId == null || all[i].LastTakenAt != _clock.GameTime) continue;
                if (_clumsyGuests.Contains(all[i].GuestId)) return true;
            }

            return false;
        }

        private void Drop(ShelfInfo shelf)
        {
            FallTuning tuning = _tuning.Value;
            _isTaking = true;
            for (int i = 0; i < tuning.Count && _shelves.TryTake(shelf.Id, out Ticket ticket); i++)
            {
                FallenUnit unit = _units[i];
                unit.Ticket = ticket;
                unit.From = null;
                unit.Slot = shelf.OnShelf;
                unit.Place = FindPlace(shelf, Places[i]);
                unit.Turn = _random.Next01() * 360f;
                unit.Motion = new TimedMotion(_clock.GameTime + i * Beat, tuning.FallTime);
                unit.HasLanded = false;
                unit.State = FallState.Falling;
            }

            _isTaking = false;
        }

        private Vector2 FindPlace(ShelfInfo shelf, Vector2 around)
        {
            around += new Vector2(_random.Next01() - 0.5f, _random.Next01() - 0.5f) * (2f * Jitter);
            Vector2 place = At(shelf, around);
            if (IsFree(place)) return place;

            place = At(shelf, new Vector2(-around.X, around.Y));
            return IsFree(place) ? place : shelf.PickSpot;
        }

        // A customer who takes goods looks at the shelf.
        private static Vector2 At(ShelfInfo shelf, Vector2 around) =>
            shelf.PickSpot + FloorMath.Rotate(new Vector2(around.X, -around.Y), shelf.PickFacingDegrees);

        private bool IsFree(Vector2 place)
        {
            Cell cell = _layout.WorldToCell(place);
            return _layout.IsOpen(cell) && _layout.KindAt(cell) != CellKind.Alley && !_layout.HasStandingDecor(cell);
        }

        private void Move(FallenUnit unit)
        {
            double now = _clock.GameTime;
            FallTuning tuning = _tuning.Value;
            switch (unit.State)
            {
                case FallState.Falling:
                    if (!unit.HasLanded && unit.Motion.Progress(now) >= FallMath.FirstTouch)
                    {
                        unit.HasLanded = true;
                        Landed?.Invoke(new FallenUnitInfo(unit.GoodId, unit.Place));
                    }

                    if (unit.Motion.IsDone(now)) unit.State = FallState.Lying;
                    break;

                case FallState.Lying:
                    bool isNear = Vector2.Distance(_shopkeeper.Position, unit.Place) <= tuning.PickRadius;
                    double goesAlone = unit.Motion.Start + unit.Motion.Duration + tuning.Patience;
                    if (isNear || Deadline.IsReached(now, goesAlone)) PickUp(unit);
                    break;

                case FallState.Returning:
                    if (!unit.Motion.IsDone(now)) break;
                    unit.State = FallState.None;
                    _lastEnd = now;
                    _shelves.PutBack(unit.Ticket);
                    break;
            }
        }

        // Those that already fly back land first.
        private void PickUp(FallenUnit unit)
        {
            int slot = Find(unit.ShelfId).OnShelf;
            foreach (FallenUnit other in _units)
            {
                if (other.State == FallState.Returning) slot++;
            }

            unit.Slot = slot;
            unit.Motion = new TimedMotion(_clock.GameTime, _shared.Value.FlyTime);
            unit.State = FallState.Returning;
            PickedUp?.Invoke(new FallenUnitInfo(unit.GoodId, unit.Place));
        }

        private ShelfInfo Find(string shelfId)
        {
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                if (_shelves.All[i].Id == shelfId) return _shelves.All[i];
            }

            return null;
        }

        // The answer waits for Tick: taking more units inside this event would mix up the order of the events.
        private void OnTaken(ShelfTaken taken)
        {
            if (!_isTaking) _takenFrom = taken.ShelfId;
        }
    }
}
