using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="IGiftBoxSink"/> that keeps the ID of every box given.</summary>
    /// <example><code>CollectionAssert.AreEqual(new[] { "good_candy" }, giftBoxSink.Given);</code></example>
    public sealed class FakeGiftBoxSink : IGiftBoxSink
    {
        /// <summary>The goods of each box, oldest first.</summary>
        public List<string> Given { get; } = new List<string>();

        /// <inheritdoc/>
        public void GiveBox(string goodId) => Given.Add(goodId);
    }
}
