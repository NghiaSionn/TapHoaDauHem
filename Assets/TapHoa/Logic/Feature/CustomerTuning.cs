using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Balance numbers of the customers. Immutable. Rules: design/gdd/customers.md, Tuning Knobs. A system may only use
    /// numbers that <see cref="Check"/> found no error in. The length of the queue is not here: the map has one spot for
    /// each place.
    /// </summary>
    /// <example><code>double nextAt = clock.GameTime + tuning.Value.GapMin;</code></example>
    public sealed class CustomerTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public CustomerTuning(
            float gapMin, float gapMax, float nightFactor, int maxCustomers, float firstSpawn, int maxWants,
            float stayChance, float pickTime, float shrugTime, int maxShrugs, float walkSpeed, float heartRadius,
            float heartTime, int heartsPerVisit, float waveTime, float happyTime, float stepAside, float spawnSpread,
            float pickSpread, float stepsPerSecond, float turnRate, float busyWeight = 3f)
        {
            GapMin = gapMin;
            GapMax = gapMax;
            NightFactor = nightFactor;
            MaxCustomers = maxCustomers;
            FirstSpawn = firstSpawn;
            MaxWants = maxWants;
            StayChance = stayChance;
            PickTime = pickTime;
            ShrugTime = shrugTime;
            MaxShrugs = maxShrugs;
            WalkSpeed = walkSpeed;
            HeartRadius = heartRadius;
            HeartTime = heartTime;
            HeartsPerVisit = heartsPerVisit;
            WaveTime = waveTime;
            HappyTime = happyTime;
            StepAside = stepAside;
            SpawnSpread = spawnSpread;
            PickSpread = pickSpread;
            StepsPerSecond = stepsPerSecond;
            TurnRate = turnRate;
            BusyWeight = busyWeight;
        }

        /// <summary>Least seconds of game time between two customers by day.</summary>
        public float GapMin { get; }

        /// <summary>Most seconds of game time between two customers by day.</summary>
        public float GapMax { get; }

        /// <summary>The gap is this many times longer at night.</summary>
        public float NightFactor { get; }

        /// <summary>No more customers than this in the shop and in the alley.</summary>
        public int MaxCustomers { get; }

        /// <summary>Seconds of game time from loading to the first customer.</summary>
        public float FirstSpawn { get; }

        /// <summary>A customer wants 1 to this many units. The hands show three at most.</summary>
        public int MaxWants { get; }

        /// <summary>Chance to take the next unit from the same shelf, 0 to 1.</summary>
        public float StayChance { get; }

        /// <summary>Seconds a customer stands after taking a unit.</summary>
        public float PickTime { get; }

        /// <summary>Seconds of a shrug at an empty shelf.</summary>
        public float ShrugTime { get; }

        /// <summary>After this many shrugs a customer looks no further.</summary>
        public int MaxShrugs { get; }

        /// <summary>Metres per second.</summary>
        public float WalkSpeed { get; }

        /// <summary>A new piece of decor nearer than this gets a heart. Metres.</summary>
        public float HeartRadius { get; }

        /// <summary>Seconds a customer looks at the piece before the heart rises.</summary>
        public float HeartTime { get; }

        /// <summary>Most hearts from one customer in one visit.</summary>
        public int HeartsPerVisit { get; }

        /// <summary>Seconds a customer waves who leaves without goods.</summary>
        public float WaveTime { get; }

        /// <summary>Seconds a customer is happy after paying.</summary>
        public float HappyTime { get; }

        /// <summary>How far that customer steps out of the queue. Metres.</summary>
        public float StepAside { get; }

        /// <summary>A customer appears at most this far beside the alley point. Metres.</summary>
        public float SpawnSpread { get; }

        /// <summary>A customer stands at most this far beside the pick spot of a shelf. Metres.</summary>
        public float PickSpread { get; }

        /// <summary>Steps per second while walking. Only for the picture.</summary>
        public float StepsPerSecond { get; }

        /// <summary>How fast a customer turns. Degrees per second. Only for the picture.</summary>
        public float TurnRate { get; }

        /// <summary>How much more a shelf pulls while its goods are wanted. 1 is no difference.</summary>
        public float BusyWeight { get; }

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of
        /// the GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>CustomerTuning.Check(Read(), name, problems);</code></example>
        public static void Check(CustomerTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("gap min", tuning.GapMin, 0.1f, 120f, 3f, 15f);
            check.Number("gap max", tuning.GapMax, 0.1f, 120f, 3f, 15f);
            check.Number("night factor", tuning.NightFactor, 0.1f, 10f, 1.2f, 3f);
            check.Number("max customers", tuning.MaxCustomers, 1f, 10f, 5f, 10f);
            check.Number("first spawn", tuning.FirstSpawn, 0f, 60f, 2f, 10f);
            check.Number("max wants", tuning.MaxWants, 1f, 3f);
            check.Number("stay chance", tuning.StayChance, 0f, 1f, 0f, 0.8f);
            check.Number("pick time", tuning.PickTime, 0f, 10f, 0.4f, 1.5f);
            check.Number("shrug time", tuning.ShrugTime, 0f, 10f, 0.5f, 1.5f);
            check.Number("max shrugs", tuning.MaxShrugs, 1f, 10f, 1f, 3f);
            check.Number("walk speed", tuning.WalkSpeed, 0.1f, 10f, 1.2f, 2.2f);
            check.Number("heart radius", tuning.HeartRadius, 0f, 10f, 1f, 2.5f);
            check.Number("heart time", tuning.HeartTime, 0f, 10f, 0.4f, 1f);
            check.Number("hearts per visit", tuning.HeartsPerVisit, 0f, 10f, 1f, 2f);
            check.Number("wave time", tuning.WaveTime, 0f, 10f);
            check.Number("happy time", tuning.HappyTime, 0f, 10f);
            check.Number("step aside", tuning.StepAside, 0f, 3f);
            check.Number("spawn spread", tuning.SpawnSpread, 0f, 2f);
            check.Number("pick spread", tuning.PickSpread, 0f, 1f);
            check.Number("steps per second", tuning.StepsPerSecond, 0f, 10f);
            check.Number("turn rate", tuning.TurnRate, 1f, 10000f);
            check.Number("busy weight", tuning.BusyWeight, 1f, 20f, 1.5f, 5f);

            if (tuning.GapMax < tuning.GapMin)
            {
                problems.Add(new DataProblem(Severity.Error, source, "gap max is less than gap min"));
            }
        }
    }
}
