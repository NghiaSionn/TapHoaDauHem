using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Game.App
{
    /// <summary>
    /// Stops the game after an unexpected error, so a half-changed state never overwrites a good save.
    /// Every entry point of the game goes through it. Rules: ADR-0001, section 3. Not thread-safe.
    /// </summary>
    /// <example><code>
    /// var guard = new EntryGuard(log);
    /// guard.Assemble("Awake", AssembleAndLoad);
    /// guard.Run("Update", _tick);
    /// </code></example>
    public sealed class EntryGuard
    {
        private readonly ILog _log;

        /// <summary>Starts not ready and not faulted.</summary>
        public EntryGuard(ILog log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>True once assembly and load have both finished without an error.</summary>
        public bool IsReady { get; private set; }

        /// <summary>True once any entry point has thrown. Never goes back to false.</summary>
        public bool IsFaulted { get; private set; }

        /// <summary>
        /// Runs assembly and load as one entry point. This is the only one that runs while not ready.
        /// </summary>
        /// <param name="entryPoint">Name written to the log when <paramref name="body"/> throws.</param>
        /// <param name="body">Both steps, assembly then load.</param>
        /// <example><code>guard.Assemble("Awake", AssembleAndLoad);</code></example>
        public void Assemble(string entryPoint, Action body)
        {
            if (TryRun(entryPoint, body))
            {
                IsReady = true;
            }
        }

        /// <summary>
        /// Runs any other entry point. Skips it when not ready or after a fault, and never replays it.
        /// Allocates nothing unless <paramref name="body"/> throws. For calls made every frame, create the
        /// delegate once and keep it: a capturing lambda or a method group allocates on each call.
        /// </summary>
        /// <param name="entryPoint">Name written to the log when <paramref name="body"/> throws.</param>
        /// <param name="body">The work to run.</param>
        /// <example><code>guard.Run("Update", _tick); // _tick = Tick; set once</code></example>
        public void Run(string entryPoint, Action body)
        {
            if (IsReady && !IsFaulted)
            {
                TryRun(entryPoint, body);
            }
        }

        private bool TryRun(string entryPoint, Action body)
        {
            try
            {
                body();
                return true;
            }
            catch (Exception exception)
            {
                // Flag first: the game must stop even when the log itself throws.
                IsFaulted = true;
                _log.Error($"{entryPoint}: {exception}");
                return false;
            }
        }
    }
}
