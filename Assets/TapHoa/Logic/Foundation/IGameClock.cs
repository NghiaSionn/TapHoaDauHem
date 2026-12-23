using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The time of the game world. It stands still while decorating and in the background. Rules:
    /// design/gdd/day-night-clock.md; ADR-0002. Main thread only. A listener may read the
    /// clock but must not change it: no Tick, pause or absence.
    /// </summary>
    /// <example><code>
    /// _arrivesAt = clock.GameTime + deliverySeconds; // double
    /// bool isHere = clock.GameTime >= _arrivesAt;
    /// </code></example>
    public interface IGameClock
    {
        /// <summary>Seconds played since the shop opened. Only grows; an absence never changes it.</summary>
        double GameTime { get; }

        /// <summary>The step of this frame in seconds, 0 while stopped.</summary>
        /// <example><code>position += velocity * clock.GameDelta;</code></example>
        float GameDelta { get; }

        /// <summary>Speed of the clock. 1 in real play, other values are for testing.</summary>
        float TimeScale { get; }

        /// <summary>The part of the day now. It changes when the turn to the next phase starts.</summary>
        DayPhase Phase { get; }

        /// <summary>
        /// How far the turn to <see cref="Phase"/> has gone, from 0 to 1. It is 1 while the phase holds.
        /// </summary>
        /// <example><code>float w = Ease.Smooth(clock.PhaseBlend);</code></example>
        float PhaseBlend { get; }

        /// <summary>True while there is any reason to stop.</summary>
        bool IsPaused { get; }

        /// <summary>True while this reason is there.</summary>
        /// <example><code>bool isDecorating = clock.HasPause(PauseReason.Decor);</code></example>
        bool HasPause(PauseReason reason);

        /// <summary>
        /// Raised at each start of a phase, once per phase and in the order of time, after the clock has its final
        /// state of the frame. Also once after loading and after a long absence, with
        /// <see cref="PhaseChange.Instant"/>.
        /// </summary>
        event Action<PhaseChange> PhaseChanged;

        /// <summary>Raised once for each new day.</summary>
        event Action DayStarted;

        /// <summary>
        /// Raised each time the set of reasons changes, also when the clock stays stopped. Read
        /// <see cref="IsPaused"/> or <see cref="HasPause"/>.
        /// </summary>
        event Action PauseChanged;
    }
}
