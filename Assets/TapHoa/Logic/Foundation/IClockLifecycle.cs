using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>The part of the game clock that only GameRoot calls. Rules: ADR-0002. Main thread only.</summary>
    /// <example><code>
    /// clock.ApplyAbsence(lastSaveTime, wallClock.UtcNow); // while loading
    /// clock.AnnounceLoaded();                             // after every view listens
    /// clock.Tick(rawDelta);                               // first in each frame
    /// </code></example>
    public interface IClockLifecycle
    {
        /// <summary>Moves on by one frame. The clock limits <paramref name="rawDelta"/> itself.</summary>
        /// <param name="rawDelta">Seconds since the previous frame. Negative counts as 0.</param>
        void Tick(float rawDelta);

        /// <summary>
        /// Moves the day to its morning when the player was away for long. Before <see cref="AnnounceLoaded"/> it
        /// raises nothing yet. <see cref="IGameClock.GameTime"/> never changes.
        /// </summary>
        /// <param name="awaySinceUtc">When the player left, in UTC. Later than now counts as no absence.</param>
        /// <param name="nowUtc">The time now, in UTC. A local time here would be hours off.</param>
        void ApplyAbsence(DateTime awaySinceUtc, DateTime nowUtc);

        /// <summary>
        /// Raises one instant phase change with the phase of now, then a new day if the absence started one.
        /// Call it once, at the end of loading, when every view listens.
        /// </summary>
        void AnnounceLoaded();
    }
}
