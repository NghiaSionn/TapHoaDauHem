using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The life of the alley: who rides past, the motorbike that comes home in the afternoon, and the cat that looks for
    /// the best place of the hour. Only to look at. Main thread only. Rules: design/quick-specs/alley-life.md.
    /// </summary>
    /// <example><code>_alleyView.Bind(traffic, clock, comfort); _alleyView.LateTick();</code></example>
    public sealed class AlleyView : GameView
    {
        // As the washing on the line: a small bounce for all that comes and goes. Seconds of the game.
        private const float BounceTime = 0.3f;

        // A rider goes up and down this much, once in this many metres.
        private const float BobHeight = 0.014f;
        private const float BobLength = 0.55f;

        [SerializeField, Tooltip("The left end of the road, outside of every camera view.")]
        private Transform _roadLeft;

        [SerializeField, Tooltip("The right end of the road, outside of every camera view.")]
        private Transform _roadRight;

        [SerializeField, Tooltip("Flowers, crates, cyclo: the order of PasserKind. Each looks along +z.")]
        private Transform[] _riders = new Transform[0];

        [SerializeField, Tooltip("Stands in front of the house across from the afternoon to dawn.")]
        private Transform _homeBike;

        [SerializeField, Tooltip("The cat. It takes the place and the turn of a spot.")]
        private Transform _cat;

        [SerializeField, Tooltip("Where the cat lies in the morning, in the afternoon and at night.")]
        private Transform[] _catSpots = new Transform[0];

        private AlleyTraffic _traffic;
        private IGameClock _clock;
        private IUiComfort _comfort;

        private TimedMotion _motion;
        private bool _isMoving;
        private bool _isBikeHome;
        private bool _hasBikeChanged;
        private int _catSpot;

        /// <summary>True when every slot in the Inspector is filled.</summary>
        /// <example><code>if (!view.HasAllParts) Report(view);</code></example>
        public bool HasAllParts =>
            _roadLeft != null && _roadRight != null && _homeBike != null && _cat != null
            && HasEach(_riders, 3) && HasEach(_catSpots, 3);

        /// <summary>Metres between the ends of the road.</summary>
        /// <example><code>var traffic = new AlleyTraffic(clock, random, tuning, customers, view.RoadLength);</code></example>
        public float RoadLength => Vector3.Distance(_roadLeft.position, _roadRight.position);

        /// <summary>Gives the view what it shows, and puts everything in the place of the hour.</summary>
        /// <example><code>view.Bind(traffic, clock, settings);</code></example>
        public void Bind(AlleyTraffic traffic, IGameClock clock, IUiComfort comfort)
        {
            _traffic = traffic;
            _clock = clock;
            _comfort = comfort;
            _clock.PhaseChanged += OnPhaseChanged;
            foreach (Transform rider in _riders) rider.gameObject.SetActive(false);
            Settle(_clock.Phase);
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_clock != null) _clock.PhaseChanged -= OnPhaseChanged;
            _clock = null;
        }

        /// <summary>Moves the riders, the cat and the motorbike. Call it once in each frame, after the rules.</summary>
        /// <example><code>view.LateTick();</code></example>
        public void LateTick()
        {
            ShowRider();
            if (_isMoving) Bounce();
        }

        private void ShowRider()
        {
            // The clock stands while the player decorates, and somebody frozen in the picture looks like a mistake.
            int shown = _clock.HasPause(PauseReason.Decor) ? -1 : (int)_traffic.Kind - 1;
            for (int i = 0; i < _riders.Length; i++)
            {
                GameObject rider = _riders[i].gameObject;
                if (rider.activeSelf != (i == shown)) rider.SetActive(i == shown);
            }

            if (shown < 0) return;

            Vector3 from = _traffic.IsRightward ? _roadLeft.position : _roadRight.position;
            Vector3 to = _traffic.IsRightward ? _roadRight.position : _roadLeft.position;
            Vector3 way = (to - from).normalized;
            float wave = Mathf.Sin(2f * Mathf.PI * _traffic.Distance / BobLength);
            float bob = _comfort.IsCalm ? 0f : BobHeight * 0.5f * (1f + wave);
            _riders[shown].SetPositionAndRotation(
                from + way * _traffic.Distance + Vector3.up * bob, Quaternion.LookRotation(way));
        }

        private void OnPhaseChanged(PhaseChange change)
        {
            if (change.Instant)
            {
                Settle(change.To);
                return;
            }

            // A bounce that is still going ends first, so nothing is left half way.
            if (_isMoving) Settle(_isBikeHome, _catSpot);

            bool isHome = IsHome(change.To);
            _hasBikeChanged = isHome != _isBikeHome;
            _isBikeHome = isHome;
            _catSpot = (int)change.To;
            _isMoving = true;
            _motion = new TimedMotion(_clock.GameTime, 2f * BounceTime);
            Bounce();
        }

        // The first half is for what goes, the second for what comes.
        private void Bounce()
        {
            float progress = _motion.Progress(_clock.GameTime);
            if (progress >= 1f)
            {
                Settle(_isBikeHome, _catSpot);
                return;
            }

            bool isComing = progress >= 0.5f;
            float half = isComing ? 2f * progress - 1f : 2f * progress;
            float size = isComing ? Ease.OutBack(half) : 1f - Ease.Smooth(half);
            if (isComing) PutCat(_catSpot);
            _cat.localScale = Vector3.one * size;

            if (!_hasBikeChanged) return;

            bool isShown = _isBikeHome == isComing;
            if (_homeBike.gameObject.activeSelf != isShown) _homeBike.gameObject.SetActive(isShown);
            _homeBike.localScale = Vector3.one * size;
        }

        private void Settle(DayPhase phase) => Settle(IsHome(phase), (int)phase);

        private void Settle(bool isBikeHome, int catSpot)
        {
            _isMoving = false;
            _isBikeHome = isBikeHome;
            _catSpot = catSpot;
            _homeBike.localScale = Vector3.one;
            _homeBike.gameObject.SetActive(isBikeHome);
            _cat.localScale = Vector3.one;
            PutCat(catSpot);
        }

        private void PutCat(int spot) =>
            _cat.SetPositionAndRotation(_catSpots[spot].position, _catSpots[spot].rotation);

        private static bool IsHome(DayPhase phase) => phase != DayPhase.Morning;

        private static bool HasEach(Transform[] parts, int count)
        {
            if (parts.Length != count) return false;

            foreach (Transform part in parts)
            {
                if (part == null) return false;
            }

            return true;
        }
    }
}
