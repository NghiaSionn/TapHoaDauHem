using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The washing on the line across the alley. It hangs there from dawn to the afternoon. Main thread only. Rules:
    /// design/gdd/day-night-clock.md, rule 14.
    /// </summary>
    /// <example><code>_laundryView.Bind(clock); _laundryView.LateTick();</code></example>
    public sealed class LaundryView : GameView
    {
        // A small bounce, as everything that comes and goes (art bible, principle 3). Seconds of the game.
        private const float BounceTime = 0.3f;

        [SerializeField, Tooltip("Everything on the line. Its origin is on the line, so it grows down from there.")]
        private Transform _clothes;

        private IGameClock _clock;
        private TimedMotion _motion;
        private bool _isOut;
        private bool _isMoving;

        /// <summary>True when every slot in the Inspector is filled.</summary>
        /// <example><code>if (!view.HasAllParts) Report(view);</code></example>
        public bool HasAllParts => _clothes != null;

        /// <summary>Gives the view its clock and shows the line of the hour, without a bounce.</summary>
        /// <example><code>view.Bind(clock);</code></example>
        public void Bind(IGameClock clock)
        {
            _clock = clock;
            _clock.PhaseChanged += OnPhaseChanged;
            Set(_clock.Phase == DayPhase.Morning);
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_clock != null) _clock.PhaseChanged -= OnPhaseChanged;
            _clock = null;
        }

        /// <summary>Moves the clothes while they come or go. Call it once in each frame.</summary>
        /// <example><code>view.LateTick();</code></example>
        public void LateTick()
        {
            if (!_isMoving) return;

            float progress = _motion.Progress(_clock.GameTime);
            if (progress >= 1f)
            {
                Set(_isOut);
                return;
            }

            float size = _isOut ? Ease.OutBack(progress) : 1f - Ease.Smooth(progress);
            _clothes.localScale = new Vector3(1f, size, 1f);
        }

        private void OnPhaseChanged(PhaseChange change)
        {
            bool isOut = change.To == DayPhase.Morning;
            if (change.Instant)
            {
                Set(isOut);
                return;
            }

            if (isOut == _isOut) return;

            _isOut = isOut;
            _isMoving = true;
            _motion = new TimedMotion(_clock.GameTime, BounceTime);
            _clothes.localScale = new Vector3(1f, isOut ? 0f : 1f, 1f);
            _clothes.gameObject.SetActive(true);
        }

        private void Set(bool isOut)
        {
            _isOut = isOut;
            _isMoving = false;
            _clothes.localScale = Vector3.one;
            _clothes.gameObject.SetActive(isOut);
        }
    }
}
