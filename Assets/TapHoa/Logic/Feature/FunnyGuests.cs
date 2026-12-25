using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>The trick that a funny guest does now or did last, to read. Main thread only.</summary>
    /// <example><code>if (tricks.CustomerId == customer.Id) Draw(tricks.Trick, now - tricks.StartedAt);</code></example>
    public interface ITrickRead
    {
        /// <summary>Who does it. 0 for nobody.</summary>
        int CustomerId { get; }

        /// <summary>What it is.</summary>
        Trick Trick { get; }

        /// <summary>Game time when it began.</summary>
        double StartedAt { get; }

        /// <summary>Game time when it was broken off, or infinity.</summary>
        double StoppedAt { get; }

        /// <summary>How long it takes.</summary>
        float Seconds { get; }

        /// <summary>Raised when a guest begins the trick at the door, with the customer. Not at the counter.</summary>
        event Action<int> TrickShown;
    }

    /// <summary>
    /// The funny guests: who comes when, the trick at the door and at the counter, and what they say. They buy like
    /// everybody else: <see cref="Customers"/> does that. Also their part of the save file. Rules:
    /// design/gdd/funny-customers.md, ADR-0004. Main thread only.
    /// </summary>
    /// <example><code>funnyGuests.Tick(); // once per frame, after Checkout</code></example>
    public sealed class FunnyGuests : IGuestKind, ILaterSaveSection, ITrickRead
    {
        private const int Version = 1;
        private const int NoLine = -1;

        // The first trick at the counter begins this long after coming there. Seconds.
        private const float FirstTrickAtCounter = 1f;

        private readonly IReadOnlyList<FunnyGuest> _guests;
        private readonly GuestTurns _turns;
        private readonly SpeechBubble _bubble;
        private readonly IShopLayoutRead _layout;
        private readonly IGameClock _clock;
        private readonly ITuned<FunnyTuning> _tuning;
        private readonly ITuned<RegularTuning> _speechTuning;
        private readonly IJson _json;
        private readonly ILog _log;

        // The one who is here now. Null for nobody.
        private FunnyGuest _guest;
        private int _visit;
        private int _line = NoLine;
        private double _nextTrickAt = double.PositiveInfinity;

        /// <summary>Creates the system. It has no numbers until the save file is loaded.</summary>
        /// <param name="guests">The first one is the first of a new shop.</param>
        /// <param name="random">Shared with the other guests, and not with ordinary customers.</param>
        /// <param name="speechTuning">For how long a line stays.</param>
        public FunnyGuests(
            IReadOnlyList<FunnyGuest> guests, SpeechBubble bubble, IShopLayoutRead layout, IGameClock clock, IRandom random,
            ITuned<FunnyTuning> tuning, ITuned<RegularTuning> speechTuning, IJson json, ILog log)
        {
            _guests = guests ?? throw new ArgumentNullException(nameof(guests));
            var people = new List<SpecialGuest>(guests.Count);
            foreach (FunnyGuest guest in guests) people.Add(guest.Guest);
            _turns = new GuestTurns(people, random);
            _bubble = bubble ?? throw new ArgumentNullException(nameof(bubble));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _speechTuning = speechTuning ?? throw new ArgumentNullException(nameof(speechTuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <inheritdoc/>
        public event Action<int> TrickShown;

        /// <inheritdoc/>
        public string Key => "funny";

        /// <inheritdoc/>
        public int LoadOrder => 85;

        /// <summary>True: an old copy only makes somebody come again sooner.</summary>
        public bool CanRestoreFromBackup => true;

        /// <summary>Customers until the next one, that one included.</summary>
        public int Wait => _turns.Wait;

        /// <inheritdoc/>
        public bool IsDue => _turns.IsDue;

        /// <inheritdoc/>
        public int CustomerId { get; private set; }

        /// <inheritdoc/>
        public Trick Trick => _guest?.Trick ?? default;

        /// <inheritdoc/>
        public double StartedAt { get; private set; } = double.NegativeInfinity;

        /// <inheritdoc/>
        public double StoppedAt { get; private set; } = double.PositiveInfinity;

        /// <inheritdoc/>
        public float Seconds => _tuning.Value.TrickTime;

        /// <summary>Returns how often a guest came through the door.</summary>
        /// <example><code>bool isNew = funnyGuests.VisitsOf("fun_chicken") == 0;</code></example>
        public int VisitsOf(string guestId) => _turns.VisitsOf(guestId);

        /// <summary>Begins the tricks at the counter and lets a waiting line come up. Call it once per frame.</summary>
        public void Tick()
        {
            if (_guest == null) return;

            double now = _clock.GameTime;
            if (Deadline.IsReached(now, _nextTrickAt))
            {
                BeginTrick();
                _nextTrickAt += _tuning.Value.TrickRepeat;
            }

            if (_line == NoLine || _bubble.IsShown) return;

            var info = new SaidInfo(CustomerId, _guest.Guest.Id, _guest.Guest.Id, _line);
            if (_bubble.TrySay(info, _guest.Lines[_line], _speechTuning.Value.BubbleTime)) _line = NoLine;
        }

        /// <inheritdoc/>
        public void CountDown() => _turns.CountDown();

        /// <inheritdoc/>
        public SpecialGuest Come(int customerId)
        {
            SpecialGuest guest = _turns.Next(_tuning.Value.GapMin, _tuning.Value.GapMax);
            for (int i = 0; i < _guests.Count; i++)
            {
                if (ReferenceEquals(_guests[i].Guest, guest)) _guest = _guests[i];
            }

            CustomerId = customerId;
            StartedAt = double.NegativeInfinity;
            StoppedAt = _nextTrickAt = double.PositiveInfinity;
            _line = NoLine;
            return guest;
        }

        /// <inheritdoc/>
        public bool TryGetStop(int customerId, out GuestStop stop)
        {
            _visit = _turns.AddVisit(_guest.Guest.Id);
            Vector2 door = _layout.Anchors.Door;
            Vector2 inwards = FloorMath.SafeNormalize(door - _layout.Anchors.AlleyPoint);
            Vector2 stage = door + inwards * _tuning.Value.StageDepth;
            if (!_layout.KindAt(_layout.WorldToCell(stage)).IsWalkable()) stage = door;

            // Towards the camera, so the player sees the face.
            stop = new GuestStop(stage, stage - Vector2.UnitY, _tuning.Value.TrickTime, 0);
            return true;
        }

        /// <inheritdoc/>
        public void ReachedStop(int customerId)
        {
            BeginTrick();
            Want(FunnyMoment.Arriving);
            TrickShown?.Invoke(customerId);
        }

        /// <summary>Nothing: the stop is no piece of decor, so it stays.</summary>
        public void LostStop(int customerId)
        {
        }

        /// <summary>Nothing: a funny guest does not talk about goods.</summary>
        public void TookFirstUnit(int customerId, string goodId)
        {
        }

        /// <summary>Nothing: a funny guest does not talk about shelves.</summary>
        public void FoundEmptyShelf(int customerId)
        {
        }

        /// <inheritdoc/>
        public void StandsFirst(int customerId)
        {
            // Again after decorating, when everybody finds the way once more.
            if (!double.IsPositiveInfinity(_nextTrickAt)) return;

            _nextTrickAt = _clock.GameTime + FirstTrickAtCounter;
            Want(FunnyMoment.Waiting);
        }

        /// <inheritdoc/>
        public void Paid(int customerId)
        {
            _nextTrickAt = double.PositiveInfinity;
            StoppedAt = _clock.GameTime;
            _bubble.Hush(customerId);
            Want(FunnyMoment.Leaving);
        }

        /// <inheritdoc/>
        public void MomentEnded(int customerId)
        {
            if (_line == FunnyGuest.LineIndex(_visit, FunnyMoment.Arriving)) _line = NoLine;
        }

        /// <inheritdoc/>
        public void Left(int customerId)
        {
            _bubble.Hush(customerId);
            _guest = null;
            CustomerId = 0;
            _line = NoLine;
            _nextTrickAt = double.PositiveInfinity;
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(
            new FunnySaveData { v = Version, wait = _turns.Wait, last = _turns.LastId, people = _turns.Capture() });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out FunnySaveData data) || data.v != Version) return false;

            _turns.Restore(
                data.wait, _tuning.Value.GapMax, data.last, data.people, id => _log.Warning($"FunnyGuests: dropped {id}"));
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame() => _turns.Reset(_tuning.Value.FirstFunny);

        /// <summary>As in a new shop: nothing here is worth money.</summary>
        public void SetDamaged() => SetNewGame();

        private void BeginTrick()
        {
            StartedAt = _clock.GameTime;
            StoppedAt = double.PositiveInfinity;
        }

        private void Want(FunnyMoment moment) => _line = FunnyGuest.LineIndex(_visit, moment);

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class FunnySaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public int wait;
            public string last;
            public VisitData[] people;
        }
    }
}
