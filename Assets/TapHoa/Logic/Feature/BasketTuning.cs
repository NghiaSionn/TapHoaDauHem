using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Numbers of the shopping baskets. design/gdd/baskets.md, Tuning Knobs.</summary>
    /// <example><code>int left = tuning.PerStack - used;</code></example>
    public sealed class BasketTuning
    {
        /// <summary>The most units that a basket has a place for on the screen.</summary>
        public const int MostRoom = 6;

        /// <summary>Takes the numbers as they are.</summary>
        public BasketTuning(string stackDecor, int perStack, float chance, float takeTime, int extraWants, int room)
        {
            StackDecor = stackDecor;
            PerStack = perStack;
            Chance = chance;
            TakeTime = takeTime;
            ExtraWants = extraWants;
            Room = room;
        }

        /// <summary>The decor that is a stack of baskets.</summary>
        public string StackDecor { get; }

        /// <summary>So many guests can have a basket of one stack at the same time.</summary>
        public int PerStack { get; }

        /// <summary>How likely a guest takes a free basket, 0 to 1.</summary>
        public float Chance { get; }

        /// <summary>How long a guest stands at the stack, in seconds of play.</summary>
        public float TakeTime { get; }

        /// <summary>A guest with a basket wants 1 up to so many units more.</summary>
        public int ExtraWants { get; }

        /// <summary>The most units in a basket.</summary>
        public int Room { get; }

        /// <summary>Reports numbers outside the ranges of the GDD.</summary>
        /// <example><code>BasketTuning.Check(tuning, "BasketTuning", problems);</code></example>
        public static void Check(BasketTuning tuning, string source, List<DataProblem> problems)
        {
            if (string.IsNullOrEmpty(tuning.StackDecor))
            {
                problems.Add(new DataProblem(Severity.Error, source, "needs the decor that is a stack of baskets"));
            }

            var check = new RangeCheck(source, problems);
            check.Number("per stack", tuning.PerStack, 1f, 20f, 2f, 8f);
            check.Number("chance", tuning.Chance, 0f, 1f, 0.3f, 0.9f);
            check.Number("take time", tuning.TakeTime, 0f, 10f, 0.3f, 1f);
            check.Number("extra wants", tuning.ExtraWants, 1f, MostRoom, 1f, 3f);
            check.Number("room", tuning.Room, 3f, MostRoom, 4f, MostRoom);
        }
    }
}
