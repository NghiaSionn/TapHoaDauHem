using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Game.App
{
    /// <summary>
    /// Decides what follows an unexpected error: load the last save again, or stop and let the player do it.
    /// Rules: ADR-0004, section 7. Use a new one for each fault. Main thread only.
    /// </summary>
    /// <example><code>
    /// new FaultRecovery(storage, limiter, ReloadScene, faultView.Show).Begin(mayReload: true);
    /// </code></example>
    public sealed class FaultRecovery
    {
        private readonly ISaveStorage _storage;
        private readonly ReloadLimiter _limiter;
        private readonly Action _reload;
        private readonly Action<Action> _showFault;

        /// <summary>Does nothing yet.</summary>
        /// <param name="storage">May be null when the game failed before it had one.</param>
        /// <param name="limiter">Counts the reloads.</param>
        /// <param name="reload">Loads the scene again.</param>
        /// <param name="showFault">Shows the message, and calls its argument each time the player taps it.</param>
        public FaultRecovery(
            ISaveStorage storage, ReloadLimiter limiter, Action reload, Action<Action> showFault)
        {
            _storage = storage;
            _limiter = limiter ?? throw new ArgumentNullException(nameof(limiter));
            _reload = reload ?? throw new ArgumentNullException(nameof(reload));
            _showFault = showFault ?? throw new ArgumentNullException(nameof(showFault));
        }

        /// <summary>Waits up to one second for a running write, then reloads or shows the message.</summary>
        /// <param name="mayReload">False when the game never got ready: a reload would most likely fail too.</param>
        /// <example><code>recovery.Begin(guard.IsReady);</code></example>
        public void Begin(bool mayReload)
        {
            bool isIdle = _storage == null || _storage.WaitUntilIdle(SaveService.MaxWaitMilliseconds);
            if (isIdle && mayReload && _limiter.TryBegin())
            {
                _reload();
            }
            else
            {
                _showFault(OnTapped);
            }
        }

        // A reload during a write would read files that are being renamed. The player can tap again.
        private void OnTapped()
        {
            if (_storage == null || !_storage.IsWriting)
            {
                _reload();
            }
        }
    }
}
