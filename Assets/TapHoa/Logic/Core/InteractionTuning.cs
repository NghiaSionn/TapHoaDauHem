using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Balance numbers of the spots. Immutable. Rules: design/gdd/interaction-ring.md, Tuning Knobs. The rings may only
    /// use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float radius = tuning.Value.Radius(SpotKind.Counter);</code></example>
    public sealed class InteractionTuning
    {
        // Three times the way the shopkeeper slides after the finger is up, so who lets go at the edge stays inside.
        private const float MinRadius = 0.33f;
        private const float MaxRadius = 1.4f;

        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        /// <example><code>
        /// var tuning = new InteractionTuning(
        ///     counterRadius: 0.6f, computerRadius: 0.55f, deliveryRadius: 0.95f, shelfRadius: 1.1f,
        ///     exitMargin: 0.1f, computerStillTime: 0.25f);
        /// </code></example>
        public InteractionTuning(
            float counterRadius, float computerRadius, float deliveryRadius, float shelfRadius, float exitMargin,
            float computerStillTime)
        {
            CounterRadius = counterRadius;
            ComputerRadius = computerRadius;
            DeliveryRadius = deliveryRadius;
            ShelfRadius = shelfRadius;
            ExitMargin = exitMargin;
            ComputerStillTime = computerStillTime;
        }

        /// <summary>Radius of the ring behind the counter, in metres.</summary>
        public float CounterRadius { get; }

        /// <summary>Radius of the ring at the computer, in metres.</summary>
        public float ComputerRadius { get; }

        /// <summary>Radius of the ring at the delivery place, in metres.</summary>
        public float DeliveryRadius { get; }

        /// <summary>Radius of the area in front of a shelf, in metres.</summary>
        public float ShelfRadius { get; }

        /// <summary>
        /// How much farther than the radius the shopkeeper has to go to leave, in metres. It keeps a spot from switching
        /// on and off at its edge.
        /// </summary>
        public float ExitMargin { get; }

        /// <summary>How long the shopkeeper stands still before the computer opens, in seconds.</summary>
        public float ComputerStillTime { get; }

        /// <summary>Returns the radius of a kind of spot, in metres.</summary>
        /// <exception cref="ArgumentOutOfRangeException">There is no such kind.</exception>
        /// <example><code>float radius = tuning.Radius(marker.Kind);</code></example>
        public float Radius(SpotKind kind) => kind switch
        {
            SpotKind.Counter => CounterRadius,
            SpotKind.Computer => ComputerRadius,
            SpotKind.Delivery => DeliveryRadius,
            SpotKind.Shelf => ShelfRadius,
            SpotKind.GiftMachine => ComputerRadius,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>
        /// Returns how long the shopkeeper stands still before a kind of spot starts, in seconds. 0 starts at once.
        /// </summary>
        /// <example><code>bool startsAtOnce = tuning.StillTime(spot.Kind) &lt;= 0f;</code></example>
        public float StillTime(SpotKind kind) => 
            kind == SpotKind.Computer || kind == SpotKind.GiftMachine ? ComputerStillTime : 0f;

        /// <summary>
        /// Returns how far apart the middles of two spots must be, so that nobody is in both, in metres.
        /// </summary>
        /// <example><code>bool isTooNear = distance &lt; tuning.MinDistance(first.Kind, second.Kind);</code></example>
        public float MinDistance(SpotKind first, SpotKind second) => Radius(first) + Radius(second) + 2f * ExitMargin;

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of
        /// the GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>InteractionTuning.Check(Read(), name, problems);</code></example>
        public static void Check(InteractionTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // The safe ranges are those of the GDD.
            check.Number("counter radius", tuning.CounterRadius, MinRadius, MaxRadius, 0.45f, 0.8f);
            check.Number("computer radius", tuning.ComputerRadius, MinRadius, MaxRadius, 0.4f, 0.7f);
            check.Number("delivery radius", tuning.DeliveryRadius, MinRadius, MaxRadius, 0.7f, 1.2f);
            check.Number("shelf radius", tuning.ShelfRadius, MinRadius, MaxRadius, 0.8f, 1.4f);
            check.Number("exit margin", tuning.ExitMargin, 0.01f, 0.5f, 0.05f, 0.2f);
            check.Number("computer still time", tuning.ComputerStillTime, 0f, 5f, 0.15f, 0.5f);
        }
    }
}
