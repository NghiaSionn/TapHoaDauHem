using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The numbers of the shop level. Immutable. Rules: design/gdd/shop-level.md, Tuning Knobs. A system may only use
    /// numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>int needed = tuning.Value.PointsFor(level);</code></example>
    public sealed class LevelTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public LevelTuning(
            int pointsPerUnit, int pointsPerErrand, int pointStep, int pointCap, int lastLevel, int helperLevel,
            int knockLevel, int pointsPerTicket, IReadOnlyList<int> boxLevels, int shelvesLevel, int ordersLevel,
            int litterLevel, int cleanerLevel)
        {
            PointsPerUnit = pointsPerUnit;
            PointsPerErrand = pointsPerErrand;
            PointStep = pointStep;
            PointCap = pointCap;
            LastLevel = lastLevel;
            HelperLevel = helperLevel;
            KnockLevel = knockLevel;
            PointsPerTicket = pointsPerTicket;
            BoxLevels = boxLevels;
            ShelvesLevel = shelvesLevel;
            OrdersLevel = ordersLevel;
            LitterLevel = litterLevel;
            CleanerLevel = cleanerLevel;
        }

        /// <summary>For each unit that is scanned.</summary>
        public int PointsPerUnit { get; }

        /// <summary>For each favour that is done.</summary>
        public int PointsPerErrand { get; }

        /// <summary>Each level takes so many points more than the one before.</summary>
        public int PointStep { get; }

        /// <summary>No level takes more points than this.</summary>
        public int PointCap { get; }

        /// <summary>The highest level.</summary>
        public int LastLevel { get; }

        /// <summary>The first helper comes at this level.</summary>
        public int HelperLevel { get; }

        /// <summary>From this level on people knock.</summary>
        public int KnockLevel { get; }

        /// <summary>At the last level so many points give a ticket for the gift machine.</summary>
        public int PointsPerTicket { get; }

        /// <summary>Each of these levels gives one old box, with goods in the packaging of long ago.</summary>
        public IReadOnlyList<int> BoxLevels { get; }

        /// <summary>From this level on somebody may fill the shelves.</summary>
        public int ShelvesLevel { get; }

        /// <summary>From this level on somebody may order goods.</summary>
        public int OrdersLevel { get; }

        /// <summary>From this level on guests drop litter.</summary>
        public int LitterLevel { get; }

        /// <summary>From this level on somebody may sweep the floor.</summary>
        public int CleanerLevel { get; }

        /// <summary>From this level on somebody may do this work.</summary>
        /// <example><code>int level = tuning.LevelFor(HelperRole.Shelves);</code></example>
        public int LevelFor(HelperRole role) => role switch
        {
            HelperRole.Counter => HelperLevel,
            HelperRole.Shelves => ShelvesLevel,
            HelperRole.Orders => OrdersLevel,
            HelperRole.Floor => CleanerLevel,
            _ => 1,
        };

        /// <summary>How many old boxes a shop of this level has got.</summary>
        /// <example><code>int count = tuning.BoxesAt(3);</code></example>
        public int BoxesAt(int level)
        {
            int count = 0;
            for (int i = 0; i < BoxLevels.Count; i++)
            {
                if (BoxLevels[i] <= level) count++;
            }

            return count;
        }

        /// <summary>Points from this level to the next one. At the last level: to the next ticket.</summary>
        /// <example><code>int needed = tuning.PointsFor(1); // 50</code></example>
        public int PointsFor(int level) =>
            level >= LastLevel ? PointsPerTicket : System.Math.Min(PointStep * level, PointCap);

        /// <summary>Adds an error for each number that breaks a rule, and a warning outside the safe range of the GDD.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>LevelTuning.Check(Read(), name, problems);</code></example>
        public static void Check(LevelTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("points per unit", tuning.PointsPerUnit, 0f, 100f, 1f, 3f);
            check.Number("points per errand", tuning.PointsPerErrand, 0f, 1000f, 5f, 30f);

            // Zero would never stop going up.
            check.Number("point step", tuning.PointStep, 1f, 10000f, 25f, 100f);
            check.Number("point cap", tuning.PointCap, 1f, 100000f, 200f, 1000f);
            check.Number("last level", tuning.LastLevel, 1f, 100f, 8f, 20f);
            check.Number("helper level", tuning.HelperLevel, 1f, 100f, 3f, 8f);
            check.Number("knock level", tuning.KnockLevel, 1f, 100f, 3f, 10f);
            check.Number("shelves level", tuning.ShelvesLevel, 1f, 100f, 4f, 10f);
            check.Number("orders level", tuning.OrdersLevel, 1f, 100f, 5f, 12f);
            check.Number("litter level", tuning.LitterLevel, 1f, 100f, 2f, 6f);
            check.Number("cleaner level", tuning.CleanerLevel, 1f, 100f, 6f, 10f);
            check.Number("points per ticket", tuning.PointsPerTicket, 1f, 100000f, 200f, 1000f);
            for (int i = 0; i < tuning.BoxLevels.Count; i++)
            {
                check.Number("box level " + i, tuning.BoxLevels[i], 2f, tuning.LastLevel, 2f, tuning.LastLevel);
            }
        }
    }
}
