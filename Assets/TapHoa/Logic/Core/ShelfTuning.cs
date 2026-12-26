using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Balance numbers of the shelves. Immutable. Rules: design/gdd/shelves.md, Tuning Knobs. The shelves may only use
    /// numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>bool isLow = shelf.OnShelf &lt; tuning.Value.LowStock;</code></example>
    public sealed class ShelfTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        /// <example><code>
        /// var tuning = new ShelfTuning(capacity: 12, slotsPerRow: 6, lowStock: 3, startStock: 3);
        /// </code></example>
        public ShelfTuning(
            int capacity, int slotsPerRow, int lowStock, int startStock, float iceMore = 0.5f, float hangPull = 1.5f,
            float jarMore = 0.25f, float freezerMore = 0.6f)
        {
            Capacity = capacity;
            SlotsPerRow = slotsPerRow;
            LowStock = lowStock;
            StartStock = startStock;
            IceMore = iceMore;
            HangPull = hangPull;
            JarMore = jarMore;
            FreezerMore = freezerMore;
        }

        /// <summary>Units that fit on one shelf. The model must have a place for each one.</summary>
        public int Capacity { get; }

        /// <summary>Units side by side on one board.</summary>
        public int SlotsPerRow { get; }

        /// <summary>With fewer units than this the shelf is low.</summary>
        public int LowStock { get; }

        /// <summary>Units on each shelf of a new shop.</summary>
        public int StartStock { get; }

        /// <summary>A guest who has enough takes one more cold drink so often, 0 to 1.</summary>
        public float IceMore { get; }

        /// <summary>Goods that hang pull guests so many times as much.</summary>
        public float HangPull { get; }

        /// <summary>A guest takes a sweet on the way to the counter so often, 0 to 1.</summary>
        public float JarMore { get; }

        /// <summary>A guest who has enough takes one more ice cream so often, 0 to 1.</summary>
        public float FreezerMore { get; }

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of
        /// the GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>ShelfTuning.Check(Read(), name, problems);</code></example>
        public static void Check(ShelfTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // The safe ranges are those of the GDD. The outer ones only keep out numbers that make no sense.
            check.Number("shelf capacity", tuning.Capacity, 1f, 48f, 6f, 24f);
            check.Number("slots per row", tuning.SlotsPerRow, 1f, 12f, 4f, 8f);
            check.Number("low stock", tuning.LowStock, 1f, 48f, 2f, 4f);
            check.Number("start stock", tuning.StartStock, 0f, 48f, 0f, 6f);
            check.Number("ice more", tuning.IceMore, 0f, 1f, 0.2f, 0.8f);
            check.Number("hang pull", tuning.HangPull, 1f, 10f, 1.2f, 2f);
            check.Number("jar more", tuning.JarMore, 0f, 1f, 0.1f, 0.5f);
            check.Number("freezer more", tuning.FreezerMore, 0f, 1f, 0.2f, 0.8f);

            if (tuning.SlotsPerRow > 0 && tuning.Capacity % tuning.SlotsPerRow != 0)
            {
                Error("the last row of a shelf is not full: slots per row must divide shelf capacity");
            }

            if (tuning.LowStock > tuning.Capacity) Error("low stock is more than shelf capacity");
            if (tuning.StartStock > tuning.Capacity) Error("start stock is more than shelf capacity");

            void Error(string message) => problems.Add(new DataProblem(Severity.Error, source, message));
        }
    }
}
