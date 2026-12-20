using System;
using System.Collections.Generic;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>A small tuning asset for tests. File and class share a name, so it can be saved on disk.</summary>
    /// <example><code>var asset = ScriptableObject.CreateInstance&lt;SampleTuningAsset&gt;();</code></example>
    public sealed class SampleTuningAsset : TuningAsset<SampleTuning>
    {
        [SerializeField, Tooltip("Coins.")]
        private int _price = 10;

        [SerializeField, Tooltip("Seconds.")]
        private float _delay = 1.5f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => SampleTuning.Check(_price, name, problems);

        /// <inheritdoc/>
        public override SampleTuning Read() => new SampleTuning(_price, _delay);
    }

    /// <summary>The immutable numbers of <see cref="SampleTuningAsset"/>.</summary>
    public sealed class SampleTuning
    {
        /// <summary>A lower price is an error.</summary>
        public const int MinPrice = 1;

        /// <summary>A higher price is a warning.</summary>
        public const int MaxUsualPrice = 100;

        /// <summary>Throws for a price that breaks the rule, so reading bad numbers fails the test.</summary>
        public SampleTuning(int price, float delay)
        {
            if (price < MinPrice)
            {
                throw new ArgumentOutOfRangeException(nameof(price));
            }

            Price = price;
            Delay = delay;
        }

        /// <summary>Coins.</summary>
        public int Price { get; }

        /// <summary>Seconds.</summary>
        public float Delay { get; }

        /// <summary>Adds an error for a price that is too low and a warning for one that is unusually high.</summary>
        public static void Check(int price, string source, List<DataProblem> problems)
        {
            if (price < MinPrice)
            {
                problems.Add(new DataProblem(Severity.Error, source, "price is too low"));
            }
            else if (price > MaxUsualPrice)
            {
                problems.Add(new DataProblem(Severity.Warning, source, "price is unusually high"));
            }
        }
    }
}
