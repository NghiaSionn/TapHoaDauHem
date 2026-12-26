using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Now and then a guest who paid drops something on the way out. The shopkeeper sweeps it by walking past, a bin
    /// close by takes it at once, and it costs nothing but a few tips. Nothing of it is saved. Rules:
    /// design/gdd/litter.md. Main thread only. A frame allocates nothing.
    /// </summary>
    /// <example><code>
    /// litter.Tick(); // each frame, after the customers
    /// foreach (LitterPiece piece in litter.Pieces) Draw(piece);
    /// </code></example>
    public sealed class Litter
    {
        // After paying, the guest walks a little first. Seconds.
        private const float EarliestDrop = 0.8f;
        private const float LatestDrop = 3f;

        // Seconds.
        private const float FallTime = 0.5f;
        private const float SweepTime = 0.35f;

        // Beside the feet. Metres.
        private const float Jitter = 0.25f;

        private const int MostHands = 8;

        private readonly ICustomersRead _customers;
        private readonly IShopLayoutRead _layout;
        private readonly IShopkeeper _shopkeeper;
        private readonly IShopLevel _level;
        private readonly IGameClock _clock;
        private readonly IRandom _random;
        private readonly ITuned<LitterTuning> _tuning;
        private readonly DecorNearby _decor;
        private readonly LitterPiece[] _pieces = new LitterPiece[LitterTuning.MaxCount];

        // Who drops something soon. ID 0 is a free place.
        private readonly int[] _hands = new int[MostHands];
        private readonly double[] _dropsAt = new double[MostHands];
        private int _dropped;

        /// <summary>Listens to the counter from now on.</summary>
        /// <param name="random">Of its own, so it changes nothing for the customers.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public Litter(
            ICheckout checkout, ICustomersRead customers, IShopLayoutRead layout, IItemCatalog catalog,
            IDecorSession decorSession, IShopkeeper shopkeeper, IShopLevel level, IGameClock clock, IRandom random,
            ITuned<LitterTuning> tuning)
        {
            if (checkout == null) throw new ArgumentNullException(nameof(checkout));
            if (decorSession == null) throw new ArgumentNullException(nameof(decorSession));
            _customers = customers ?? throw new ArgumentNullException(nameof(customers));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _shopkeeper = shopkeeper ?? throw new ArgumentNullException(nameof(shopkeeper));
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _decor = new DecorNearby(layout, catalog ?? throw new ArgumentNullException(nameof(catalog)));
            for (int i = 0; i < _pieces.Length; i++) _pieces[i] = new LitterPiece();
            checkout.Paid += OnPaid;
            decorSession.Exited += ClearUnderDecor;
        }

        /// <summary>A guest let something go. The piece says whether it falls or goes into a bin.</summary>
        public event Action<LitterPiece> Dropped;

        /// <summary>Somebody swept a piece away.</summary>
        public event Action<LitterPiece> Swept;

        /// <summary>Every piece, also those that are not there now. Always the same objects.</summary>
        public IReadOnlyList<LitterPiece> Pieces => _pieces;

        /// <summary>How many pieces make the floor dirty now.</summary>
        public int Count
        {
            get
            {
                int count = 0;
                foreach (LitterPiece piece in _pieces)
                {
                    if (piece.State == LitterState.Falling || piece.State == LitterState.Lying) count++;
                }

                return count;
            }
        }

        /// <summary>What is left of the chance for a tip on this floor, 0 to 1.</summary>
        /// <example><code>float chance = ChanceAt(points) * litter.TipFactor;</code></example>
        public float TipFactor => Math.Max(0f, 1f - _tuning.Value.TipCut * Count);

        /// <summary>Call it once in each frame, after the customers.</summary>
        /// <example><code>litter.Tick();</code></example>
        public void Tick()
        {
            if (_clock.IsPaused) return;

            double now = _clock.GameTime;
            for (int i = 0; i < _hands.Length; i++)
            {
                if (_hands[i] != 0 && Deadline.IsReached(now, _dropsAt[i])) LetGo(i);
            }

            foreach (LitterPiece piece in _pieces) Move(piece, now);
        }

        /// <summary>Sweeps a piece that lies there. Anything else changes nothing.</summary>
        /// <example><code>litter.Sweep(piece);</code></example>
        public void Sweep(LitterPiece piece)
        {
            if (piece == null || piece.State != LitterState.Lying) return;

            piece.State = LitterState.Swept;
            piece.Motion = new TimedMotion(_clock.GameTime, SweepTime);
            Swept?.Invoke(piece);
        }

        private void OnPaid(PaidInfo paid)
        {
            // Drawn each time, so a level or a full floor does not change what comes later.
            bool isCareless = _random.Next01() < _tuning.Value.Chance;
            if (!isCareless || _level.Level < _level.LitterLevel) return;

            int place = Array.IndexOf(_hands, 0);
            if (place < 0) return;

            _hands[place] = paid.CustomerId;
            _dropsAt[place] = _clock.GameTime + EarliestDrop + _random.Next01() * (LatestDrop - EarliestDrop);
        }

        private void LetGo(int hand)
        {
            CustomerInfo guest = Find(_hands[hand]);

            // Whoever stops to look at something waits with it.
            if (guest != null && !guest.IsMoving) return;

            _hands[hand] = 0;
            if (guest == null || !IsFloor(guest.Position)) return;

            Vector2 place = guest.Position;
            LitterState state = TryFindBin(ref place) ? LitterState.ToBin : LitterState.Falling;
            LitterPiece piece = FindUnused();
            if (piece == null || state == LitterState.Falling && Count >= _tuning.Value.Max) return;

            piece.Kind = _dropped++;
            piece.From = guest.Position;
            piece.Place = state == LitterState.ToBin ? place : Beside(place);
            piece.Turn = _random.Next01() * 360f;
            piece.Motion = new TimedMotion(_clock.GameTime, FallTime);
            piece.State = state;
            Dropped?.Invoke(piece);
        }

        private void Move(LitterPiece piece, double now)
        {
            switch (piece.State)
            {
                case LitterState.Falling:
                    if (piece.Motion.IsDone(now)) piece.State = LitterState.Lying;
                    break;
                case LitterState.Lying:
                    if (Vector2.Distance(_shopkeeper.Position, piece.Place) <= _tuning.Value.SweepRadius) Sweep(piece);
                    break;
                case LitterState.ToBin:
                case LitterState.Swept:
                    if (piece.Motion.IsDone(now)) piece.State = LitterState.None;
                    break;
            }
        }

        // The nearest one. No foreach: over an interface it allocates.
        private bool TryFindBin(ref Vector2 place)
        {
            float best = _tuning.Value.BinRadius;
            bool isFound = false;
            Vector2 from = place;
            IReadOnlyList<PlacedDecor> placed = _layout.Placed;
            for (int i = 0; i < placed.Count; i++)
            {
                if (!IsBin(placed[i].DecorId)) continue;

                Vector2 middle = _decor.MiddleOf(placed[i]);
                float distance = Vector2.Distance(from, middle);
                if (distance > best) continue;

                best = distance;
                place = middle;
                isFound = true;
            }

            return isFound;
        }

        private bool IsBin(string decorId)
        {
            IReadOnlyList<string> bins = _tuning.Value.Bins;
            for (int i = 0; i < bins.Count; i++)
            {
                if (bins[i] == decorId) return true;
            }

            return false;
        }

        private Vector2 Beside(Vector2 place)
        {
            Vector2 beside = place + new Vector2(_random.Next01() - 0.5f, _random.Next01() - 0.5f) * (2f * Jitter);
            return IsFloor(beside) ? beside : place;
        }

        private bool IsFloor(Vector2 place)
        {
            Cell cell = _layout.WorldToCell(place);
            return _layout.IsOpen(cell) && _layout.KindAt(cell) != CellKind.Alley && !_layout.HasStandingDecor(cell);
        }

        // The player put something where a piece lies.
        private void ClearUnderDecor()
        {
            foreach (LitterPiece piece in _pieces)
            {
                bool isOnFloor = piece.State == LitterState.Falling || piece.State == LitterState.Lying;
                if (isOnFloor && !IsFloor(piece.Place)) piece.State = LitterState.None;
            }
        }

        private LitterPiece FindUnused()
        {
            foreach (LitterPiece piece in _pieces)
            {
                if (piece.State == LitterState.None) return piece;
            }

            return null;
        }

        private CustomerInfo Find(int id)
        {
            IReadOnlyList<CustomerInfo> all = _customers.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Id == id) return all[i];
            }

            return null;
        }
    }
}
