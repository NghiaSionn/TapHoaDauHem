using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Counts units of goods by ID. Make one and use it again: after the first count it allocates nothing for the
    /// same goods. Rules: ADR-0009, section 7. Main thread only.
    /// </summary>
    /// <example><code>
    /// total.Clear();
    /// for (int i = 0; i &lt; sources.Count; i++) sources[i].AddStockTo(total);
    /// long value = total.ValueAt(catalog);
    /// </code></example>
    public sealed class StockCount
    {
        // long: several sources may each report a huge count of the same goods.
        private readonly Dictionary<string, long> _counts = new Dictionary<string, long>(StringComparer.Ordinal);

        /// <summary>The goods that were added, each once. For loading: it allocates.</summary>
        /// <example><code>foreach (string goodId in total.GoodIds) Check(goodId);</code></example>
        public IEnumerable<string> GoodIds => _counts.Keys;

        /// <summary>Forgets every count.</summary>
        /// <example><code>total.Clear();</code></example>
        public void Clear() => _counts.Clear();

        /// <summary>Adds units of one kind of goods. A null ID and a count of 0 or less are ignored.</summary>
        /// <example><code>total.Add("good_noodle", 6);</code></example>
        public void Add(string goodId, int count)
        {
            if (goodId == null || count <= 0)
            {
                return;
            }

            _counts.TryGetValue(goodId, out long current);
            _counts[goodId] = current + count;
        }

        /// <summary>Returns the units of these goods. 0 when none were added.</summary>
        /// <example><code>long coming = total.CountOf("good_noodle");</code></example>
        public long CountOf(string goodId) => _counts.TryGetValue(goodId, out long count) ? count : 0;

        /// <summary>
        /// Returns what customers would pay for every unit, in thousands of dong. Discontinued goods count, because
        /// they can still be sold. An ID the catalog does not know is worth 0.
        /// </summary>
        /// <example><code>long value = total.ValueAt(catalog);</code></example>
        public long ValueAt(IItemCatalog catalog)
        {
            long value = 0;
            foreach (KeyValuePair<string, long> entry in _counts)
            {
                if (catalog.TryGetGood(entry.Key, out GoodDef good))
                {
                    value += entry.Value * good.SellPrice;
                }
            }

            return value;
        }
    }
}
