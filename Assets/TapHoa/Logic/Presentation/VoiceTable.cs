using System;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Says which voice plays a sound, and which sound gives way. Rules: design/gdd/asmr-audio.md, rule 15.
    /// </summary>
    /// <remarks>Times are those of <see cref="IAudioClock"/>. The background has its own channels.</remarks>
    /// <example>
    /// <code>if (voices.TryClaim(id, priority, 4, now, now, length, out int voice)) Play(voice);</code>
    /// </example>
    public sealed class VoiceTable
    {
        // The sound starts a little later than the time that was read just before it.
        private const double StartSlack = 0.05;

        private readonly Voice[] _voices;
        private long _lastOrder;

        /// <summary>Creates a table with this many voices.</summary>
        public VoiceTable(int voices) => _voices = new Voice[voices];

        /// <summary>How many voices there are.</summary>
        public int Count => _voices.Length;

        /// <summary>
        /// Finds a voice: that of the oldest copy when there are enough copies, a free one, or that of the least
        /// important sound. Returns false when every voice plays something more important.
        /// </summary>
        /// <param name="duration">Seconds the sound really takes, so its length divided by its pitch.</param>
        public bool TryClaim(
            SoundId id, SoundPriority priority, int maxCopies, double now, double startAt, float duration, out int voice)
        {
            Scan(id, now, out int copies, out int oldestCopy, out int free, out int weakest);
            voice = copies >= maxCopies ? oldestCopy : free >= 0 ? free : weakest;
            if (voice < 0) return false;

            // A copy gives way to its own kind. Any other sound only to one that matters as much.
            if (copies < maxCopies && free < 0 && _voices[voice].Priority > priority) return false;

            _voices[voice] = new Voice
            {
                Id = id,
                Priority = priority,
                StartsAt = startAt,
                EndsAt = startAt + duration + StartSlack,
                Order = ++_lastOrder,
            };
            return true;
        }

        /// <summary>Which sound the voice plays, or none.</summary>
        public SoundId Get(int voice) => _voices[voice].Id;

        /// <summary>Forgets every sound. For the way to the background.</summary>
        public void Clear() => Array.Clear(_voices, 0, _voices.Length);

        // Gives back the voices that are done, and finds the candidates. -1 is none.
        private void Scan(SoundId id, double now, out int copies, out int oldestCopy, out int free, out int weakest)
        {
            copies = 0;
            oldestCopy = -1;
            free = -1;
            weakest = -1;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].EndsAt <= now) _voices[i] = default;
                if (_voices[i].Id == SoundId.None)
                {
                    if (free < 0) free = i;
                    continue;
                }

                if (_voices[i].Id == id)
                {
                    copies++;
                    if (oldestCopy < 0 || IsOlder(i, oldestCopy)) oldestCopy = i;
                }

                if (weakest < 0 || IsWeaker(i, weakest)) weakest = i;
            }
        }

        private bool IsOlder(int a, int b)
        {
            int byTime = _voices[a].StartsAt.CompareTo(_voices[b].StartsAt);
            return byTime < 0 || (byTime == 0 && _voices[a].Order < _voices[b].Order);
        }

        private bool IsWeaker(int a, int b) => _voices[a].Priority < _voices[b].Priority
            || (_voices[a].Priority == _voices[b].Priority && IsOlder(a, b));

        private struct Voice
        {
            public SoundId Id;
            public SoundPriority Priority;
            public double StartsAt;
            public double EndsAt;
            public long Order;
        }
    }

    /// <summary>The clock of the sound card. Never use the time of the frames for music.</summary>
    /// <example><code>double now = audioClock.DspTime;</code></example>
    public interface IAudioClock
    {
        /// <summary>Seconds. It stands still while the app is in the background.</summary>
        double DspTime { get; }
    }
}
