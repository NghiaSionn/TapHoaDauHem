using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What the thief does now.</summary>
    /// <example><code>bool isGuilty = thief.State == ThiefState.Fleeing;</code></example>
    public enum ThiefState : byte
    {
        /// <summary>Nobody is there.</summary>
        Away,

        /// <summary>In the alley, on the way to the door.</summary>
        Coming,

        /// <summary>In the shop, on tiptoe.</summary>
        Sneaking,

        /// <summary>At the shelf, looking around.</summary>
        Looking,

        /// <summary>Puts goods into the sack.</summary>
        Taking,

        /// <summary>Runs out of the shop.</summary>
        Fleeing,

        /// <summary>The shopkeeper was faster.</summary>
        Caught,

        /// <summary>Says sorry, and goes home without goods.</summary>
        Leaving,
    }

    /// <summary>How a visit of the thief ended.</summary>
    /// <example><code>thief.Escaped += end => { if (end.Units > 0) TellThePlayer(); };</code></example>
    public readonly struct ThiefEndInfo
    {
        /// <summary>Units that were in the sack.</summary>
        public readonly int Units;

        /// <summary>What the thief left, in thousands of dong.</summary>
        public readonly int Money;

        /// <summary>Where it happened, in metres on the floor.</summary>
        public readonly Vector2 Place;

        internal ThiefEndInfo(int units, int money, Vector2 place)
        {
            Units = units;
            Money = money;
            Place = place;
        }
    }

    /// <summary>
    /// Some nights a clumsy thief sneaks in, puts a few units into a sack and runs. The shopkeeper only has to touch the
    /// thief: the goods fall out and go back to their shelf. Decor that watches the shop makes the thief slower and less
    /// greedy. Nothing of it is saved: goods in the sack count as goods on the shelf until the thief is gone. Rules:
    /// design/gdd/thief.md. Main thread only. A frame allocates nothing.
    /// </summary>
    /// <example><code>
    /// thief.Caught += end => audio.Play(SoundId.Coin);
    /// thief.Tick(); // each frame, before the goods on the floor
    /// </code></example>
    public sealed class Thief
    {
        private const double Never = double.PositiveInfinity;

        private readonly IShelves _shelves;
        private readonly FallenGoods _fallen;
        private readonly IShopLayoutRead _layout;
        private readonly IPathfinder _pathfinder;
        private readonly IShopkeeper _shopkeeper;
        private readonly IShopLevel _level;
        private readonly IWallet _wallet;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly IRandom _random;
        private readonly ITuned<ThiefTuning> _tuning;
        private readonly FloorWay _way = new FloorWay();
        private readonly List<Ticket> _sack = new List<Ticket>(ThiefTuning.MaxUnits);

        private Vector2 _position;
        private ShelfInfo _shelf;
        private double _comesAt = Never;
        private double _endsAt;
        private int _wants;
        private bool _isAtDoor;
        private Vector2 _keeperStoodAt;
        private bool _isChased;

        /// <summary>Waits for the first night.</summary>
        /// <param name="random">Of its own, so it changes nothing for the customers.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public Thief(
            IShelves shelves, FallenGoods fallen, IShopLayoutRead layout, IPathfinder pathfinder,
            IDecorSession decorSession, IShopkeeper shopkeeper, IShopLevel level, IWallet wallet, IGameClock clock,
            ISaveService saves, IRandom random, ITuned<ThiefTuning> tuning)
        {
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _fallen = fallen ?? throw new ArgumentNullException(nameof(fallen));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            if (decorSession == null) throw new ArgumentNullException(nameof(decorSession));
            _shopkeeper = shopkeeper ?? throw new ArgumentNullException(nameof(shopkeeper));
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            clock.PhaseChanged += OnPhaseChanged;
            decorSession.Exited += FindTheWayAgain;
        }

        /// <summary>The thief is inside the door. Gives the place.</summary>
        public event Action<Vector2> Entered;

        /// <summary>The shopkeeper touched the thief.</summary>
        public event Action<ThiefEndInfo> Caught;

        /// <summary>The thief is gone with the sack, which may be empty.</summary>
        public event Action<ThiefEndInfo> Escaped;

        /// <summary>What the thief does now.</summary>
        public ThiefState State { get; private set; }

        /// <summary>Where the feet are, in metres on the floor.</summary>
        public Vector2 Position => _position;

        /// <summary>Where the face looks. 0 is into the shop.</summary>
        public float FacingDegrees { get; private set; }

        /// <summary>Units in the sack.</summary>
        public int UnitsInSack => _sack.Count;

        /// <summary>Game time of the last change of <see cref="State"/>.</summary>
        public double StateSince { get; private set; }

        /// <summary>How many different things watch the shop now.</summary>
        public int GuardCount
        {
            get
            {
                int count = 0;
                IReadOnlyList<string> guards = _tuning.Value.Guards;
                for (int i = 0; i < guards.Count; i++)
                {
                    if (IsPlaced(guards[i])) count++;
                }

                return count;
            }
        }

        private bool CanBeCaught => State >= ThiefState.Sneaking && State <= ThiefState.Fleeing;

        /// <summary>Call it once in each frame, after the customers.</summary>
        /// <example><code>thief.Tick();</code></example>
        public void Tick()
        {
            if (!_saves.IsLoaded || _clock.IsPaused) return;

            double now = _clock.GameTime;
            if (State == ThiefState.Away)
            {
                if (Deadline.IsReached(now, _comesAt)) Come();
                return;
            }

            // Somebody who has only stood there since the door opened is no chase: rule 5 of the design.
            if (_shopkeeper.Position != _keeperStoodAt) _isChased = true;
            if (CanBeCaught && _isChased
                && Vector2.Distance(_shopkeeper.Position, _position) <= _tuning.Value.CatchRadius)
            {
                GetCaught();
                return;
            }

            switch (State)
            {
                case ThiefState.Looking:
                    if (Deadline.IsReached(now, _endsAt)) TakeOrFlee();
                    break;
                case ThiefState.Taking:
                    if (!Deadline.IsReached(now, _endsAt)) break;
                    PutIntoSack();
                    TakeOrFlee();
                    break;
                case ThiefState.Caught:
                    if (Deadline.IsReached(now, _endsAt)) GoOut(ThiefState.Leaving);
                    break;
                default:
                    if (Walk()) Arrive();
                    break;
            }
        }

        private void OnPhaseChanged(PhaseChange change)
        {
            // A jump of the clock, as after loading, brings nobody.
            if (change.Instant || change.To != DayPhase.Night) return;

            // Drawn each night, so a level does not change what comes later.
            bool comes = _random.Next01() < _tuning.Value.Chance;
            float wait = _random.Next01() * _tuning.Value.Latest;
            if (comes && State == ThiefState.Away && _level.Level >= _tuning.Value.Level) _comesAt = _clock.GameTime + wait;
        }

        private void Come()
        {
            _comesAt = Never;
            _shelf = FindFullest();
            if (_shelf == null) return;

            _position = _layout.Anchors.AlleyPoint;
            _isAtDoor = false;
            GoTo(ThiefState.Coming, _layout.Anchors.Door);
        }

        private void Arrive()
        {
            switch (State)
            {
                case ThiefState.Coming:
                    GoTo(ThiefState.Sneaking, _shelf.PickSpot);
                    _keeperStoodAt = _shopkeeper.Position;
                    _isChased = false;
                    Entered?.Invoke(_position);
                    break;
                case ThiefState.Sneaking:
                    // What watches the shop now counts, not what watched it at the door.
                    int guards = GuardCount;
                    _wants = Math.Max(0, _tuning.Value.Units - guards);
                    FacingDegrees = _shelf.PickFacingDegrees;
                    StandFor(ThiefState.Looking, _tuning.Value.LookTime + guards * _tuning.Value.GuardTime);
                    break;
                default:
                    if (!_isAtDoor)
                    {
                        _isAtDoor = true;
                        _way.Find(_position, _layout.Anchors.AlleyPoint, _pathfinder);
                    }
                    else
                    {
                        Vanish();
                    }

                    break;
            }
        }

        private void TakeOrFlee()
        {
            if (_sack.Count < _wants && _shelf.OnShelf > 0) StandFor(ThiefState.Taking, _tuning.Value.TakeTime);
            else GoOut(ThiefState.Fleeing);
        }

        private void PutIntoSack()
        {
            if (_shelves.TryTake(_shelf.Id, out Ticket ticket)) _sack.Add(ticket);
        }

        private void GetCaught()
        {
            int units = _sack.Count;
            foreach (Ticket ticket in _sack) _fallen.Spill(ticket, _position);
            _sack.Clear();
            Vector2 towards = _shopkeeper.Position - _position;
            if (towards != Vector2.Zero) FacingDegrees = FloorMath.ToDegrees(towards);
            StandFor(ThiefState.Caught, _tuning.Value.CaughtTime);
            int money = _wallet.Add(_tuning.Value.SorryMoney, MoneyReason.Tip);
            Caught?.Invoke(new ThiefEndInfo(units, money, _position));
        }

        private void Vanish()
        {
            bool isFree = State == ThiefState.Fleeing;
            int units = _sack.Count;
            foreach (Ticket ticket in _sack) _shelves.MarkSold(ticket);
            _sack.Clear();
            Change(ThiefState.Away);
            if (isFree) Escaped?.Invoke(new ThiefEndInfo(units, 0, _position));
        }

        private void GoOut(ThiefState state)
        {
            _isAtDoor = false;
            GoTo(state, _layout.Anchors.Door);
        }

        private void GoTo(ThiefState state, Vector2 goal)
        {
            Change(state);
            _way.Find(_position, goal, _pathfinder);
        }

        private void StandFor(ThiefState state, float seconds)
        {
            Change(state);
            _endsAt = _clock.GameTime + seconds;
        }

        private void Change(ThiefState state)
        {
            State = state;
            StateSince = _clock.GameTime;
        }

        // Returns true at the end of the way.
        private bool Walk()
        {
            bool isFast = State == ThiefState.Fleeing;
            Vector2 start = _position;
            float speed = isFast ? _tuning.Value.RunSpeed : _tuning.Value.SneakSpeed;
            bool isThere = _way.Walk(ref _position, speed * _clock.GameDelta);
            Vector2 step = _position - start;
            if (step != Vector2.Zero) FacingDegrees = FloorMath.ToDegrees(step);
            return isThere;
        }

        // The player may have put something on the way.
        private void FindTheWayAgain()
        {
            bool isWalking = State == ThiefState.Coming || State == ThiefState.Sneaking
                || State == ThiefState.Fleeing || State == ThiefState.Leaving;
            if (isWalking) _way.Find(_position, _way.Goal, _pathfinder);
        }

        // The loss hurts least there. Null when every shelf is empty.
        private ShelfInfo FindFullest()
        {
            ShelfInfo best = null;
            IReadOnlyList<ShelfInfo> all = _shelves.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].OnShelf > (best == null ? 0 : best.OnShelf)) best = all[i];
            }

            return best;
        }

        // No foreach: over an interface it allocates.
        private bool IsPlaced(string decorId)
        {
            IReadOnlyList<PlacedDecor> placed = _layout.Placed;
            for (int i = 0; i < placed.Count; i++)
            {
                if (placed[i].DecorId == decorId) return true;
            }

            return false;
        }
    }
}
