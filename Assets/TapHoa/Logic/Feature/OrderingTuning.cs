using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Balance numbers of ordering and of the courier. Immutable. Rules: design/gdd/ordering.md, Tuning Knobs. A system
    /// may only use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>double arriveAt = clock.GameTime + tuning.Value.DeliveryTime;</code></example>
    public sealed class OrderingTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public OrderingTuning(
            float deliveryTime, int maxDoorBoxes, float rideIn, float batchWindow, float dropInterval, float leaveDelay,
            float dropTime, float turnTime, float rideOut, string firstBoxGoodId)
        {
            DeliveryTime = deliveryTime;
            MaxDoorBoxes = maxDoorBoxes;
            RideIn = rideIn;
            BatchWindow = batchWindow;
            DropInterval = dropInterval;
            LeaveDelay = leaveDelay;
            DropTime = dropTime;
            TurnTime = turnTime;
            RideOut = rideOut;
            FirstBoxGoodId = firstBoxGoodId;
        }

        /// <summary>Seconds of game time from the order to the box at the door.</summary>
        public float DeliveryTime { get; }

        /// <summary>Boxes on order and at the door together. The scene has one place for each.</summary>
        public int MaxDoorBoxes { get; }

        /// <summary>Seconds the courier rides from the end of the alley to the door.</summary>
        public float RideIn { get; }

        /// <summary>Orders that arrive less than this many seconds after the first one share its trip.</summary>
        public float BatchWindow { get; }

        /// <summary>Seconds between two boxes of one trip that touch the ground, at least.</summary>
        public float DropInterval { get; }

        /// <summary>Seconds from the last box on the ground until the courier turns back.</summary>
        public float LeaveDelay { get; }

        /// <summary>Seconds a box falls from the seat to the ground.</summary>
        public float DropTime { get; }

        /// <summary>Seconds the courier needs to turn around.</summary>
        public float TurnTime { get; }

        /// <summary>Seconds the courier rides away after turning.</summary>
        public float RideOut { get; }

        /// <summary>The goods in the box that waits at the door of a new shop.</summary>
        public string FirstBoxGoodId { get; }

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of
        /// the GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>OrderingTuning.Check(Read(), name, problems);</code></example>
        public static void Check(OrderingTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("delivery time", tuning.DeliveryTime, 0.1f, 60f, 2.5f, 8f);
            check.Number("max door boxes", tuning.MaxDoorBoxes, 1f, 12f, 4f, 8f);
            check.Number("ride in", tuning.RideIn, 0.1f, 10f, 1f, 2.5f);
            check.Number("batch window", tuning.BatchWindow, 0f, 10f, 0.5f, 2f);
            check.Number("drop interval", tuning.DropInterval, 0f, 1f);
            check.Number("leave delay", tuning.LeaveDelay, 0f, 5f);
            check.Number("drop time", tuning.DropTime, 0f, 1f);
            check.Number("turn time", tuning.TurnTime, 0f, 5f);
            check.Number("ride out", tuning.RideOut, 0.1f, 10f);

            // Otherwise a new order could join a trip whose courier is already on the screen.
            if (tuning.DeliveryTime < tuning.RideIn + tuning.BatchWindow)
            {
                Error("delivery time is less than ride in and batch window together");
            }

            if (string.IsNullOrWhiteSpace(tuning.FirstBoxGoodId)) Error("the first box has no goods");

            void Error(string message) => problems.Add(new DataProblem(Severity.Error, source, message));
        }
    }
}
