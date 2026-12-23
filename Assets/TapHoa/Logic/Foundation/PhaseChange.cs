namespace TapHoa.Logic.Foundation
{
    /// <summary>What <see cref="IGameClock.PhaseChanged"/> tells its listeners. Immutable.</summary>
    /// <example><code>
    /// private void OnPhaseChanged(PhaseChange change)
    /// {
    ///     if (!change.Instant) PlaySound(change.To);
    /// }
    /// </code></example>
    public readonly struct PhaseChange
    {
        /// <summary>
        /// The phase before <see cref="To"/> in the order of the day, also when the clock jumped to the morning.
        /// </summary>
        public readonly DayPhase From;

        /// <summary>The phase that starts.</summary>
        public readonly DayPhase To;

        /// <summary>
        /// True after loading and after a long absence: show <see cref="IGameClock.PhaseBlend"/> of now at once,
        /// with no fade of your own and no sound.
        /// </summary>
        public readonly bool Instant;

        /// <summary>Creates the data of one event.</summary>
        /// <example><code>
        /// var change = new PhaseChange(DayPhase.Morning, DayPhase.Afternoon, instant: false);
        /// </code></example>
        public PhaseChange(DayPhase from, DayPhase to, bool instant)
        {
            From = from;
            To = to;
            Instant = instant;
        }
    }
}
