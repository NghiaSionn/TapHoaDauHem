using System;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Where a guest is on the screen, for a tap.</summary>
    public interface IGuestPlaces
    {
        /// <summary>The body on the screen, from the feet to the top of the head, in pixels.</summary>
        void BodyOf(CustomerInfo guest, out Vector2 feet, out Vector2 head);
    }

    /// <summary>
    /// Shows what the tapped guest thinks, for a short time. Changes nothing about the guests. Rules:
    /// design/gdd/guest-thoughts.md. Main thread only.
    /// </summary>
    /// <example><code>
    /// thoughts.Tick();
    /// if (thoughts.TryGet(out CustomerInfo guest, out GuestThought thought)) Draw(guest, thought);
    /// </code></example>
    public sealed class GuestThoughts
    {
        private readonly Customers _customers;
        private readonly FingerCapture _finger;
        private readonly IGuestPlaces _places;
        private readonly IScreenMetrics _screen;
        private readonly IDecorSession _decorSession;
        private readonly IGameClock _clock;
        private readonly IRealTime _time;
        private readonly ITuned<ThoughtTuning> _tuning;

        private int _seenPresses;
        private int _seenReleases;
        private double _pressedAt = double.NegativeInfinity;
        private double _endsAt;

        /// <summary>Starts with nobody shown.</summary>
        public GuestThoughts(
            Customers customers, FingerCapture finger, IGuestPlaces places, IScreenMetrics screen,
            IDecorSession decorSession, IGameClock clock, IRealTime time, ITuned<ThoughtTuning> tuning)
        {
            _customers = customers ?? throw new ArgumentNullException(nameof(customers));
            _finger = finger ?? throw new ArgumentNullException(nameof(finger));
            _places = places ?? throw new ArgumentNullException(nameof(places));
            _screen = screen ?? throw new ArgumentNullException(nameof(screen));
            _decorSession = decorSession ?? throw new ArgumentNullException(nameof(decorSession));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _seenPresses = finger.PressCount;
            _seenReleases = finger.ReleaseCount;
        }

        /// <summary>A guest was tapped.</summary>
        public event Action Asked;

        /// <summary>Game time when the bubble came up.</summary>
        public double StartedAt { get; private set; }

        /// <summary>The guest of the bubble, or 0. The guest may have left since.</summary>
        public int CustomerId { get; private set; }

        /// <summary>Looks at the finger. Call it once in a frame, after the input and before the drawing.</summary>
        public void Tick()
        {
            if (_finger.PressCount != _seenPresses)
            {
                _seenPresses = _finger.PressCount;
                _pressedAt = _time.RealTime;
            }

            if (_finger.ReleaseCount == _seenReleases) return;

            _seenReleases = _finger.ReleaseCount;
            if (_finger.IsHeld || _finger.LastReleaseCancelled || _decorSession.IsActive || _clock.IsPaused) return;

            ThoughtTuning tuning = _tuning.Value;
            float slop = tuning.TapSlop * _screen.PixelsPerDp;
            Vector2 place = _finger.LastReleasePosition;
            if (_time.RealTime - _pressedAt > tuning.TapTime) return;
            if (Vector2.DistanceSquared(place, _finger.PressPosition) > slop * slop) return;

            CustomerInfo guest = FindAt(place, tuning.TapReach * _screen.PixelsPerDp);
            if (guest == null) return;

            // The same guest again: the bubble only stays longer and does not jump.
            double now = _clock.GameTime;
            if (guest.Id != CustomerId || Deadline.IsReached(now, _endsAt)) StartedAt = now;
            CustomerId = guest.Id;
            _endsAt = now + tuning.ShownTime;
            Asked?.Invoke();
        }

        /// <summary>Returns the guest of the bubble and what he thinks now, or false when there is no bubble.</summary>
        public bool TryGet(out CustomerInfo guest, out GuestThought thought)
        {
            guest = null;
            thought = default;
            return CustomerId != 0 && !Deadline.IsReached(_clock.GameTime, _endsAt)
                && _customers.TryGetThought(CustomerId, _tuning.Value.WaitLimit, out guest, out thought);
        }

        private CustomerInfo FindAt(Vector2 place, float reach)
        {
            CustomerInfo best = null;
            float least = reach * reach;

            // No foreach: over an interface it allocates.
            for (int i = 0; i < _customers.All.Count; i++)
            {
                CustomerInfo guest = _customers.All[i];
                _places.BodyOf(guest, out Vector2 feet, out Vector2 head);
                Vector2 body = head - feet;
                float along = Math.Clamp(Vector2.Dot(place - feet, body) / Math.Max(body.LengthSquared(), 1e-4f), 0f, 1f);
                float distance = Vector2.DistanceSquared(place, feet + body * along);
                if (distance > least) continue;

                least = distance;
                best = guest;
            }

            return best;
        }
    }
}
