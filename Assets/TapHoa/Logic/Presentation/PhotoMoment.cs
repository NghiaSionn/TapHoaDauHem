using System;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>What is written under a photo.</summary>
    public readonly struct PhotoNote
    {
        /// <summary>The day of the shop, from 1.</summary>
        public readonly int Day;

        /// <summary>What a regular said about the decor, or null.</summary>
        public readonly string Line;

        /// <summary>Who said it, or null.</summary>
        public readonly string Speaker;

        /// <summary>Copies the texts.</summary>
        public PhotoNote(int day, string line, string speaker)
        {
            Day = day;
            Line = line;
            Speaker = speaker;
        }
    }

    /// <summary>
    /// Decides when the photo of the day is taken and what is written under it. Rules: design/gdd/shop-photo.md, core rules
    /// 1 and 5. Main thread only.
    /// </summary>
    /// <example><code>if (moment.TryTake(out PhotoNote note)) camera.Take(note);</code></example>
    public sealed class PhotoMoment
    {
        private readonly GameClock _clock;
        private readonly ISpeechBubble _speech;
        private readonly IItemCatalog _catalog;
        private readonly Func<string, string> _nameOf;

        private bool _isTime;
        private string _line;
        private string _speaker;

        /// <summary>Starts listening. The clock and the bubble live as long as this.</summary>
        /// <param name="clock">Says when the night starts, and counts the days.</param>
        /// <param name="speech">Says what the regulars say.</param>
        /// <param name="catalog">Knows which topics are decor.</param>
        /// <param name="nameOf">Gives the name of a regular, or null for anybody else.</param>
        public PhotoMoment(GameClock clock, ISpeechBubble speech, IItemCatalog catalog, Func<string, string> nameOf)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _nameOf = nameOf ?? throw new ArgumentNullException(nameof(nameOf));
            _clock.PhaseChanged += OnPhaseChanged;
            _speech.Said += OnSaid;
        }

        /// <summary>Returns true once when it is time for a photo. The next photo starts without a line.</summary>
        public bool TryTake(out PhotoNote note)
        {
            note = default;
            if (!_isTime) return false;

            note = new PhotoNote(_clock.DayCount, _line, _speaker);
            _isTime = false;
            _line = _speaker = null;
            return true;
        }

        private void OnPhaseChanged(PhaseChange change)
        {
            // After loading or a long absence the evening is not one that the player has seen coming.
            if (change.To == DayPhase.Night && !change.Instant) _isTime = true;
        }

        private void OnSaid(SaidInfo said)
        {
            if (!_catalog.TryGetDecor(said.Topic, out _)) return;

            string speaker = _nameOf(said.GuestId);
            if (string.IsNullOrEmpty(speaker) || string.IsNullOrEmpty(_speech.Text)) return;

            _line = _speech.Text;
            _speaker = speaker;
        }
    }
}
