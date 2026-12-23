using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="ITuned{T}"/> whose numbers the test sets.</summary>
    /// <example><code>var tuning = new FakeTuned&lt;MoneyTuning&gt;(new MoneyTuning(60));</code></example>
    public sealed class FakeTuned<T> : ITuned<T> where T : class
    {
        public FakeTuned(T value)
        {
            Value = value;
        }

        /// <inheritdoc/>
        public T Value { get; set; }
    }
}
