using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Which light the shop has now: the hour of the clock, or the bright light of the decorate mode. It only reads.
    /// Main thread only. Rules: design/gdd/day-night-clock.md, rules 9 and 12.
    /// </summary>
    /// <example><code>dayLight.LateTick(); Show(dayLight.Current);</code></example>
    public sealed class DayLight
    {
        private readonly IGameClock _clock;
        private readonly IDecorSession _decor;
        private readonly IRealTime _time;
        private readonly ITuned<LightingTuning> _tuning;
        private readonly ITuned<SharedTuning> _shared;

        // The way between the hour and the decorate mode. 0 is the hour, 1 the decorate mode.
        private TimedMotion _motion;
        private LightingState _from;
        private float _fromPart;
        private float _toPart;
        private bool _isDecorating;

        // What the light was made of the last time.
        private LightingTuning _lastTuning;
        private DayPhase _lastPhase;
        private float _lastBlend;
        private bool _wasMoving;

        /// <summary>Makes the light of the shop. Nothing is read yet.</summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <example><code>var light = new DayLight(clock, decorateMode, realTime, tuning, shared);</code></example>
        public DayLight(
            IGameClock clock, IDecorSession decor, IRealTime time, ITuned<LightingTuning> tuning,
            ITuned<SharedTuning> shared)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _decor = decor ?? throw new ArgumentNullException(nameof(decor));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _shared = shared ?? throw new ArgumentNullException(nameof(shared));
        }

        /// <summary>The light of this frame. All zero before the first <see cref="LateTick"/>.</summary>
        /// <example><code>float lamp = dayLight.Current.Lamp;</code></example>
        public LightingState Current { get; private set; }

        /// <summary>True when the last <see cref="LateTick"/> made another light, so there is something to show.</summary>
        /// <example><code>if (dayLight.IsChanged) Show(dayLight.Current);</code></example>
        public bool IsChanged { get; private set; }

        /// <summary>Works out the light. Call it once in each frame, after the clock and the decorate mode.</summary>
        /// <example><code>dayLight.LateTick();</code></example>
        public void LateTick()
        {
            LightingTuning tuning = _tuning.Value;
            bool isFirst = _lastTuning == null;
            bool isTurning = _isDecorating != _decor.IsActive;
            if (isTurning) Turn(isFirst);

            float progress = _motion.Progress(_time.RealTime);
            bool isMoving = progress < 1f;
            IsChanged = isTurning || isMoving || _wasMoving || _lastTuning != tuning
                || (!_isDecorating && (_lastPhase != _clock.Phase || _lastBlend != _clock.PhaseBlend));
            _wasMoving = isMoving;
            if (!IsChanged) return;

            _lastTuning = tuning;
            _lastPhase = _clock.Phase;
            _lastBlend = _clock.PhaseBlend;
            LightingState goal = _isDecorating ? tuning.Display : OfTheHour(tuning);
            Current = isMoving ? LightingBlend.Lerp(_from, goal, Ease.Smooth(progress)) : goal;
        }

        private void Turn(bool isFirst)
        {
            double now = _time.RealTime;
            _fromPart += (_toPart - _fromPart) * _motion.Progress(now);
            _isDecorating = _decor.IsActive;
            _toPart = _isDecorating ? 1f : 0f;
            _from = Current;

            // There is no light yet to come from.
            if (isFirst)
            {
                _fromPart = _toPart;
                return;
            }

            // As the camera: turning around takes only the time for the way that is left.
            _motion = new TimedMotion(now, _shared.Value.DecorTransitionTime * MathF.Abs(_toPart - _fromPart));
        }

        private LightingState OfTheHour(LightingTuning tuning)
        {
            DayPhase phase = _clock.Phase;
            return LightingBlend.Lerp(tuning.Of(Before(phase)), tuning.Of(phase), Ease.Smooth(_clock.PhaseBlend));
        }

        private static DayPhase Before(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Afternoon: return DayPhase.Morning;
                case DayPhase.Night: return DayPhase.Afternoon;
                default: return DayPhase.Night;
            }
        }
    }
}
