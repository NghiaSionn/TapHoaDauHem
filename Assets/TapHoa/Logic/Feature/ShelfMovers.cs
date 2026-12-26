using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Covers the screen after the player moved a shelf and left the decorate mode, so the shop can be built again with the
    /// shelf at its new place: design/gdd/extra-shelves.md. After that start it opens the cover again.
    /// </summary>
    /// <example><code>
    /// var movers = new ShelfMovers(extras, session, realTime, tierTuning);
    /// movers.Covered += SaveAndBuildAgain;
    /// </code></example>
    public sealed class ShelfMovers
    {
        private readonly ExtraShelves _extras;
        private readonly IRealTime _time;
        private readonly ITuned<TierTuning> _tuning;
        private double _coverStart = double.NaN;
        private double _uncoverStart = double.NaN;
        private bool _isCovered;

        /// <summary>Creates it for one session.</summary>
        /// <example><code>var movers = new ShelfMovers(extras, session, realTime, tierTuning);</code></example>
        public ShelfMovers(ExtraShelves extras, IDecorSession session, IRealTime time, ITuned<TierTuning> tuning)
        {
            _extras = extras ?? throw new ArgumentNullException(nameof(extras));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            if (session == null) throw new ArgumentNullException(nameof(session));
            session.Exited += OnDecorated;
        }

        /// <summary>How much of the screen is covered. 0 to 1.</summary>
        /// <example><code>float amount = Mathf.Max(tiers.CoverAmount, movers.CoverAmount);</code></example>
        public float CoverAmount
        {
            get
            {
                if (!double.IsNaN(_coverStart)) return Progress(_coverStart);
                if (_extras.HasMoved) return double.IsNaN(_uncoverStart) ? 1f : 1f - Progress(_uncoverStart);

                return 0f;
            }
        }

        /// <summary>Nothing of the shop is seen any more. Raised once.</summary>
        /// <example><code>movers.Covered += SaveAndBuildAgain;</code></example>
        public event Action Covered;

        /// <summary>Call once a frame.</summary>
        /// <example><code>movers.Tick();</code></example>
        public void Tick()
        {
            if (_extras.HasMoved && double.IsNaN(_uncoverStart)) _uncoverStart = _time.RealTime;
            if (_isCovered || double.IsNaN(_coverStart) || Progress(_coverStart) < 1f) return;

            _isCovered = true;
            Covered?.Invoke();
        }

        private void OnDecorated()
        {
            if (double.IsNaN(_coverStart) && _extras.IsStale) _coverStart = _time.RealTime;
        }

        private float Progress(double start) =>
            Math.Clamp((float)(_time.RealTime - start) / _tuning.Value.CoverTime, 0f, 1f);
    }
}
