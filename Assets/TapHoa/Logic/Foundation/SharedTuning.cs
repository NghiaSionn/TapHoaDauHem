using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Balance numbers that two or more systems read. Immutable. Rules: ADR-0003, section 1; ADR-0005, section 2.
    /// Systems may only use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>bool isFull = ownedCount >= shared.Value.MaxOwnedDecor;</code></example>
    public sealed class SharedTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        /// <example><code>
        /// var tuning = new SharedTuning(newHearts: 10, heartMoveCells: 2, decorPathCost: 3, pathClearance: 0.5f,
        ///     maxOwnedDecor: 150);
        /// </code></example>
        public SharedTuning(
            int newHearts, int heartMoveCells, int decorPathCost, float pathClearance, int maxOwnedDecor)
        {
            NewHearts = newHearts;
            HeartMoveCells = heartMoveCells;
            DecorPathCost = decorPathCost;
            PathClearance = pathClearance;
            MaxOwnedDecor = maxOwnedDecor;
        }

        /// <summary>Hearts customers may still give a piece of decor that was just placed.</summary>
        public int NewHearts { get; }

        /// <summary>A piece moved this many cells or more is new again.</summary>
        public int HeartMoveCells { get; }

        /// <summary>Extra cost, in cells, of walking through a standing piece of decor. 0 walks straight through.</summary>
        public int DecorPathCost { get; }

        /// <summary>Width of the free strip a straight walk needs, in metres.</summary>
        public float PathClearance { get; }

        /// <summary>The most pieces of decor the player may own, placed and in the tray together.</summary>
        public int MaxOwnedDecor { get; }

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of
        /// its GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>SharedTuning.Check(Read(), name, problems);</code></example>
        public static void Check(SharedTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // Safe ranges: Tuning Knobs of design/gdd/customers.md and design/gdd/shop-layout.md. Change them
            // together. The outer ranges only keep out numbers that break the path search or the save file.
            check.Number("new hearts", tuning.NewHearts, 1f, 99f, 1f, 15f);
            check.Number("heart move cells", tuning.HeartMoveCells, 1f, 16f, 1f, 4f);
            check.Number("decor path cost", tuning.DecorPathCost, 0f, 100f, 0f, 8f);
            check.Number("path clearance", tuning.PathClearance, 0f, 0.75f, 0.3f, 0.7f);
            check.Number("max owned decor", tuning.MaxOwnedDecor, 1f, 1000f, 80f, 200f);
        }
    }
}
