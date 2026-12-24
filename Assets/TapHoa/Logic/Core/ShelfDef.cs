using System;
using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>A shelf that stands in the shop. Immutable.</summary>
    /// <example><code>var shelf = new ShelfDef("shelf_noodle", "good_noodle", stockSpot, pickSpot);</code></example>
    public sealed class ShelfDef
    {
        /// <summary>Copies the data.</summary>
        /// <exception cref="ArgumentException">An ID is missing.</exception>
        public ShelfDef(string id, string goodId, Vector2 stockSpot, Vector2 pickSpot, float pickFacingDegrees = 0f)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A shelf has no ID", nameof(id));
            if (string.IsNullOrWhiteSpace(goodId)) throw new ArgumentException($"{id} sells nothing", nameof(goodId));

            Id = id;
            GoodId = goodId;
            StockSpot = stockSpot;
            PickSpot = pickSpot;
            PickFacingDegrees = pickFacingDegrees;
        }

        /// <summary>Fixed ID, for example <c>shelf_noodle</c>. Save files hold it.</summary>
        public string Id { get; }

        /// <summary>The only kind of goods on this shelf.</summary>
        public string GoodId { get; }

        /// <summary>Where the shopkeeper stands to fill the shelf, in metres on the floor.</summary>
        public Vector2 StockSpot { get; }

        /// <summary>Where a customer stands to take goods, in metres on the floor.</summary>
        public Vector2 PickSpot { get; }

        /// <summary>
        /// Where a customer at <see cref="PickSpot"/> looks. 0 is +z, and it grows clockwise as seen from above.
        /// </summary>
        public float PickFacingDegrees { get; }
    }
}
