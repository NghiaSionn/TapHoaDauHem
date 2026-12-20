using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>Runs commands from buttons. Views get it at Bind. Rules: ADR-0001, section 3.</summary>
    public interface ICommandRunner
    {
        /// <summary>
        /// Runs <paramref name="command"/> now, or drops it for good when the game is not ready or has faulted.
        /// Main thread only.
        /// </summary>
        /// <example><code>_commands.Run(_checkout.Pay);</code></example>
        void Run(Action command);
    }
}
