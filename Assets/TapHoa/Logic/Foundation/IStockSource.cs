namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// A system that owns goods and can count them: the shelves, the orders and the carried boxes. Each unit is
    /// counted by its one owner. Rules: ADR-0009, sections 1 and 7. Main thread only.
    /// </summary>
    /// <example><code>
    /// public void AddStockTo(StockCount total) => total.Add(_goodId, _count);
    /// </code></example>
    public interface IStockSource
    {
        /// <summary>Adds every unit this system owns to <paramref name="total"/>. Changes nothing else.</summary>
        /// <example><code>source.AddStockTo(total);</code></example>
        void AddStockTo(StockCount total);
    }
}
