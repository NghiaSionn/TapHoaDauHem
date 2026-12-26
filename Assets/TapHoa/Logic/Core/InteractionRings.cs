using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Finds out in which spots the shopkeeper stands and since when. It owns no game rule of a spot: the counter, the
    /// computer and the boxes listen to it. Rules: design/gdd/interaction-ring.md; ADR-0008, section 3. Main thread
    /// only. Allocates nothing after construction.
    /// </summary>
    /// <example><code>
    /// var rings = new InteractionRings(spots, shopkeeper, clock, saves, tuning, log);
    /// rings.Tick(realTime.RealDelta); // once per frame, after the shopkeeper
    /// </code></example>
    public sealed class InteractionRings : IInteractionRings
    {
        // One long frame must not count as standing still for long.
        private const float MaxDelta = 0.1f;

        // A full disc leaves the edge of the ring free: design/gdd/interaction-ring.md, fill_disc.
        private const float FullDiscShare = 0.92f;

        private readonly SpotDef[] _defs;
        private readonly Spot[] _spots;
        private readonly IShopkeeper _shopkeeper;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly ITuned<InteractionTuning> _tuning;
        private readonly ILog _log;

        // Nearest first. The two lists always hold the same spots.
        private readonly List<Spot> _inside;
        private readonly List<string> _insideIds;

        // The spots that the events of the current step are about.
        private readonly List<Spot> _changed;

        // The clock stopped since the last Tick. It may already run again.
        private bool _hasNewLock;

        // The next Tick without a lock is the first one: after loading or after a stop.
        private bool _isBackFromLock = true;

        /// <summary>Copies the spots. No event comes before the game is loaded.</summary>
        /// <exception cref="ArgumentException">A spot has no ID, or two have the same one.</exception>
        public InteractionRings(
            IReadOnlyList<SpotDef> spots, IShopkeeper shopkeeper, IGameClock clock, ISaveService saves,
            ITuned<InteractionTuning> tuning, ILog log)
        {
            if (spots == null) throw new ArgumentNullException(nameof(spots));
            _shopkeeper = shopkeeper ?? throw new ArgumentNullException(nameof(shopkeeper));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _log = log ?? throw new ArgumentNullException(nameof(log));

            _defs = new SpotDef[spots.Count];
            _spots = new Spot[spots.Count];
            _inside = new List<Spot>(spots.Count);
            _insideIds = new List<string>(spots.Count);
            _changed = new List<Spot>(spots.Count);
            for (int i = 0; i < _spots.Length; i++)
            {
                SpotDef def = spots[i];
                if (string.IsNullOrWhiteSpace(def.Id)) throw new ArgumentException("A spot has no ID", nameof(spots));
                if (Find(def.Id) != null) throw new ArgumentException($"Two spots are {def.Id}", nameof(spots));

                _defs[i] = def;
                _spots[i] = new Spot(def);
            }

            _clock.PauseChanged += OnPauseChanged;
        }

        /// <inheritdoc/>
        public event Action<SpotEvent> Entered;

        /// <inheritdoc/>
        public event Action<SpotEvent> Activated;

        /// <inheritdoc/>
        public event Action<SpotEvent> Exited;

        /// <inheritdoc/>
        public IReadOnlyList<SpotDef> Spots => _defs;

        /// <inheritdoc/>
        public IReadOnlyList<string> InsideSpots => _insideIds;

        /// <inheritdoc/>
        public bool IsLocked => !_saves.IsLoaded || _clock.IsPaused;

        /// <summary>
        /// Puts a spot somewhere else, or nowhere with null. For the shelves of the player, before the game is loaded.
        /// </summary>
        /// <example><code>rings.Place("spot_shelf_extra_1", shelf.StockSpot);</code></example>
        public void Place(string spotId, Vector2? center)
        {
            for (int i = 0; i < _spots.Length; i++)
            {
                if (_defs[i].Id != spotId) continue;

                _defs[i] = new SpotDef(spotId, _defs[i].Kind, center ?? new Vector2(float.MaxValue / 4f, 0f));
                _spots[i].Def = _defs[i];
                return;
            }

            _log.Error($"InteractionRings: there is no spot {spotId} to place");
        }

        /// <inheritdoc/>
        public bool IsActivated(string spotId) => FindOrLog(spotId)?.IsActivated ?? false;

        /// <inheritdoc/>
        public float Radius(string spotId)
        {
            Spot spot = FindOrLog(spotId);
            return spot == null ? 0f : _tuning.Value.Radius(spot.Def.Kind);
        }

        /// <inheritdoc/>
        public float DiscDiameter(string spotId)
        {
            Spot spot = FindOrLog(spotId);
            return spot == null ? 0f : 2f * _tuning.Value.Radius(spot.Def.Kind) * FullDiscShare * spot.Progress;
        }

        /// <inheritdoc/>
        public void SetProgress(string spotId, float value)
        {
            Spot spot = FindOrLog(spotId);

            // Written like this, NaN becomes 0.
            if (spot != null) spot.Progress = value > 0f ? Math.Min(value, 1f) : 0f;
        }

        /// <summary>Looks where the shopkeeper is and raises the events. Call it once per frame.</summary>
        /// <param name="realDelta">Seconds since the previous frame. More than 0.1 counts as 0.1.</param>
        /// <example><code>_rings.Tick(_realTime.RealDelta);</code></example>
        public void Tick(float realDelta)
        {
            if (_hasNewLock)
            {
                _hasNewLock = false;
                LeaveForLock();
            }

            if (IsLocked) return;

            bool isBackFromLock = _isBackFromLock;
            _isBackFromLock = false;
            InteractionTuning tuning = _tuning.Value;
            foreach (Spot spot in _spots)
            {
                spot.Distance = Vector2.Distance(_shopkeeper.Position, spot.Def.Center);
                spot.Priority = spot.Distance / tuning.Radius(spot.Def.Kind);
            }

            // A listener may stop the clock. The rest of the step then waits until the clock runs again.
            Leave(tuning);
            if (_hasNewLock) return;

            Enter(tuning, isBackFromLock);
            if (_hasNewLock) return;

            CountStill(tuning, Math.Clamp(realDelta, 0f, MaxDelta));
        }

        // A stop that ends before the next Tick still counts: ADR-0008, section 3, step 1. A second reason to stop finds
        // nobody inside, and the spots of the first one stay remembered.
        private void LeaveForLock()
        {
            _isBackFromLock = true;
            _changed.Clear();
            foreach (Spot spot in _inside)
            {
                spot.IsRemembered = true;
                spot.Leave();
                _changed.Add(spot);
            }

            SortInside();
            RaiseExited(causedByLock: true);
        }

        private void Leave(InteractionTuning tuning)
        {
            _changed.Clear();
            foreach (Spot spot in _inside)
            {
                if (IsWithin(spot, tuning)) continue;

                spot.Leave();
                _changed.Add(spot);
            }

            // Also when nobody left: the shopkeeper may be nearer to another spot now.
            SortInside();
            RaiseExited(causedByLock: false);
        }

        private void Enter(InteractionTuning tuning, bool isBackFromLock)
        {
            foreach (Spot spot in _spots)
            {
                if (!spot.IsInside && IsWithin(spot, tuning))
                {
                    // Coming back to a panel that the player closed must not open it again.
                    spot.Enter(isActivated: isBackFromLock || tuning.StillTime(spot.Def.Kind) <= 0f);
                }

                spot.IsRemembered = false;
            }

            SortInside();
            _changed.Clear();
            foreach (Spot spot in _inside)
            {
                if (!spot.IsNew) continue;

                spot.IsNew = false;
                _changed.Add(spot);
            }

            foreach (Spot spot in _changed)
            {
                Entered?.Invoke(spot.ToEvent(isBackFromLock));

                // Everyone who hears Exited must have heard Entered, but nothing starts to work after a stop.
                bool isStarting = !_hasNewLock && tuning.StillTime(spot.Def.Kind) <= 0f;
                if (isStarting) Activated?.Invoke(spot.ToEvent(isBackFromLock));
            }
        }

        private void CountStill(InteractionTuning tuning, float delta)
        {
            _changed.Clear();
            foreach (Spot spot in _inside)
            {
                if (spot.IsActivated) continue;

                spot.StillTime = _shopkeeper.IsMoving ? 0 : spot.StillTime + delta;
                if (_shopkeeper.IsMoving || !Deadline.IsReached(spot.StillTime, tuning.StillTime(spot.Def.Kind))) continue;

                spot.IsActivated = true;
                _changed.Add(spot);
            }

            foreach (Spot spot in _changed) Activated?.Invoke(spot.ToEvent(causedByLock: false));
        }

        private void RaiseExited(bool causedByLock)
        {
            foreach (Spot spot in _changed) Exited?.Invoke(spot.ToEvent(causedByLock));
        }

        // Who was inside when the clock stopped is still inside, also between the radius and the margin.
        private static bool IsWithin(Spot spot, InteractionTuning tuning)
        {
            float radius = tuning.Radius(spot.Def.Kind);
            return spot.IsInside || spot.IsRemembered
                ? spot.Distance <= radius + tuning.ExitMargin
                : spot.Distance < radius;
        }

        // Insertion into lists that have room for every spot: List.Sort would allocate.
        private void SortInside()
        {
            _inside.Clear();
            _insideIds.Clear();
            foreach (Spot spot in _spots)
            {
                if (!spot.IsInside) continue;

                int place = _inside.Count;
                while (place > 0 && IsBefore(spot, _inside[place - 1])) place--;
                _inside.Insert(place, spot);
                _insideIds.Insert(place, spot.Def.Id);
            }
        }

        private static bool IsBefore(Spot spot, Spot other) =>
            spot.Priority < other.Priority
            || (spot.Priority == other.Priority && string.CompareOrdinal(spot.Def.Id, other.Def.Id) < 0);

        private void OnPauseChanged()
        {
            if (_clock.IsPaused) _hasNewLock = true;
        }

        private Spot FindOrLog(string spotId)
        {
            Spot spot = Find(spotId);
            if (spot == null) _log.Error($"InteractionRings: there is no spot {spotId}");
            return spot;
        }

        private Spot Find(string spotId)
        {
            foreach (Spot spot in _spots)
            {
                if (spot != null && spot.Def.Id == spotId) return spot;
            }

            return null;
        }

        private sealed class Spot
        {
            public SpotDef Def;

            public float Distance;
            public float Priority;
            public float Progress;

            public bool IsInside;
            public bool IsActivated;

            // Went in during the current step.
            public bool IsNew;

            // Was inside when the clock stopped.
            public bool IsRemembered;

            // Seconds since the shopkeeper last walked, while waiting. A double, so many small steps add up well.
            public double StillTime;

            public Spot(in SpotDef def)
            {
                Def = def;
            }

            public void Enter(bool isActivated)
            {
                IsInside = true;
                IsNew = true;
                IsActivated = isActivated;
                StillTime = 0;
            }

            public void Leave()
            {
                IsInside = false;
                IsActivated = false;
            }

            public SpotEvent ToEvent(bool causedByLock) => new SpotEvent(Def.Id, Def.Kind, causedByLock);
        }
    }
}
