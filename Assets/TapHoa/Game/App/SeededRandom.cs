using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Game.App
{
    /// <summary>
    /// The game's <see cref="IRandom"/>. Each object keeps its own state, so two objects never affect each other.
    /// Not thread-safe. Allocates nothing after construction.
    /// </summary>
    /// <example><code>IRandom random = new SeededRandom(seed);</code></example>
    public sealed class SeededRandom : IRandom
    {
        // The largest float below 1.
        private const float LargestBelowOne = 0.99999994f;

        private readonly Random _random;

        /// <summary>Starts the sequence that belongs to <paramref name="seed"/>.</summary>
        public SeededRandom(int seed)
        {
            _random = new Random(seed);
        }

        /// <inheritdoc/>
        public float Next01() => ToFloatBelowOne(_random.NextDouble());

        /// <inheritdoc/>
        public int Range(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);

        /// <summary>
        /// Converts a double in [0, 1) to a float in [0, 1). A plain cast rounds the highest values up to 1.
        /// Thread-safe, allocates nothing.
        /// </summary>
        /// <example><code>float value = SeededRandom.ToFloatBelowOne(0.5);</code></example>
        public static float ToFloatBelowOne(double value) => Math.Min((float)value, LargestBelowOne);
    }
}
