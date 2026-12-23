using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The spots of the shop that work when the shopkeeper stands in them: three rings on the floor and an area in
    /// front of each shelf that is not drawn. Only the shopkeeper counts, never a customer. Rules:
    /// design/gdd/interaction-ring.md; ADR-0008, section 3. Main thread only. A listener must not call
    /// <c>Tick</c>. It may set a progress or stop the clock.
    /// </summary>
    /// <example><code>
    /// rings.Activated += spot => { if (spot.Kind == SpotKind.Computer) OpenPanel(); };
    /// bool isAtCounter = rings.IsActivated("spot_counter");
    /// </code></example>
    public interface IInteractionRings
    {
        /// <summary>Every spot of the shop. The order never changes.</summary>
        IReadOnlyList<SpotDef> Spots { get; }

        /// <summary>
        /// IDs of the spots the shopkeeper is in, the nearest first: distance divided by radius. The same list each
        /// time, with new content, so do not keep it for later.
        /// </summary>
        IReadOnlyList<string> InsideSpots { get; }

        /// <summary>
        /// True while no spot works: the game is still loading or the clock is stopped. The rings are not drawn then.
        /// </summary>
        bool IsLocked { get; }

        /// <summary>
        /// Raised when the shopkeeper comes into a spot. <see cref="InsideSpots"/> already has it.
        /// </summary>
        event Action<SpotEvent> Entered;

        /// <summary>
        /// Raised at most once per visit, when the work starts: right after <see cref="Entered"/>, or once the
        /// shopkeeper has stood still long enough. A spot that needs standing still does not raise it when the clock
        /// goes on and the shopkeeper is still there.
        /// </summary>
        event Action<SpotEvent> Activated;

        /// <summary>Raised when the shopkeeper leaves a spot. <see cref="InsideSpots"/> no longer has it.</summary>
        event Action<SpotEvent> Exited;

        /// <summary>True when the work of this spot has started and the shopkeeper is still there.</summary>
        /// <param name="spotId">An unknown ID gives false and an error in the log.</param>
        bool IsActivated(string spotId);

        /// <summary>Returns the radius in metres.</summary>
        /// <param name="spotId">An unknown ID gives 0 and an error in the log.</param>
        float Radius(string spotId);

        /// <summary>Returns the width of the progress disc in metres. 0 means that it is hidden.</summary>
        /// <param name="spotId">An unknown ID gives 0 and an error in the log.</param>
        float DiscDiameter(string spotId);

        /// <summary>
        /// Sets how full the progress disc is. Only the owner of the spot calls it, and also sets it back to 0.
        /// </summary>
        /// <param name="spotId">An unknown ID does nothing but put an error in the log.</param>
        /// <param name="value">0 is hidden, 1 is full. A number outside goes to the nearer end.</param>
        /// <example><code>rings.SetProgress("spot_counter", elapsed / payTime);</code></example>
        void SetProgress(string spotId, float value);
    }
}
