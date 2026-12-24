using System;
using System.Collections.Generic;
using TapHoa.Logic.Feature;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="ICarryStack"/> with empty hands.</summary>
    /// <example><code>view.Bind(shopkeeper, new FakeCarryStack(), tuning, time);</code></example>
    public sealed class FakeCarryStack : ICarryStack
    {
        /// <inheritdoc/>
        public IReadOnlyList<BoxData> Boxes => Array.Empty<BoxData>();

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
