using System;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Where the couriers ride and how long it takes. Immutable.</summary>
    public readonly struct CourierRoute
    {
        /// <summary>Where a courier appears and disappears, in metres on the floor.</summary>
        public readonly Vector2 AlleyEnd;

        /// <summary>Where a courier stops, in metres on the floor.</summary>
        public readonly Vector2 Stop;

        /// <summary>Seconds from the end of the alley to the stop.</summary>
        public readonly float RideIn;

        /// <summary>Seconds for turning around.</summary>
        public readonly float TurnTime;

        /// <summary>Seconds from the stop to the end of the alley.</summary>
        public readonly float RideOut;

        /// <summary>Copies the data.</summary>
        public CourierRoute(Vector2 alleyEnd, Vector2 stop, float rideIn, float turnTime, float rideOut)
        {
            AlleyEnd = alleyEnd;
            Stop = stop;
            RideIn = rideIn;
            TurnTime = turnTime;
            RideOut = rideOut;
        }
    }

    /// <summary>A courier at one moment. Immutable.</summary>
    public readonly struct CourierPose
    {
        /// <summary>False before the ride in and after the ride out.</summary>
        public readonly bool IsVisible;

        /// <summary>In metres on the floor.</summary>
        public readonly Vector2 Position;

        /// <summary>0 is along +z, clockwise from above.</summary>
        public readonly float FacingDegrees;

        internal CourierPose(Vector2 position, float facingDegrees)
        {
            IsVisible = true;
            Position = position;
            FacingDegrees = facingDegrees;
        }
    }

    /// <summary>
    /// The ride of a courier as a pure function of the game time, so it stands still while the clock does and appears
    /// half way after loading. Rules: design/gdd/ordering.md, formula shipper_schedule. Thread-safe.
    /// </summary>
    /// <example><code>CourierPose pose = CourierMath.Evaluate(trip, clock.GameTime, route);</code></example>
    public static class CourierMath
    {
        /// <summary>Returns how far the ride in is: 0 at the end of the alley, 1 at the stop.</summary>
        public static float RideInProgress(double tripAt, double now, float rideIn) =>
            new TimedMotion(tripAt - rideIn, rideIn).Progress(now);

        /// <summary>Returns the place of the courier. It slows down on the way in and speeds up on the way out.</summary>
        public static CourierPose Evaluate(DeliveryTrip trip, double now, CourierRoute route)
        {
            double rideOutAt = trip.LeaveAt + route.TurnTime;
            if (!Deadline.IsReached(now, trip.FirstArriveAt - route.RideIn) 
                || Deadline.IsReached(now, rideOutAt + route.RideOut))
            {
                return default;
            }

            float inward = FloorMath.ToDegrees(route.Stop - route.AlleyEnd);
            float turned = 180f * new TimedMotion(trip.LeaveAt, route.TurnTime).Progress(now);
            float left = 1f - RideInProgress(trip.FirstArriveAt, now, route.RideIn);
            float gone = now < rideOutAt ? 0f : new TimedMotion(rideOutAt, route.RideOut).Progress(now);
            float fromStop = Math.Max(left * left, gone * gone);
            return new CourierPose(
                Vector2.Lerp(route.Stop, route.AlleyEnd, fromStop), FloorMath.WrapDegrees(inward + turned));
        }
    }
}
