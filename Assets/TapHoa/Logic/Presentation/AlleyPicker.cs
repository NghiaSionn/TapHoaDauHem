using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Chooses the single sounds of the alley and when they come. Rules: design/gdd/asmr-audio.md, rule 12 and
    /// ambient_gap.
    /// </summary>
    /// <remarks>Counts game time, so nothing comes while the player decorates. The night has longer breaks.</remarks>
    /// <example><code>if (alley.TryNext(clock.GameTime, clock.Phase, out SoundId id, out float pan)) Play(id, pan);</code></example>
    public sealed class AlleyPicker
    {
        private readonly IReadOnlyList<SoundId>[] _sounds;
        private readonly IRandom _random;
        private readonly ITuned<AudioTuning> _tuning;
        private readonly ITuned<CustomerTuning> _customers;

        private double _nextAt = double.NaN;
        private SoundId _last;

        /// <summary>Creates the picker with the sounds of each part of the day.</summary>
        /// <param name="customers">Has the factor for the night, which customers use too.</param>
        public AlleyPicker(
            IReadOnlyList<SoundId> morning, IReadOnlyList<SoundId> afternoon, IReadOnlyList<SoundId> night,
            IRandom random, ITuned<AudioTuning> tuning, ITuned<CustomerTuning> customers)
        {
            _sounds = new[] { morning, afternoon, night };
            _random = random;
            _tuning = tuning;
            _customers = customers;
        }

        /// <summary>
        /// Returns true when a sound is due, and sets the time of the next one. The first call only sets a time.
        /// </summary>
        /// <param name="pan">-1 is left, 1 is right.</param>
        public bool TryNext(double gameTime, DayPhase phase, out SoundId id, out float pan)
        {
            id = SoundId.None;
            pan = 0f;
            bool isFirst = double.IsNaN(_nextAt);
            if (!isFirst && gameTime < _nextAt) return false;

            AudioTuning tuning = _tuning.Value;
            float gap = tuning.GapMin + (tuning.GapMax - tuning.GapMin) * _random.Next01();
            _nextAt = gameTime + gap * (phase == DayPhase.Night ? _customers.Value.NightFactor : 1f);
            if (isFirst) return false;

            id = Pick(_sounds[(int)phase]);
            pan = (2f * _random.Next01() - 1f) * tuning.AlleyPan;
            return id != SoundId.None;
        }

        private SoundId Pick(IReadOnlyList<SoundId> sounds)
        {
            // The last sound may be of another phase. Then every sound of this one can come.
            int last = -1;
            for (int i = 0; i < sounds.Count; i++)
            {
                if (sounds[i] == _last) last = i;
            }

            int choices = last >= 0 && sounds.Count > 1 ? sounds.Count - 1 : sounds.Count;
            if (choices == 0) return SoundId.None;

            int index = _random.Range(0, choices);
            if (choices < sounds.Count && index >= last) index++;
            _last = sounds[index];
            return _last;
        }
    }
}
