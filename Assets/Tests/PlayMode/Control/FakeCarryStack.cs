using System;
using System.Collections.Generic;
using TapHoa.Logic.Feature;

namespace TapHoa.Tests.PlayMode.Control
{
    /// <summary>An <see cref="ICarryStack"/> whose boxes the test sets.</summary>
    /// <example><code>view.Bind(shopkeeper, new FakeCarryStack(), tuning, time);</code></example>
    internal sealed class FakeCarryStack : ICarryStack
    {
        /// <inheritdoc/>
        public IReadOnlyList<BoxData> Boxes => Held;

        public List<BoxData> Held { get; } = new List<BoxData>();

        /// <inheritdoc/>
        public event Action<BoxPickedInfo> BoxPickedUp { add { } remove { } }

        /// <inheritdoc/>
        public event Action<ItemFlewInfo> ItemFlew { add { } remove { } }

        /// <inheritdoc/>
        public event Action<BoxEmptiedInfo> BoxEmptied { add { } remove { } }

        /// <inheritdoc/>
        public event Action<BoxDroppedInfo> BoxDropped { add { } remove { } }

        /// <inheritdoc/>
        public event Action<string> ReturnRejected { add { } remove { } }

        /// <inheritdoc/>
        public bool IsBoxLocked(int doorSlot) => false;

        /// <inheritdoc/>
        public bool TryGetNextBox(out BoxData box)
        {
            box = default;
            return false;
        }
    }
}
