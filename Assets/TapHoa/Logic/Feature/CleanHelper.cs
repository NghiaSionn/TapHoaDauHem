using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Somebody of the alley with a broom, who goes to the piece of litter that has lain there the longest. A new piece
    /// is left alone for a moment, so the player may sweep it first. Nothing is saved. Rules: design/gdd/litter.md.
    /// Main thread only. A frame allocates nothing.
    /// </summary>
    /// <example><code>
    /// var cleaner = new CleanHelper(helpers, litter, pathfinder, decorSession, clock, saves, home, tuning, litterTuning);
    /// cleaner.Tick(); // each frame, after the litter
    /// </code></example>
    public sealed class CleanHelper
    {
        // The broom is longer than the arm. Metres.
        private const float BroomReach = 0.45f;

        private readonly IHelpers _helpers;
        private readonly Litter _litter;
        private readonly IPathfinder _pathfinder;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly Vector2 _home;
        private readonly ITuned<HelperTuning> _tuning;
        private readonly ITuned<LitterTuning> _litterTuning;
        private readonly FloorWay _way = new FloorWay();

        private Vector2 _position;
        private LitterPiece _goal;
        private double _sweptAt;

        /// <summary>Somebody who waits for work.</summary>
        /// <param name="home">Where the helper waits, in metres on the floor.</param>
        public CleanHelper(
            IHelpers helpers, Litter litter, IPathfinder pathfinder, IDecorSession decor, IGameClock clock,
            ISaveService saves, Vector2 home, ITuned<HelperTuning> tuning, ITuned<LitterTuning> litterTuning)
        {
            _helpers = helpers ?? throw new ArgumentNullException(nameof(helpers));
            _litter = litter ?? throw new ArgumentNullException(nameof(litter));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _litterTuning = litterTuning ?? throw new ArgumentNullException(nameof(litterTuning));
            if (decor == null) throw new ArgumentNullException(nameof(decor));

            _position = _home = home;
            decor.Exited += FindTheWay;
        }

        /// <summary>Where the feet are, in metres on the floor.</summary>
        public Vector2 Position => _position;

        /// <summary>Where the face looks. 0 is +z, and it grows clockwise as seen from above.</summary>
        public float FacingDegrees { get; private set; } = 180f;

        /// <summary>Whether the broom moves.</summary>
        public bool IsSweeping { get; private set; }

        /// <summary>Walks or sweeps. Call it once per frame, after the litter.</summary>
        /// <example><code>cleaner.Tick();</code></example>
        public void Tick()
        {
            if (!_saves.IsLoaded || _clock.IsPaused) return;

            if (_helpers.At(HelperRole.Floor) == null)
            {
                _position = _home;
                _goal = null;
                IsSweeping = false;
                _way.Clear();
                return;
            }

            // The player may have been faster.
            if (_goal != null && _goal.State != LitterState.Lying) GoTo(null);
            if (_goal == null)
            {
                LitterPiece next = FindOldest();
                if (next != null) GoTo(next);
            }

            if (IsSweeping) Sweep();
            else Walk();
        }

        private void Walk()
        {
            Vector2 start = _position;
            bool isThere = _way.Walk(ref _position, _tuning.Value.WalkSpeed * _helpers.PaceOf(HelperRole.Floor) * _clock.GameDelta);
            Vector2 step = _position - start;
            if (step != Vector2.Zero) FacingDegrees = FloorMath.ToDegrees(step);

            if (_goal == null)
            {
                if (isThere) FacingDegrees = 180f;
                return;
            }

            Vector2 towards = _goal.Place - _position;
            if (!isThere && towards.Length() > BroomReach) return;

            if (towards != Vector2.Zero) FacingDegrees = FloorMath.ToDegrees(towards);
            IsSweeping = true;
            _sweptAt = _clock.GameTime + _litterTuning.Value.CleanTime;
        }

        private void Sweep()
        {
            if (!Deadline.IsReached(_clock.GameTime, _sweptAt)) return;

            _litter.Sweep(_goal);
            _helpers.AddWork(HelperRole.Floor);
            GoTo(FindOldest());
        }

        private void GoTo(LitterPiece piece)
        {
            _goal = piece;
            IsSweeping = false;
            FindTheWay();
        }

        private void FindTheWay() => _way.Find(_position, _goal?.Place ?? _home, _pathfinder);

        private LitterPiece FindOldest()
        {
            LitterPiece oldest = null;
            IReadOnlyList<LitterPiece> pieces = _litter.Pieces;
            for (int i = 0; i < pieces.Count; i++)
            {
                LitterPiece piece = pieces[i];
                if (piece.State != LitterState.Lying || oldest != null && piece.Kind > oldest.Kind) continue;
                if (Deadline.IsReached(
                        _clock.GameTime, piece.Motion.Start + piece.Motion.Duration + _tuning.Value.WaitTime))
                {
                    oldest = piece;
                }
            }

            return oldest;
        }
    }
}
