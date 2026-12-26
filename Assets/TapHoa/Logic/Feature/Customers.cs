using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The customers: when they come, what they take, the queue, and the hearts for new decor. Nobody is ever angry and
    /// nobody leaves the queue without paying. Everything runs by the game time, and nothing of it is saved: a unit in
    /// the hands still counts for its shelf. Rules: design/gdd/customers.md, ADR-0009. Main thread only.
    /// </summary>
    /// <example><code>
    /// customers.Tick(); // once per frame, after CarryStack and before Checkout
    /// </code></example>
    public sealed class Customers : ICustomersRead, ICustomerQueue
    {
        // Someone who strolls looks this far to both sides, once in this many seconds. Only for the picture.
        private const float LookAroundDegrees = 40f;
        private const float LookAroundTime = 5f;

        /// <summary>Seconds of play for the hop onto a stool, and for the one down again.</summary>
        public const float HopTime = 0.35f;

        private readonly IShelves _shelves;
        private readonly IShopLayoutRead _layout;
        private readonly IDecorHearts _hearts;
        private readonly IPathfinder _pathfinder;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly IRandom _random;
        private readonly IRandom _arrivals;
        private readonly int _looksSeed;
        private readonly ITuned<CustomerTuning> _tuning;
        private readonly ILog _log;
        private readonly DecorNearby _decor;
        private readonly ISpecialGuests _guests;
        private readonly IShopSize _size;
        private readonly IShelfKinds _kinds;
        private readonly IItemCatalog _catalog;

        // The two lists always hold the same customers in the same order.
        private readonly List<Customer> _customers = new List<Customer>(10);
        private readonly List<CustomerInfo> _infos = new List<CustomerInfo>(10);
        private readonly Stack<Customer> _unused = new Stack<Customer>(10);

        // Made at the first tick: the map is not there before loading.
        private CustomerQueue _queue;
        private double _nextSpawnAt;
        private int _lastId;
        private IShopStars _stars;
        private StreetCall _call;
        private EatIn _eatIn;
        private Baskets _baskets;
        private Craze _craze;
        private QrPay _qrPay;

        /// <summary>Creates the system. It does nothing until the save file is loaded.</summary>
        /// <param name="random">For what customers do in the shop.</param>
        /// <param name="arrivals">
        /// For when they come and how much they want. It is another one, so a guest who stops on the way changes nothing
        /// about who comes next.
        /// </param>
        /// <param name="guests">Null for a shop with ordinary customers only.</param>
        /// <param name="looksSeed">Changes the shirts and heights, and nothing else.</param>
        /// <param name="kinds">Null for a shop where every shelf is of wood.</param>
        public Customers(
            IShelves shelves, IShopLayoutRead layout, IDecorHearts hearts, IPathfinder pathfinder,
            IDecorSession decorSession, IItemCatalog catalog, IGameClock clock, ISaveService saves, IRandom random,
            IRandom arrivals, int looksSeed, ISpecialGuests guests, ITuned<CustomerTuning> tuning, ILog log,
            IShopSize size = null, IShelfKinds kinds = null)
        {
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _hearts = hearts ?? throw new ArgumentNullException(nameof(hearts));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            if (decorSession == null) throw new ArgumentNullException(nameof(decorSession));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _arrivals = arrivals ?? throw new ArgumentNullException(nameof(arrivals));
            _looksSeed = looksSeed;
            _guests = guests;
            _size = size;
            _kinds = kinds;
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _decor = new DecorNearby(layout, _catalog);

            _layout.DecorMoved += piece => StopLookingAt(piece.Id);
            _layout.DecorStowed += piece => StopLookingAt(piece.Id);
            decorSession.Exited += FindWaysAgain;
        }

        /// <inheritdoc/>
        public event Action<int> CustomerEntered;

        /// <inheritdoc/>
        public event Action<ShrugInfo> Shrugged;

        /// <inheritdoc/>
        public event Action<HeartInfo> HeartShown;

        /// <inheritdoc/>
        public event Action<VisitInfo> VisitEnded;

        /// <inheritdoc/>
        public event Action<CustomerLeftInfo> CustomerLeft;

        /// <inheritdoc/>
        public IReadOnlyList<CustomerInfo> All => _infos;

        /// <inheritdoc/>
        public int WaitingCount => _queue == null ? 0 : _queue.Count;

        /// <inheritdoc/>
        public bool TryGetReady(out ReadyCustomer customer)
        {
            Customer first = _queue?.First;
            bool isReady = first != null && first.State == CustomerState.InQueue;
            customer = isReady ? new ReadyCustomer(first.Info.Id, first.Tickets, first.Info.Position) : default;
            return isReady;
        }

        /// <inheritdoc/>
        public void RemoveFromHand(int customerId, Ticket ticket)
        {
            foreach (Customer customer in _customers)
            {
                if (customer.Info.Id == customerId && customer.Info.MoveToBag(ticket.Id)) return;
            }

            _log.Error($"Customers: customer {customerId} does not hold unit {ticket.Id}");
        }

        /// <inheritdoc/>
        public void CompletePayment(int customerId)
        {
            Customer payer = _queue?.First;
            if (payer == null || payer.Info.Id != customerId || payer.State != CustomerState.InQueue)
            {
                _log.Error($"Customers: customer {customerId} is not at the counter");
                return;
            }

            double now = _clock.GameTime;
            _queue.RemoveFirst();
            payer.SetGoal(PlaceBeside(payer.Info.Position), _pathfinder);
            for (int place = 0; place < _queue.Count; place++) GoToPlace(_queue[place], place);
            BeHappy(payer, now);
        }

        /// <summary>From now on a shop with more stars has more guests. It comes later, for the stars listen to them.</summary>
        /// <example><code>customers.ComeFor(stars);</code></example>
        public void ComeFor(IShopStars stars) => _stars = stars ?? throw new ArgumentNullException(nameof(stars));

        /// <summary>From now on the loudspeaker brings guests.</summary>
        public void Hear(StreetCall call)
        {
            _call = call ?? throw new ArgumentNullException(nameof(call));

            // Who is on the way already hurries too, so the call is felt at once.
            _call.Started += _ =>
            {
                double now = _clock.GameTime;
                if (_nextSpawnAt > now) _nextSpawnAt = now + (_nextSpawnAt - now) / _call.GuestFactor;
            };
        }

        /// <summary>From now on a guest who has paid may sit down and eat.</summary>
        public void LetEat(EatIn eatIn) => _eatIn = eatIn ?? throw new ArgumentNullException(nameof(eatIn));

        /// <summary>From now on a guest with few units may pay alone at a sign.</summary>
        /// <example><code>customers.LetPayAlone(qrPay);</code></example>
        public void LetPayAlone(QrPay qrPay) => _qrPay = qrPay ?? throw new ArgumentNullException(nameof(qrPay));

        /// <summary>From now on a guest who comes in may take a basket and buy more.</summary>
        /// <example><code>customers.LetCarry(baskets);</code></example>
        public void LetCarry(Baskets baskets) => _baskets = baskets ?? throw new ArgumentNullException(nameof(baskets));

        /// <summary>From now on the good that the whole alley wants draws the guests.</summary>
        /// <example><code>customers.Crave(craze);</code></example>
        public void Crave(Craze craze) => _craze = craze ?? throw new ArgumentNullException(nameof(craze));

        /// <summary>Returns what a guest thinks now. False when nobody has this number.</summary>
        /// <param name="customerId">The number of the guest.</param>
        /// <param name="waitLimit">Who waits longer than this to pay is less happy, in seconds.</param>
        /// <param name="guest">The guest.</param>
        /// <param name="thought">The thing and the face.</param>
        /// <example><code>customers.TryGetThought(id, 12f, out CustomerInfo guest, out GuestThought thought);</code></example>
        public bool TryGetThought(int customerId, float waitLimit, out CustomerInfo guest, out GuestThought thought)
        {
            guest = null;
            thought = default;
            foreach (Customer customer in _customers)
            {
                if (customer.Info.Id != customerId) continue;

                guest = customer.Info;
                ThoughtKind kind = KindOf(customer);
                thought = new GuestThought(kind, ThoughtGoodOf(customer, kind), MoodOf(customer, waitLimit));
                return true;
            }

            return false;
        }

        /// <summary>Runs one frame.</summary>
        public void Tick()
        {
            if (!_saves.IsLoaded || _clock.IsPaused) return;

            double now = _clock.GameTime;
            if (_queue == null) Open(now);

            // A plain loop: someone may leave in it.
            for (int i = 0; i < _customers.Count; i++)
            {
                if (Update(_customers[i], now)) continue;

                Remove(i);
                i--;
            }

            // Last, so a place that became free in this frame is taken in this frame.
            if (Deadline.IsReached(now, _nextSpawnAt) && _customers.Count < _tuning.Value.MaxCustomers) Spawn(now);
        }

        private static ThoughtKind KindOf(Customer customer)
        {
            if (customer.IsLooking) return ThoughtKind.None;

            switch (customer.State)
            {
                case CustomerState.ToShelf:
                case CustomerState.Picking:
                case CustomerState.ToSeat:
                case CustomerState.Eating:
                    return ThoughtKind.Good;
                case CustomerState.Shrugging:
                    return ThoughtKind.Missing;
                case CustomerState.ToBasket:
                case CustomerState.AtBasket:
                    return ThoughtKind.Basket;
                case CustomerState.ToQueue:
                case CustomerState.InQueue:
                case CustomerState.Strolling:
                case CustomerState.AtStrollSpot:
                case CustomerState.ToPaySpot:
                case CustomerState.AtPaySpot:
                    return ThoughtKind.Pay;
                default:
                    return LeavesWithNothing(customer) ? ThoughtKind.Missing : ThoughtKind.None;
            }
        }

        private static bool LeavesWithNothing(Customer customer) =>
            customer.Tickets.Count == 0 && customer.EmptyShelves.Count > 0
            && (customer.State == CustomerState.Waving || customer.State == CustomerState.ToDoor
                || customer.State == CustomerState.ToAlley);

        private string ThoughtGoodOf(Customer customer, ThoughtKind kind)
        {
            if (kind == ThoughtKind.Missing) return _shelves.All[customer.EmptyShelves[^1]].GoodId;
            if (kind != ThoughtKind.Good) return null;

            bool eats = customer.State == CustomerState.ToSeat || customer.State == CustomerState.Eating;
            return eats ? customer.Info.FoodId : _shelves.All[customer.Shelf].GoodId;
        }

        private GuestMood MoodOf(Customer customer, float waitLimit)
        {
            int trouble = customer.EmptyShelves.Count - (customer.HeartsGiven > 0 ? 1 : 0);
            if (LeavesWithNothing(customer)) trouble++;
            if (KindOf(customer) == ThoughtKind.Pay && _clock.GameTime - customer.WaitsSince > waitLimit) trouble++;
            return trouble <= 0 ? GuestMood.Happy : trouble == 1 ? GuestMood.SoSo : GuestMood.Sad;
        }

        // Makes everybody and looks for one way, so no memory is asked for while customers come.
        private void Open(double now)
        {
            _queue = new CustomerQueue(_layout.Anchors.QueueSpots.Count);
            _nextSpawnAt = now - _clock.GameDelta + _tuning.Value.FirstSpawn;
            while (_unused.Count < _tuning.Value.MaxCustomers) _unused.Push(new Customer());
            _pathfinder.TryFindPath(_layout.Anchors.Door, _layout.Anchors.CounterSpot, new List<Vector2>());
        }

        private void Spawn(double now)
        {
            CustomerTuning tuning = _tuning.Value;
            Vector2 alley = _layout.Anchors.AlleyPoint;
            Vector2 inwards = FloorMath.SafeNormalize(_layout.Anchors.Door - alley);
            Vector2 place = alley + FloorMath.Rotate(inwards, 90f) * Spread(_arrivals, tuning.SpawnSpread);

            Customer customer = _unused.Count > 0 ? _unused.Pop() : new Customer();
            customer.Begin(++_lastId, _looksSeed, place, FloorMath.ToDegrees(inwards));
            SpecialGuest guest = _guests?.Arrive(_lastId);
            if (guest != null) customer.Info.BecomeGuest(guest);
            customer.Wants = _arrivals.Range(1, tuning.MaxWants + 1);
            customer.State = CustomerState.Entering;
            customer.SetGoal(_layout.Anchors.Door, _pathfinder);
            _customers.Add(customer);
            _infos.Add(customer.Info);

            // The bigger shop is better known in the alley, and so is the better one.
            float gap = tuning.GapMin + _arrivals.Next01() * (tuning.GapMax - tuning.GapMin);
            _nextSpawnAt = now + gap / ((_size?.GuestFactor ?? 1f) * (_stars?.GuestFactor ?? 1f) * (_call?.GuestFactor ?? 1f))
                * (_clock.Phase == DayPhase.Night ? tuning.NightFactor : 1f);
        }

        private void Remove(int index)
        {
            Customer customer = _customers[index];
            _customers.RemoveAt(index);
            _infos.RemoveAt(index);
            _unused.Push(customer);
            _guests?.Left(customer.Info.Id);
            _eatIn?.Leave(customer.Info.Id);
            _baskets?.Return(customer.Info.Id);
            _qrPay?.Leave(customer.Info.Id);
            CustomerLeft?.Invoke(new CustomerLeftInfo(customer.Info.Id, customer.Tickets.Count > 0));
        }

        // Returns false when the customer is gone.
        private bool Update(Customer customer, double now)
        {
            CustomerTuning tuning = _tuning.Value;
            float turn = tuning.TurnRate * _clock.GameDelta;
            if (customer.IsLooking && !EndLook(customer, now) || TryLook(customer, now))
            {
                customer.Info.IsMoving = false;
                float towards = FloorMath.ToDegrees(customer.LookedAtPlace - customer.Info.Position);
                customer.Info.FacingDegrees = FloorMath.TurnTowards(customer.Info.FacingDegrees, towards, turn);
                return true;
            }

            bool isHere = true;
            Vector2 before = customer.Info.Position;
            if (customer.IsWalking)
            {
                if (customer.Walk(tuning.WalkSpeed * _clock.GameDelta)) isHere = Arrive(customer, now);
            }
            else
            {
                if (customer.State == CustomerState.Happy) customer.Walk(tuning.WalkSpeed * _clock.GameDelta);
                if (customer.State == CustomerState.Eating) Hop(customer, now);
                if (Deadline.IsReached(now, customer.StateEndsAt)) EndStanding(customer, now);
            }

            Animate(customer, customer.Info.Position != before && customer.State != CustomerState.Eating, now, turn);
            return isHere;
        }

        private void Animate(Customer customer, bool isMoving, double now, float turn)
        {
            CustomerInfo info = customer.Info;
            if (isMoving && !info.IsMoving) info.StepPhase = 0f;
            if (isMoving) info.StepPhase += _tuning.Value.StepsPerSecond * _clock.GameDelta;
            info.IsMoving = isMoving;

            float towards = customer.StandFacing;
            if (customer.State == CustomerState.AtStrollSpot)
            {
                // StateEndsAt is the moment of arriving here: this state has no end of its own.
                double turns = (now - customer.StateEndsAt) / LookAroundTime;
                towards += LookAroundDegrees * MathF.Sin((float)(turns - Math.Floor(turns)) * 2f * MathF.PI);
            }

            info.FacingDegrees = FloorMath.TurnTowards(info.FacingDegrees, towards, turn);
        }

        private bool Arrive(Customer customer, double now)
        {
            switch (customer.State)
            {
                case CustomerState.Entering:
                    CustomerEntered?.Invoke(customer.Info.Id);
                    if (!GoToBasket(customer) && !GoToStop(customer)) ChooseShelf(customer, now);
                    break;
                case CustomerState.ToBasket:
                    StandFor(customer, CustomerState.AtBasket, _baskets.TakeTime, now);
                    customer.StandFacing = FloorMath.ToDegrees(customer.Stack.Middle - customer.Info.Position);
                    break;
                case CustomerState.ToPaySpot:
                    StandFor(customer, CustomerState.AtPaySpot, _qrPay.PayTime, now);
                    customer.StandFacing = FloorMath.ToDegrees(customer.PaySpot.Middle - customer.Info.Position);
                    _qrPay.Scan(customer.Info.Id);
                    break;
                case CustomerState.ToStop:
                    StandFor(customer, CustomerState.AtStop, customer.Stop.Seconds, now);
                    customer.StandFacing = FloorMath.ToDegrees(customer.Stop.LookAt - customer.Info.Position);
                    _guests?.ReachedStop(customer.Info.Id);
                    break;
                case CustomerState.ToShelf:
                    customer.StandFacing = _shelves.All[customer.Shelf].PickFacingDegrees;
                    _guests?.MomentEnded(customer.Info.Id);
                    TakeUnit(customer, now);
                    break;
                case CustomerState.ToQueue:
                    customer.State = CustomerState.InQueue;
                    customer.HasStoodInQueue = true;
                    customer.StandFacing = FacingAt(_queue.PlaceOf(customer));
                    if (_queue.PlaceOf(customer) == 0) _guests?.StandsFirst(customer.Info.Id);
                    break;
                case CustomerState.Strolling:
                    StandFor(customer, CustomerState.AtStrollSpot, 0f, now);
                    break;
                case CustomerState.ToSeat:
                    StandFor(customer, CustomerState.Eating, _eatIn.EatTime, now);
                    string food = customer.Seat.FoodId;
                    customer.Info.Eat(food, _eatIn.IsInBowl(food), _eatIn.EatTime, now);
                    customer.StandFacing = customer.Seat.FacingDegrees;
                    _eatIn.SitDown(customer.Info.Id);
                    break;
                case CustomerState.ToDoor:
                    customer.State = CustomerState.ToAlley;
                    customer.SetGoal(_layout.Anchors.AlleyPoint, _pathfinder);
                    break;
                case CustomerState.ToAlley:
                    return false;
            }

            return true;
        }

        private void EndStanding(Customer customer, double now)
        {
            switch (customer.State)
            {
                case CustomerState.AtStop:
                    _guests?.MomentEnded(customer.Info.Id);
                    ChooseShelf(customer, now);
                    break;
                case CustomerState.AtBasket:
                    TakeBasket(customer);
                    if (!GoToStop(customer)) ChooseShelf(customer, now);
                    break;
                case CustomerState.AtPaySpot:
                    _qrPay.Pay(customer.Info.Id, customer.Tickets, customer.Info.Position);
                    BeHappy(customer, now);
                    break;
                case CustomerState.Picking:
                    _guests?.MomentEnded(customer.Info.Id);
                    if (TakesOneMore(customer)) TakeUnit(customer, now);
                    else if (customer.Wants <= 0) FinishBuying(customer, now);
                    else if (StaysAtTheShelf(customer)) TakeUnit(customer, now);
                    else ChooseShelf(customer, now);
                    break;
                case CustomerState.Shrugging:
                    _guests?.MomentEnded(customer.Info.Id);
                    customer.Info.SetAct(CustomerAct.None, now);
                    if (customer.Shrugs >= _tuning.Value.MaxShrugs) FinishBuying(customer, now);
                    else ChooseShelf(customer, now);
                    break;
                case CustomerState.Happy:
                    if (GoToSeat(customer, now)) break;

                    GoHome(customer, now);
                    break;
                case CustomerState.Eating:
                    customer.Info.Position = customer.Seat.Beside;
                    _eatIn.Finish(customer.Info.Id);
                    GoHome(customer, now);
                    break;
                case CustomerState.Waving:
                    GoHome(customer, now);
                    break;
            }
        }

        private void GoHome(Customer customer, double now)
        {
            customer.Info.SetAct(CustomerAct.None, now);
            GiveBasketBack(customer);
            customer.State = CustomerState.ToDoor;
            customer.SetGoal(_layout.Anchors.Door, _pathfinder);
        }

        // The guest has paid, at the counter or alone.
        private void BeHappy(Customer payer, double now)
        {
            StandFor(payer, CustomerState.Happy, _tuning.Value.HappyTime, now);
            payer.Info.SetAct(CustomerAct.Happy, now);
            GiveBasketBack(payer);
            _guests?.Paid(payer.Info.Id);
            VisitEnded?.Invoke(new VisitInfo(
                payer.Info.Id, true, payer.EmptyShelves.Count, (float)(now - payer.WaitsSince)));
        }

        // Guests with a name have something to say at the counter.
        private bool GoToPaySpot(Customer customer)
        {
            if (_qrPay == null || customer.Info.GuestId != null
                || !_qrPay.TryTake(
                    customer.Info.Id, customer.Tickets.Count, _queue.Count, customer.Info.Position, out PaySpot spot))
            {
                return false;
            }

            customer.PaySpot = spot;
            customer.IsPaySpotOff = false;
            customer.State = CustomerState.ToPaySpot;
            customer.SetGoal(spot.Beside, _pathfinder);
            return true;
        }

        // Funny guests carry a big thing: too big to sit down with it, or to take a basket too.
        private static bool HasFreeHands(Customer customer)
        {
            string guestId = customer.Info.GuestId;
            return guestId == null || guestId.StartsWith(RegularTopics.Prefix, StringComparison.Ordinal);
        }

        private bool GoToBasket(Customer customer)
        {
            if (_baskets == null || !HasFreeHands(customer)
                || !_baskets.TryKeep(customer.Info.Id, customer.Info.Position, out BasketStack stack)) return false;

            customer.Stack = stack;
            customer.IsStackOff = false;
            customer.State = CustomerState.ToBasket;
            customer.SetGoal(stack.Beside, _pathfinder);
            return true;
        }

        private void TakeBasket(Customer customer)
        {
            customer.Info.HasBasket = true;
            customer.Wants = Math.Min(customer.Wants + _baskets.Take(customer.Stack), RoomOf(customer));
        }

        private void GiveBasketBack(Customer customer)
        {
            customer.Info.HasBasket = false;
            _baskets?.Return(customer.Info.Id);
        }

        private bool GoToSeat(Customer customer, double now)
        {
            if (_eatIn == null || !HasFreeHands(customer)
                || !_eatIn.TryTake(customer.Info.Id, customer.Tickets, customer.Info.Position, out Seat seat)) return false;

            customer.Seat = seat;
            customer.IsSeatOff = false;
            customer.Info.SetAct(CustomerAct.None, now);
            customer.State = CustomerState.ToSeat;
            customer.SetGoal(seat.Beside, _pathfinder);
            return true;
        }

        // Onto the stool, and down again before the time is over.
        private void Hop(Customer customer, double now)
        {
            double left = customer.StateEndsAt - now;
            double sat = _eatIn.EatTime - left;
            float share = Math.Clamp((float)(Math.Min(left, sat) / HopTime), 0f, 1f);
            customer.Info.Position = Vector2.Lerp(customer.Seat.Beside, customer.Seat.Middle, share);
        }

        // Returns false when there is nothing to stop for.
        private bool GoToStop(Customer customer)
        {
            GuestStop stop = default;
            if (_guests == null || !_guests.TryGetStop(customer.Info.Id, out stop)) return false;

            customer.Stop = stop;
            customer.State = CustomerState.ToStop;
            customer.SetGoal(stop.Place, _pathfinder);
            return true;
        }

        // Goods of this time of the day: a guest who has enough fills the hands here, but goes nowhere else for it.
        // A cold shelf adds one unit at most in a visit.
        private bool TakesOneMore(Customer customer)
        {
            ShelfInfo shelf = _shelves.All[customer.Shelf];
            if (customer.Wants > 0 || !HasRoom(customer) || shelf.OnShelf == 0) return false;
            if (IsBusy(customer.Shelf) || IsCraved(customer.Shelf)) return true;
            if (_kinds == null || customer.WasTempted) return false;

            float chance = _kinds.MoreChanceOf(shelf.GoodId);
            if (chance <= 0f) return false;

            customer.WasTempted = true;
            return _random.Next01() < chance;
        }

        private bool HasRoom(Customer customer) => customer.Tickets.Count < RoomOf(customer);

        private int RoomOf(Customer customer) => customer.Info.HasBasket ? _baskets.Room : _tuning.Value.MaxWants;

        // The jars stand at the counter, but they hold what is on the shelf.
        private void TakeFromTheJar(Customer customer, double now)
        {
            if (_kinds == null || customer.HasPassedTheJar || !HasRoom(customer)) return;

            customer.HasPassedTheJar = true;
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                ShelfInfo shelf = _shelves.All[i];
                float chance = _kinds.CounterChanceOf(shelf.GoodId);
                if (chance <= 0f || shelf.OnShelf == 0 || _random.Next01() >= chance) continue;
                if (!_shelves.TryTake(shelf.Id, out Ticket ticket)) continue;

                customer.Tickets.Add(ticket);
                customer.Info.AddToHand(ticket, now);
                return;
            }
        }

        private bool StaysAtTheShelf(Customer customer) =>
            _shelves.All[customer.Shelf].OnShelf > 0 && _random.Next01() < _tuning.Value.StayChance;

        // Every shelf that was not empty in this visit has the same chance, also the one in front.
        private void ChooseShelf(Customer customer, double now)
        {
            int left = _shelves.All.Count - customer.EmptyShelves.Count;
            if (left <= 0)
            {
                FinishBuying(customer, now);
                return;
            }

            customer.Shelf = PickShelf(customer, left);

            ShelfInfo shelf = _shelves.All[customer.Shelf];
            Vector2 alongTheShelf = FloorMath.Rotate(new Vector2(0f, 1f), shelf.PickFacingDegrees + 90f);
            customer.State = CustomerState.ToShelf;
            customer.SetGoal(shelf.PickSpot + alongTheShelf * Spread(_random, _tuning.Value.PickSpread), _pathfinder);
        }

        // Goods that are wanted at this time of the day pull more. On a plain day every shelf has the same chance.
        private int PickShelf(Customer customer, int left)
        {
            float sum = 0f;
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                if (!customer.EmptyShelves.Contains(i)) sum += PullOf(i);
            }

            float pick = sum > left ? _random.Next01() * sum : _random.Range(0, left);
            int last = customer.Shelf;
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                if (customer.EmptyShelves.Contains(i)) continue;

                last = i;
                pick -= PullOf(i);
                if (pick < 0f) break;
            }

            return last;
        }

        private float PullOf(int shelf) =>
            (IsCraved(shelf) ? _craze.Pull : IsBusy(shelf) ? _tuning.Value.BusyWeight : 1f)
            * (_kinds == null ? 1f : _kinds.PullOf(_shelves.All[shelf].GoodId));

        private bool IsCraved(int shelf) => _craze != null && _craze.Is(_shelves.All[shelf].GoodId);

        private bool IsBusy(int shelf) =>
            _catalog.TryGetGood(_shelves.All[shelf].GoodId, out GoodDef good) && good.BusyTime.Is(_clock.Phase);

        private void TakeUnit(Customer customer, double now)
        {
            string shelfId = _shelves.All[customer.Shelf].Id;
            if (_shelves.TryTake(shelfId, out Ticket ticket))
            {
                customer.Wants--;
                customer.Tickets.Add(ticket);
                customer.Info.AddToHand(ticket, now);
                if (customer.Tickets.Count == 1) _guests?.TookFirstUnit(customer.Info.Id, ticket.GoodId);
                StandFor(customer, CustomerState.Picking, _tuning.Value.PickTime, now);
                return;
            }

            customer.Shrugs++;
            customer.EmptyShelves.Add(customer.Shelf);
            StandFor(customer, CustomerState.Shrugging, _tuning.Value.ShrugTime, now);
            customer.Info.SetAct(CustomerAct.Shrug, now);
            _guests?.FoundEmptyShelf(customer.Info.Id);
            Shrugged?.Invoke(new ShrugInfo(customer.Info.Id, shelfId));
        }

        private void FinishBuying(Customer customer, double now)
        {
            if (customer.Tickets.Count == 0)
            {
                GiveBasketBack(customer);
                StandFor(customer, CustomerState.Waving, _tuning.Value.WaveTime, now);
                customer.Info.SetAct(CustomerAct.Wave, now);
                VisitEnded?.Invoke(new VisitInfo(customer.Info.Id, false, customer.EmptyShelves.Count, 0f));
                return;
            }

            customer.WaitsSince = now;
            if (GoToPaySpot(customer)) return;

            TakeFromTheJar(customer, now);
            JoinQueue(customer);
        }

        private void JoinQueue(Customer customer)
        {
            if (_queue.Join(customer))
            {
                GoToPlace(customer, _queue.Count - 1);
            }
            else
            {
                customer.State = CustomerState.Strolling;
                bool hasCell = _decor.TryPickCell(_random, _tuning.Value.HeartRadius, out Vector2 place);
                customer.SetGoal(hasCell ? place : customer.Info.Position, _pathfinder);
            }
        }

        private void GoToPlace(Customer customer, int place)
        {
            customer.State = CustomerState.ToQueue;
            customer.SetGoal(_layout.Anchors.QueueSpots[place], _pathfinder);
        }

        // The first one looks at the shopkeeper, the others at the place in front.
        private float FacingAt(int place)
        {
            IReadOnlyList<Vector2> spots = _layout.Anchors.QueueSpots;
            Vector2 ahead = place > 0 ? spots[place - 1] : _layout.Anchors.CounterSpot;
            return FloorMath.ToDegrees(ahead - spots[place]);
        }

        // Out of the line of the queue, away from the counter.
        private Vector2 PlaceBeside(Vector2 place)
        {
            Vector2 away = FloorMath.SafeNormalize(place - _layout.Anchors.CounterSpot);
            Vector2 beside = place + away * _tuning.Value.StepAside;
            return _layout.IsOpen(_layout.WorldToCell(beside)) ? beside : place;
        }

        // Only someone who walks notices a new piece, and pays one of its hearts at once.
        private bool TryLook(Customer customer, double now)
        {
            if (!customer.IsWalking || customer.HeartsGiven >= _tuning.Value.HeartsPerVisit) return false;

            // Moving up is part of waiting: a stop here would hold the whole queue.
            if (customer.State == CustomerState.ToQueue && customer.HasStoodInQueue) return false;

            Vector2 place = customer.Info.Position;
            if (!_decor.TryFindNew(
                    place, _tuning.Value.HeartRadius, customer.LookedAtId, out int pieceId, out Vector2 middle))
            {
                return false;
            }

            _hearts.SpendHeart(pieceId);
            customer.HeartsGiven++;
            customer.IsLooking = true;
            customer.IsLookOff = false;
            customer.LookedAtId = pieceId;
            customer.LookedAtPlace = middle;
            customer.LookEndsAt = now + _tuning.Value.HeartTime;
            return true;
        }

        // Returns true when the customer goes on.
        private bool EndLook(Customer customer, double now)
        {
            if (customer.IsLookOff)
            {
                customer.IsLooking = false;
                return true;
            }

            if (!Deadline.IsReached(now, customer.LookEndsAt)) return false;

            customer.IsLooking = false;
            customer.Info.HeartShownAt = now;
            HeartShown?.Invoke(new HeartInfo(customer.Info.Id, customer.LookedAtId));
            return true;
        }

        private void StopLookingAt(int pieceId)
        {
            foreach (Customer customer in _customers)
            {
                if (customer.LookedAtId == pieceId) customer.IsLookOff = true;
                if (customer.Stop.PlacedDecorId == pieceId) customer.IsStopOff = true;
                if (customer.Seat.PieceId == pieceId) customer.IsSeatOff = true;
                if (customer.Stack.PieceId == pieceId) customer.IsStackOff = true;
                if (customer.PaySpot.PieceId == pieceId) customer.IsPaySpotOff = true;
            }
        }

        private void FindWaysAgain()
        {
            foreach (Customer customer in _customers)
            {
                bool hasStop = customer.State == CustomerState.ToStop || customer.State == CustomerState.AtStop;
                if (hasStop && customer.IsStopOff)
                {
                    _guests?.LostStop(customer.Info.Id);
                    ChooseShelf(customer, _clock.GameTime);
                }
                else if (customer.IsStackOff
                    && (customer.State == CustomerState.ToBasket || customer.State == CustomerState.AtBasket))
                {
                    _baskets.Return(customer.Info.Id);
                    if (!GoToStop(customer)) ChooseShelf(customer, _clock.GameTime);
                }
                else if (customer.IsPaySpotOff
                    && (customer.State == CustomerState.ToPaySpot || customer.State == CustomerState.AtPaySpot))
                {
                    _qrPay.Leave(customer.Info.Id);
                    JoinQueue(customer);
                }
                else if (customer.State == CustomerState.ToSeat || customer.State == CustomerState.Eating)
                {
                    LookAtTheSeat(customer);
                }
                else if (customer.IsWalking) customer.SetGoal(customer.Goal, _pathfinder);
            }
        }

        // The player may have moved the stool, or put something where the guest gets up.
        private void LookAtTheSeat(Customer customer)
        {
            Cell beside = _layout.WorldToCell(customer.Seat.Beside);
            if (!customer.IsSeatOff && _layout.IsOpen(beside) && !_layout.HasStandingDecor(beside))
            {
                if (customer.IsWalking) customer.SetGoal(customer.Goal, _pathfinder);
                return;
            }

            if (customer.State == CustomerState.Eating) customer.Info.Position = customer.Seat.Beside;
            _eatIn.Leave(customer.Info.Id);
            GoHome(customer, _clock.GameTime);
        }

        private static void StandFor(Customer customer, CustomerState state, float seconds, double now)
        {
            customer.State = state;
            customer.StateEndsAt = now + seconds;
        }

        private static float Spread(IRandom random, float most) => (random.Next01() * 2f - 1f) * most;
    }
}
