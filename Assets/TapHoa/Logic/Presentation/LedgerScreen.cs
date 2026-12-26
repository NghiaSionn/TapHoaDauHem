using System;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Whether the money book is on the screen. The shop goes on behind it. Rules: design/gdd/money-ledger.md. Main
    /// thread only.
    /// </summary>
    /// <example><code>if (ledgerScreen.IsOpen) ledgerScreen.Close();</code></example>
    public sealed class LedgerScreen : IOverlayScreen
    {
        /// <summary>Starts closed. Decorating closes it.</summary>
        public LedgerScreen(IDecorSession decor)
        {
            if (decor == null) throw new ArgumentNullException(nameof(decor));

            decor.Entered += Close;
        }

        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public event Action OpenChanged;

        /// <summary>The player tapped the money.</summary>
        public void Open() => Set(true);

        /// <summary>Closes it.</summary>
        public void Close() => Set(false);

        private void Set(bool isOpen)
        {
            if (IsOpen == isOpen) return;

            IsOpen = isOpen;
            OpenChanged?.Invoke();
        }
    }
}
