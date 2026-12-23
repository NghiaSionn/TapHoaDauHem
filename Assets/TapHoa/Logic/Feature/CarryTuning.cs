using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Balance numbers of carrying boxes. Immutable. Rules: design/gdd/carry-stock.md, Tuning Knobs. A system may only
    /// use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>bool hasRoom = stack.Boxes.Count &lt; tuning.Value.MaxCarry;</code></example>
    public sealed class CarryTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public CarryTuning(
            int maxCarry, float pickRadius, float stockInterval, float returnInterval, float foldTime, float carryHeight,
            float boxFullHeight, float boxBase)
        {
            MaxCarry = maxCarry;
            PickRadius = pickRadius;
            StockInterval = stockInterval;
            ReturnInterval = returnInterval;
            FoldTime = foldTime;
            CarryHeight = carryHeight;
            BoxFullHeight = boxFullHeight;
            BoxBase = boxBase;
        }

        /// <summary>Boxes the shopkeeper can hold.</summary>
        public int MaxCarry { get; }

        /// <summary>A box nearer than this to the shopkeeper is picked up. Metres.</summary>
        public float PickRadius { get; }

        /// <summary>Seconds of game time between two units that go to a shelf.</summary>
        public float StockInterval { get; }

        /// <summary>Seconds of game time between two boxes that go back to the door.</summary>
        public float ReturnInterval { get; }

        /// <summary>Seconds an empty box needs to fold and disappear.</summary>
        public float FoldTime { get; }

        /// <summary>Height of the bottom of the lowest box in the hands. Metres.</summary>
        public float CarryHeight { get; }

        /// <summary>The part of a full box that gets lower with each unit. Metres.</summary>
        public float BoxFullHeight { get; }

        /// <summary>The part of a box that stays until it is empty. Metres.</summary>
        public float BoxBase { get; }

        /// <summary>Returns how high a box is.</summary>
        /// <param name="count">Units in it. More than a full box looks like a full one.</param>
        /// <param name="unitsPerBox">Units in a full box.</param>
        /// <example><code>float height = tuning.Value.BoxHeight(3, 6); // 0.22</code></example>
        public float BoxHeight(int count, int unitsPerBox) =>
            BoxFullHeight * (count < unitsPerBox ? (float)count / unitsPerBox : 1f) + BoxBase;

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of
        /// the GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>CarryTuning.Check(Read(), name, problems);</code></example>
        public static void Check(CarryTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // An interval of 0 would never let a frame end.
            check.Number("max carry", tuning.MaxCarry, 1f, 5f, 1f, 3f);
            check.Number("pick radius", tuning.PickRadius, 0.1f, 1f, 0.3f, 0.55f);
            check.Number("stock interval", tuning.StockInterval, 0.02f, 2f, 0.08f, 0.25f);
            check.Number("return interval", tuning.ReturnInterval, 0.02f, 2f);
            check.Number("fold time", tuning.FoldTime, 0f, 2f, 0.2f, 0.5f);
            check.Number("carry height", tuning.CarryHeight, 0f, 2f, 0.45f, 0.65f);
            check.Number("box full height", tuning.BoxFullHeight, 0.05f, 1f, 0.28f, 0.44f);
            check.Number("box base", tuning.BoxBase, 0.005f, 0.5f, 0.02f, 0.06f);
        }
    }
}
