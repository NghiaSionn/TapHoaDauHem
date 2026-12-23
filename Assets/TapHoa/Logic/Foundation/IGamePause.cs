namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Stops the game clock. Only the decorate mode and GameRoot get it, and each removes only the reason it
    /// added. Call it from a button command or from the app going to the background, never from a Tick.
    /// Rules: ADR-0002, section 2. Main thread only.
    /// </summary>
    /// <example><code>
    /// pause.AddPause(PauseReason.Decor);
    /// pause.RemovePause(PauseReason.Decor);
    /// </code></example>
    public interface IGamePause
    {
        /// <summary>Adds a reason to stop. Changes nothing when it is already there.</summary>
        void AddPause(PauseReason reason);

        /// <summary>Removes a reason. Changes nothing and logs a warning when it is not there.</summary>
        void RemovePause(PauseReason reason);
    }
}
