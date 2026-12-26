using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="IGameClock"/> that stands still until the test moves it.</summary>
    /// <example><code>clock.GameTime += 0.25;</code></example>
    public sealed class FakeGameClock : IGameClock
    {
        /// <inheritdoc/>
        public double GameTime { get; set; } = 100;

        /// <inheritdoc/>
        public float GameDelta { get; set; }

        /// <inheritdoc/>
        public float TimeScale => 1f;

        /// <inheritdoc/>
        public DayPhase Phase => default;

        /// <inheritdoc/>
        public float PhaseBlend => 0f;

        /// <inheritdoc/>
        public bool IsPaused => false;

        /// <inheritdoc/>
        public event Action<PhaseChange> PhaseChanged { add { } remove { } }

        /// <inheritdoc/>
        public event Action DayStarted;

        /// <inheritdoc/>
        public event Action PauseChanged { add { } remove { } }

        /// <summary>A new day begins.</summary>
        public void StartDay() => DayStarted?.Invoke();

        /// <inheritdoc/>
        public bool HasPause(PauseReason reason) => false;
    }
}
