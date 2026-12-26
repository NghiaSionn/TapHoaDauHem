using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Numbers of the thief. Immutable. Rules: design/gdd/thief.md, Tuning Knobs. A system may only use numbers that
    /// <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>bool comes = random.Next01() &lt; tuning.Value.Chance;</code></example>
    public sealed class ThiefTuning
    {
        /// <summary>The most units that one thief can ever carry.</summary>
        public const int MaxUnits = 4;

        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        /// <param name="guards">IDs of the decor that watches the shop.</param>
        public ThiefTuning(
            int level, float chance, float latest, int units, float sneakSpeed, float runSpeed, float lookTime,
            float guardTime, float takeTime, float catchRadius, float caughtTime, int sorryMoney,
            IReadOnlyList<string> guards)
        {
            Level = level;
            Chance = chance;
            Latest = latest;
            Units = units;
            SneakSpeed = sneakSpeed;
            RunSpeed = runSpeed;
            LookTime = lookTime;
            GuardTime = guardTime;
            TakeTime = takeTime;
            CatchRadius = catchRadius;
            CaughtTime = caughtTime;
            SorryMoney = sorryMoney;
            Guards = guards;
        }

        /// <summary>From this level of the shop on a thief may come.</summary>
        public int Level { get; }

        /// <summary>How likely one comes in a night, 0 to 1.</summary>
        public float Chance { get; }

        /// <summary>The latest moment, from the beginning of the night. Seconds of game time.</summary>
        public float Latest { get; }

        /// <summary>So many units a thief wants when nothing watches the shop.</summary>
        public int Units { get; }

        /// <summary>On the way in. Metres per second.</summary>
        public float SneakSpeed { get; }

        /// <summary>On the way out. Slower than the shopkeeper. Metres per second.</summary>
        public float RunSpeed { get; }

        /// <summary>The thief looks around so long before the first unit. Seconds.</summary>
        public float LookTime { get; }

        /// <summary>Each guard makes that so much longer. Seconds.</summary>
        public float GuardTime { get; }

        /// <summary>For each unit. Seconds.</summary>
        public float TakeTime { get; }

        /// <summary>How near the shopkeeper must come. Metres.</summary>
        public float CatchRadius { get; }

        /// <summary>A caught thief says sorry for so long. Seconds.</summary>
        public float CaughtTime { get; }

        /// <summary>What a caught thief leaves, in thousands of dong.</summary>
        public int SorryMoney { get; }

        /// <summary>IDs of the decor that watches the shop. Two of the same count once.</summary>
        public IReadOnlyList<string> Guards { get; }

        /// <summary>Adds an error for a number that breaks a rule, and a warning for one outside the safe range.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>ThiefTuning.Check(Read(), name, problems);</code></example>
        public static void Check(ThiefTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("level", tuning.Level, 1f, 100f, 5f, 9f);
            check.Number("chance", tuning.Chance, 0f, 1f, 0.3f, 0.8f);
            check.Number("latest", tuning.Latest, 0f, 3600f, 10f, 60f);
            check.Number("units", tuning.Units, 1f, MaxUnits, 2f, 4f);
            check.Number("sneak speed", tuning.SneakSpeed, 0.1f, 10f, 0.9f, 1.6f);
            check.Number("run speed", tuning.RunSpeed, 0.1f, 10f, 2f, 3.2f);
            check.Number("look time", tuning.LookTime, 0f, 60f, 1f, 3f);
            check.Number("guard time", tuning.GuardTime, 0f, 60f, 0.5f, 3f);
            check.Number("take time", tuning.TakeTime, 0.1f, 60f, 0.5f, 1.5f);
            check.Number("catch radius", tuning.CatchRadius, 0.1f, 5f, 0.6f, 1.2f);
            check.Number("caught time", tuning.CaughtTime, 0.1f, 60f, 1f, 2.5f);
            check.Number("sorry money", tuning.SorryMoney, 0f, 100000f, 5f, 30f);
        }
    }
}
