using System;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Holds only whether the player is decorating, so systems of this layer can stop for it. The decorate mode calls
    /// <see cref="Enter"/> and <see cref="Exit"/>, everyone else gets <see cref="IDecorSession"/>. Main thread only.
    /// </summary>
    /// <example><code>
    /// var session = new DecorSession();
    /// session.Enter(); // the shopkeeper stands still from here on
    /// </code></example>
    public sealed class DecorSession : IDecorSession
    {
        /// <inheritdoc/>
        public bool IsActive { get; private set; }

        /// <inheritdoc/>
        public event Action Entered;

        /// <inheritdoc/>
        public event Action Exited;

        /// <summary>Starts. Does nothing when it is already on.</summary>
        public void Enter()
        {
            if (IsActive) return;

            IsActive = true;
            Entered?.Invoke();
        }

        /// <summary>Ends. Does nothing when it is already off.</summary>
        public void Exit()
        {
            if (!IsActive) return;

            IsActive = false;
            Exited?.Invoke();
        }
    }
}
