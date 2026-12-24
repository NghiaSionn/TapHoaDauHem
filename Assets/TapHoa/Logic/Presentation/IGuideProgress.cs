using System;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// What the guide points at now. Read it after <see cref="GuideProgress.Tick"/>. Rules: design/gdd/guide-hints.md.
    /// </summary>
    /// <example><code>if (guide.TryGetTarget(out GuideTarget target)) DrawArrow(target);</code></example>
    public interface IGuideProgress
    {
        /// <summary>Returns false when there is no arrow.</summary>
        bool TryGetTarget(out GuideTarget target);

        /// <summary>Raised once for each step, 1 to 7, when the player has done it.</summary>
        event Action<int> StepDone;
    }
}
