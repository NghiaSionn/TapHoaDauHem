using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>
    /// An <see cref="IRandom"/> that says what the test wrote down. With nothing written it says
    /// <see cref="Value"/>, and for a range the lowest number.
    /// </summary>
    /// <example><code>random.Picks.Enqueue(2);</code></example>
    public sealed class ScriptedRandom : IRandom
    {
        /// <summary>What <see cref="Next01"/> returns.</summary>
        public float Value { get; set; } = 0.5f;

        /// <summary>What <see cref="Range"/> returns, one after the other.</summary>
        public Queue<int> Picks { get; } = new Queue<int>();

        /// <inheritdoc/>
        public float Next01() => Value;

        /// <inheritdoc/>
        public int Range(int minInclusive, int maxExclusive)
        {
            int pick = Picks.Count > 0 ? Picks.Dequeue() : minInclusive;
            if (pick < minInclusive || pick >= maxExclusive)
            {
                throw new InvalidOperationException($"The test wrote {pick}, but it must be {minInclusive} to {maxExclusive - 1}");
            }

            return pick;
        }
    }
}
