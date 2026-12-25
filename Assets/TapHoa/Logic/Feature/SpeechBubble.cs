using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>A guest said something.</summary>
    public readonly struct SaidInfo
    {
        /// <summary>The customer.</summary>
        public readonly int CustomerId;

        /// <summary>Who it is, such as reg_co_ba.</summary>
        public readonly string GuestId;

        /// <summary>What it is about, such as decor_lantern.</summary>
        public readonly string Topic;

        /// <summary>Place in the lines of the topic, from 0.</summary>
        public readonly int LineIndex;

        /// <summary>Copies the facts.</summary>
        public SaidInfo(int customerId, string guestId, string topic, int lineIndex)
        {
            CustomerId = customerId;
            GuestId = guestId;
            Topic = topic;
            LineIndex = lineIndex;
        }
    }

    /// <summary>The one speech bubble of the shop, to read. Main thread only.</summary>
    /// <example><code>if (bubble.IsShown) Draw(bubble.Text, bubble.CustomerId);</code></example>
    public interface ISpeechBubble
    {
        /// <summary>Whether somebody speaks now. It stays true while decorating, and the view hides it then.</summary>
        bool IsShown { get; }

        /// <summary>Who speaks. 0 for nobody.</summary>
        int CustomerId { get; }

        /// <summary>What the player reads.</summary>
        string Text { get; }

        /// <summary>Game time when the bubble came up.</summary>
        double StartedAt { get; }

        /// <summary>Game time when the bubble is gone.</summary>
        double EndsAt { get; }

        /// <summary>Raised when a bubble comes up.</summary>
        event Action<SaidInfo> Said;
    }

    /// <summary>
    /// The one speech bubble of the shop. Nothing waits in it: whoever wants to speak asks again later. Rules:
    /// design/gdd/regular-customers.md, core rules 11 to 14. Main thread only.
    /// </summary>
    /// <example><code>if (bubble.TrySay(new SaidInfo(id, "reg_co_ba", topic, 0), text, 3.5f)) said++;</code></example>
    public sealed class SpeechBubble : ISpeechBubble
    {
        private readonly IGameClock _clock;

        /// <summary>Starts with nobody speaking.</summary>
        public SpeechBubble(IGameClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <inheritdoc/>
        public event Action<SaidInfo> Said;

        /// <inheritdoc/>
        public bool IsShown => CustomerId != 0 && !Deadline.IsReached(_clock.GameTime, EndsAt);

        /// <inheritdoc/>
        public int CustomerId { get; private set; }

        /// <inheritdoc/>
        public string Text { get; private set; } = "";

        /// <inheritdoc/>
        public double StartedAt { get; private set; }

        /// <inheritdoc/>
        public double EndsAt { get; private set; }

        /// <summary>Shows a line. Returns false when another one is still up.</summary>
        internal bool TrySay(SaidInfo said, string text, float seconds)
        {
            if (IsShown) return false;

            CustomerId = said.CustomerId;
            Text = text;
            StartedAt = _clock.GameTime;
            EndsAt = StartedAt + seconds;
            Said?.Invoke(said);
            return true;
        }

        /// <summary>Takes the bubble of this customer away, if it is up.</summary>
        internal void Hush(int customerId)
        {
            if (CustomerId == customerId) CustomerId = 0;
        }
    }
}
