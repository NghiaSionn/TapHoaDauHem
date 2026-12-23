using System.Collections.Generic;
using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Holds on to the first finger and ignores every other one until it is up. The joystick and the decorate mode
    /// share it. Positions are in pixels from the lower left corner. Rules: ADR-0006, section 2. Main thread only.
    /// </summary>
    /// <example><code>
    /// if (capture.TryPress(pointerId, position)) { } // the finger is held now
    /// capture.Move(pointerId, position);
    /// capture.Release(pointerId, position);
    /// </code></example>
    public sealed class FingerCapture
    {
        // More than one when the app loses focus twice in a row, each time with another finger.
        private readonly HashSet<int> _blocked = new HashSet<int>();

        private int _heldId;

        /// <summary>True while a finger is held.</summary>
        public bool IsHeld { get; private set; }

        /// <summary>Where the held finger, or the last one, came down.</summary>
        public Vector2 PressPosition { get; private set; }

        /// <summary>Where the held finger, or the last one, is.</summary>
        public Vector2 Position { get; private set; }

        /// <summary>Grows with each finger that was taken. A quick tap may be over before anyone reads it.</summary>
        public int PressCount { get; private set; }

        /// <summary>Grows each time the held finger goes up or is forgotten.</summary>
        public int ReleaseCount { get; private set; }

        /// <summary>Where the last held finger was when it ended.</summary>
        public Vector2 LastReleasePosition { get; private set; }

        /// <summary>True when the last finger was forgotten or taken away, false when the player lifted it.</summary>
        public bool LastReleaseCancelled { get; private set; }

        /// <summary>
        /// Takes a finger that just came down. Returns false when another one is held, or when this one was forgotten
        /// and has not gone up since.
        /// </summary>
        public bool TryPress(int pointerId, Vector2 position)
        {
            if (IsHeld || _blocked.Contains(pointerId)) return false;

            _heldId = pointerId;
            IsHeld = true;
            PressPosition = position;
            Position = position;
            PressCount++;
            return true;
        }

        /// <summary>Follows the held finger. Ignores every other one and returns false for it.</summary>
        public bool Move(int pointerId, Vector2 position)
        {
            if (!IsHeld || pointerId != _heldId) return false;

            Position = position;
            return true;
        }

        /// <summary>
        /// Ends the held finger. For a forgotten one it only allows the number again, and only when the player lifted
        /// it: after a loss of focus the system may take away a touch whose finger is still down.
        /// </summary>
        /// <param name="pointerId">Every other finger is ignored.</param>
        /// <param name="position">Where it went up.</param>
        /// <param name="isCancelled">True when the system took the touch away instead of the player.</param>
        public void Release(int pointerId, Vector2 position, bool isCancelled = false)
        {
            if (_blocked.Contains(pointerId))
            {
                if (!isCancelled) _blocked.Remove(pointerId);
                return;
            }

            if (!IsHeld || pointerId != _heldId) return;

            Position = position;
            End(isCancelled);
        }

        /// <summary>
        /// Drops the held finger as if the system had taken it away. Until it goes up, its number is refused: after a
        /// loss of focus the same finger may be reported as coming down once more.
        /// </summary>
        /// <example><code>private void OnApplicationPause(bool isPaused) { if (isPaused) capture.Forget(); }</code></example>
        public void Forget()
        {
            if (!IsHeld) return;

            _blocked.Add(_heldId);
            End(true);
        }

        private void End(bool isCancelled)
        {
            IsHeld = false;
            ReleaseCount++;
            LastReleasePosition = Position;
            LastReleaseCancelled = isCancelled;
        }
    }
}
