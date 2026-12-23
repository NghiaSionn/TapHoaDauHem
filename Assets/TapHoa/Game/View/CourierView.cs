using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The couriers in the alley: simple shapes until the real character exists (ADR-0010). They ride by the game time,
    /// so they stand still while the clock does, and no rule waits for them. Rules: design/gdd/ordering.md, core rule 5.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// view.Bind(ordering, clock, tuning);
    /// view.LateTick(); // every LateUpdate, before the boxes
    /// </code></example>
    public sealed class CourierView : GameView
    {
        // A courier waits this far behind one that is still at the door. Metres.
        private const float QueueGap = 1.7f;

        [SerializeField, Tooltip("One courier, switched off. Its origin is on the ground, it looks along +z.")]
        private Transform _template;

        [SerializeField, Tooltip("Part of the template: a box falls from here.")]
        private Transform _seat;

        [SerializeField, Tooltip("Where a courier appears and disappears, outside of every camera view.")]
        private Transform _alleyEnd;

        [SerializeField, Tooltip("Where a courier stops.")]
        private Transform _stop;

        // The oldest trip first.
        private readonly List<Ride> _rides = new List<Ride>();

        private IOrdering _ordering;
        private IGameClock _clock;
        private ITuned<OrderingTuning> _tuning;
        private Transform[] _models;
        private Vector3 _seatOffset;

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts => _template != null && _seat != null && _alleyEnd != null && _stop != null;

        /// <summary>Connects the view and makes the models: no more trips than boxes can be on the way.</summary>
        public void Bind(IOrdering ordering, IGameClock clock, ITuned<OrderingTuning> tuning)
        {
            _ordering = ordering;
            _clock = clock;
            _tuning = tuning;
            _seatOffset = _template.InverseTransformPoint(_seat.position);
            _template.gameObject.SetActive(false);
            _models = new Transform[ordering.MaxDoorBoxes];
            for (int i = 0; i < _models.Length; i++)
            {
                _models[i] = Instantiate(_template, _template.parent);
                _models[i].name = "Courier " + i;
            }

            _ordering.CourierArriving += OnCourierArriving;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_ordering == null) return;

            _ordering.CourierArriving -= OnCourierArriving;
            _ordering = null;
        }

        /// <summary>Moves the couriers. Call it once per frame, after the rules.</summary>
        public void LateTick()
        {
            double now = _clock.GameTime;
            for (int i = _rides.Count - 1; i >= 0; i--)
            {
                if (!PoseOf(_rides[i], now).IsVisible) _rides.RemoveAt(i);
            }

            for (int i = 0; i < _models.Length; i++)
            {
                bool isShown = i < _rides.Count;
                if (_models[i].gameObject.activeSelf != isShown) _models[i].gameObject.SetActive(isShown);
                if (!isShown) continue;

                CourierPose pose = PoseOf(_rides[i], now);
                _models[i].SetPositionAndRotation(
                    FloorSpace.ToUnity(pose.Position), Quaternion.Euler(0f, pose.FacingDegrees, 0f));
            }
        }

        /// <summary>Returns where the seat of a courier is at a moment, in the world.</summary>
        /// <param name="tripAt"><see cref="DoorBox.TripAt"/> of a box on that trip.</param>
        /// <param name="moment">Game time.</param>
        /// <example><code>Vector3 from = couriers.SeatAt(box.TripAt, box.LandsAt - dropTime);</code></example>
        public Vector3 SeatAt(double tripAt, double moment)
        {
            foreach (Ride ride in _rides)
            {
                if (ride.Trip.FirstArriveAt != tripAt) continue;

                CourierPose pose = PoseOf(ride, moment);
                if (!pose.IsVisible) break;

                return FloorSpace.ToUnity(pose.Position) + Quaternion.Euler(0f, pose.FacingDegrees, 0f) * _seatOffset;
            }

            return _stop.position + Vector3.up * _seatOffset.y;
        }

        private CourierPose PoseOf(Ride ride, double moment)
        {
            OrderingTuning tuning = _tuning.Value;
            NVector2 alleyEnd = FloorSpace.ToFloor(_alleyEnd.position);
            NVector2 stop = FloorSpace.ToFloor(_stop.position);
            stop += FloorMath.SafeNormalize(alleyEnd - stop) * ride.StopsBehind;
            return CourierMath.Evaluate(
                ride.Trip, moment, new CourierRoute(alleyEnd, stop, tuning.RideIn, tuning.TurnTime, tuning.RideOut));
        }

        private void OnCourierArriving(DeliveryTrip trip)
        {
            float behind = 0f;
            foreach (Ride ride in _rides)
            {
                bool isInTheWay = ride.Trip.LeaveAt + _tuning.Value.TurnTime > trip.FirstArriveAt;
                if (isInTheWay) behind = ride.StopsBehind + QueueGap;
            }

            _rides.Add(new Ride(trip, behind));
        }

        private readonly struct Ride
        {
            public readonly DeliveryTrip Trip;

            // Metres before the usual stop.
            public readonly float StopsBehind;

            public Ride(DeliveryTrip trip, float stopsBehind)
            {
                Trip = trip;
                StopsBehind = stopsBehind;
            }
        }
    }
}
