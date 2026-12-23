using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="IStockSource"/> that reports one count for each ID it was given.</summary>
    /// <example><code>var door = new FakeStockSource(("good_noodle", 6));</code></example>
    public sealed class FakeStockSource : IStockSource
    {
        public FakeStockSource(params (string Id, int Count)[] stock)
        {
            Stock = stock;
        }

        /// <summary>What the next count reports.</summary>
        public (string Id, int Count)[] Stock { get; set; }

        /// <inheritdoc/>
        public void AddStockTo(StockCount total)
        {
            foreach ((string id, int count) in Stock)
            {
                total.Add(id, count);
            }
        }
    }
}
