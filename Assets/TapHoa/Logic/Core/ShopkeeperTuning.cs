using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The numbers of the shopkeeper and the joystick. Immutable. Rules: design/gdd/shopkeeper-control.md, Tuning
    /// Knobs. Systems may only use numbers that <see cref="Check"/> found no error in and that went through
    /// <see cref="Repair"/>.
    /// </summary>
    /// <example><code>float speed = tuning.Value.MaxSpeed * shopkeeper.SpeedFactor;</code></example>
    public sealed class ShopkeeperTuning
    {
        // Limits of the formulas in the GDD, not balance values: they keep out a division by zero.
        private const float MinTiltRange = 0.1f;
        private const float MinTime = 0.01f;

        /// <summary>Copies the numbers. Nothing is checked or repaired here.</summary>
        /// <example><code>
        /// var tuning = new ShopkeeperTuning(maxSpeed: 3.6f, stickRadius: 56f, edgeGuard: 16f, deadZone: 0.1f,
        ///     fullTilt: 0.5f, accelTime: 0.08f, stopTime: 0.06f, turnRate: 720f, stepHzMin: 2.2f,
        ///     stepHzMax: 3.4f, bodyRadius: 0.3f, squashAmount: 0.08f, squashTime: 0.15f);
        /// </code></example>
        public ShopkeeperTuning(
            float maxSpeed, float stickRadius, float edgeGuard, float deadZone, float fullTilt, float accelTime,
            float stopTime, float turnRate, float stepHzMin, float stepHzMax, float bodyRadius, float squashAmount,
            float squashTime)
        {
            MaxSpeed = maxSpeed;
            StickRadius = stickRadius;
            EdgeGuard = edgeGuard;
            DeadZone = deadZone;
            FullTilt = fullTilt;
            AccelTime = accelTime;
            StopTime = stopTime;
            TurnRate = turnRate;
            StepHzMin = stepHzMin;
            StepHzMax = stepHzMax;
            BodyRadius = bodyRadius;
            SquashAmount = squashAmount;
            SquashTime = squashTime;
        }

        /// <summary>Top speed, in metres per second.</summary>
        public float MaxSpeed { get; }

        /// <summary>How far the knob goes from the middle of the joystick, in dp.</summary>
        public float StickRadius { get; }

        /// <summary>Height of the strip at the bottom of the safe area that takes no touch, in dp.</summary>
        public float EdgeGuard { get; }

        /// <summary>The shopkeeper stands still up to this tilt, 0 to 1.</summary>
        public float DeadZone { get; }

        /// <summary>The tilt that gives top speed, 0 to 1.</summary>
        public float FullTilt { get; }

        /// <summary>Seconds from standing to top speed.</summary>
        public float AccelTime { get; }

        /// <summary>Seconds from top speed to standing.</summary>
        public float StopTime { get; }

        /// <summary>How fast the shopkeeper turns, in degrees per second.</summary>
        public float TurnRate { get; }

        /// <summary>Steps per second at the slowest walk.</summary>
        public float StepHzMin { get; }

        /// <summary>Steps per second at top speed.</summary>
        public float StepHzMax { get; }

        /// <summary>Radius of the shopkeeper on the floor, in metres.</summary>
        public float BodyRadius { get; }

        /// <summary>How much lower the body gets when it stops, as a part of its height.</summary>
        public float SquashAmount { get; }

        /// <summary>Seconds that the squash takes.</summary>
        public float SquashTime { get; }

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of the
        /// GDD or that <see cref="Repair"/> will change.
        /// </summary>
        /// <param name="tuning">The numbers as they were typed, before the repair.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>ShopkeeperTuning.Check(ReadAsTyped(), name, problems);</code></example>
        public static void Check(ShopkeeperTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // The ranges of the GDD: Formulas for the outer ones, Tuning Knobs for the safe ones. Change them
            // together.
            check.Number("max speed", tuning.MaxSpeed, 2.5f, 5f, 2.8f, 4.5f);
            check.Number("stick radius", tuning.StickRadius, 40f, 80f, 44f, 72f);
            check.Number("edge guard", tuning.EdgeGuard, 0f, 32f);
            check.Number("dead zone", tuning.DeadZone, 0.05f, 0.25f, 0.05f, 0.2f);
            check.Number("turn rate", tuning.TurnRate, 360f, 1440f, 480f, 1080f);
            check.Number("slowest steps", tuning.StepHzMin, 1.5f, 3f, 1.8f, 3f);
            check.Number("fastest steps", tuning.StepHzMax, 2.5f, 4.5f, 2.8f, 4.2f);

            if (tuning.StepHzMin > tuning.StepHzMax)
            {
                problems.Add(new DataProblem(
                    Severity.Error, source, "slowest steps are faster than the fastest steps"));
            }

            // Over 0.35 m the shopkeeper would not fit through a lane of one cell (ADR-0008, section 1).
            check.Number("body radius", tuning.BodyRadius, 0.05f, 0.35f, 0.2f, 0.35f);
            check.Number("squash amount", tuning.SquashAmount, 0f, 0.5f, 0.04f, 0.12f);

            var repair = new RepairCheck(check, source, problems);
            repair.Number("full tilt", tuning.FullTilt, tuning.DeadZone + MinTiltRange, 1f, 0f, 0.8f);
            repair.Number("acceleration time", tuning.AccelTime, MinTime, 0.3f, 0.04f, 0.2f);
            repair.Number("stop time", tuning.StopTime, MinTime, 0.3f, 0.03f, 0.15f);
            repair.Number("squash time", tuning.SquashTime, MinTime, 1f, 0.05f, 0.5f);
        }

        /// <summary>
        /// Returns the numbers with every one raised that would divide by zero: the full tilt to at least 0.1 over the
        /// dead zone, the times to at least 0.01 seconds. <see cref="Check"/> has a warning for each.
        /// </summary>
        /// <example><code>return ShopkeeperTuning.Repair(ReadAsTyped());</code></example>
        public static ShopkeeperTuning Repair(ShopkeeperTuning typed) => new ShopkeeperTuning(
            typed.MaxSpeed, typed.StickRadius, typed.EdgeGuard, typed.DeadZone,
            Math.Max(typed.FullTilt, typed.DeadZone + MinTiltRange),
            Math.Max(typed.AccelTime, MinTime), Math.Max(typed.StopTime, MinTime),
            typed.TurnRate, typed.StepHzMin, typed.StepHzMax, typed.BodyRadius, typed.SquashAmount,
            Math.Max(typed.SquashTime, MinTime));

        // A number that is too low is not an error here, because Repair raises it.
        private readonly struct RepairCheck
        {
            private readonly RangeCheck _check;
            private readonly string _source;
            private readonly List<DataProblem> _problems;

            public RepairCheck(RangeCheck check, string source, List<DataProblem> problems)
            {
                _check = check;
                _source = source;
                _problems = problems;
            }

            public void Number(string label, float value, float min, float max, float safeMin, float safeMax)
            {
                if (value < min)
                {
                    _problems.Add(new DataProblem(
                        Severity.Warning, _source, $"{label} is too low, the game uses {min}"));
                    return;
                }

                _check.Number(label, value, min, max, Math.Max(min, safeMin), safeMax);
            }
        }
    }
}
