using System;

namespace TapHoa.Logic.Core
{
    /// <summary>Tells whether the player is decorating. Rules: ADR-0001. Main thread only.</summary>
    /// <example><code>if (decorSession.IsActive) return;</code></example>
    public interface IDecorSession
    {
        /// <summary>True from the moment the decorate mode starts until it ends.</summary>
        bool IsActive { get; }

        /// <summary>Raised after <see cref="IsActive"/> became true.</summary>
        event Action Entered;

        /// <summary>Raised after <see cref="IsActive"/> became false.</summary>
        event Action Exited;
    }
}
