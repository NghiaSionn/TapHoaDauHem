using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;

namespace TapHoa.Tests.PlayMode.Control
{
    /// <summary>A shelf that turns as far as the test says.</summary>
    /// <example><code>var swap = new FakeShelfSwap { HomelessGoodId = "good_soda" };</code></example>
    internal sealed class FakeShelfSwap : IShelfSwap
    {
        public string HomelessGoodId { get; set; }

        /// <summary>Goods in the hands that fill their own shelf.</summary>
        public string HeldGoodId { get; set; }

        public bool IsOffered(ShelfInfo shelf) =>
            HomelessGoodId != null && shelf.IsBare && shelf.GoodId != HeldGoodId;

        public string TurningShelfId { get; set; }

        public bool HasSwapped { get; set; }

        public float Progress { get; set; }
    }
}
