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
        ///     maxOwnedDecor: 150, decorTransitionTime: 0.5f, trayHeight: 112f, flyTime: 0.25f, dragThreshold: 12f);
        /// </code></example>
        public SharedTuning(
            int newHearts, int heartMoveCells, int decorPathCost, float pathClearance, int maxOwnedDecor,
            float decorTransitionTime, float trayHeight, float flyTime, float dragThreshold)
        {
            NewHearts = newHearts;
            HeartMoveCells = heartMoveCells;
            DecorPathCost = decorPathCost;
            PathClearance = pathClearance;
            MaxOwnedDecor = maxOwnedDecor;
            DecorTransitionTime = decorTransitionTime;
            TrayHeight = trayHeight;
            FlyTime = flyTime;
            DragThreshold = dragThreshold;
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

        /// <summary>Seconds that the camera and the light take to change to the decorate mode and back.</summary>
        public float DecorTransitionTime { get; }

        /// <summary>Height of the tray at the bottom of the decorate mode, in dp.</summary>
        public float TrayHeight { get; }

        /// <summary>Seconds that one unit flies from a box to its slot on a shelf.</summary>
        public float FlyTime { get; }

        /// <summary>A finger that went farther than this drags, one that did not taps. In dp.</summary>
        public float DragThreshold { get; }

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

            // Safe ranges: Tuning Knobs of customers.md, shop-layout.md, camera-hud.md, carry-stock.md and
            // decorate-mode.md in design/gdd.
            // Change them together. The GDD fixes the tray at 112 dp: a slot needs 72, and over 160 the map gets less than
            // half of a phone. The outer ranges only keep out numbers that break the path search, the save file or the
            // decorate view.
            check.Number("new hearts", tuning.NewHearts, 1f, 99f, 1f, 15f);
            check.Number("heart move cells", tuning.HeartMoveCells, 1f, 16f, 1f, 4f);
            check.Number("decor path cost", tuning.DecorPathCost, 0f, 100f, 0f, 8f);
            check.Number("path clearance", tuning.PathClearance, 0f, 0.75f, 0.3f, 0.7f);
            check.Number("max owned decor", tuning.MaxOwnedDecor, 1f, 1000f, 80f, 200f);
            check.Number("decor transition time", tuning.DecorTransitionTime, 0f, 2f, 0.3f, 0.8f);
            check.Number("tray height", tuning.TrayHeight, 0f, 200f, 72f, 160f);
            check.Number("drag threshold", tuning.DragThreshold, 1f, 100f, 8f, 20f);
            check.Number("fly time", tuning.FlyTime, 0f, 2f, 0.15f, 0.4f);
        }
    }
}
