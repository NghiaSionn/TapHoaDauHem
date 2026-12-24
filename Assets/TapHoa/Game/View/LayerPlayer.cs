using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using UnityEngine.Audio;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Plays one background, the alley or the music, on two audio sources of its own. ADR-0011, section 5.
    /// </summary>
    /// <example><code>music.Tick(clock.Phase, blend, audioClock.DspTime, isMuted);</code></example>
    internal sealed class LayerPlayer
    {
        private readonly AudioSource[] _sources = new AudioSource[2];
        private readonly int[] _startCounts = new int[2];
        private readonly bool[] _isPlaying = new bool[2];
        private readonly IReadOnlyList<AudioClip> _clips;
        private readonly LayerPlan _plan = new LayerPlan();
        private bool _needsRebuild = true;

        public LayerPlayer(GameObject owner, IReadOnlyList<AudioClip> clips, AudioMixerGroup group)
        {
            _clips = clips;
            for (int i = 0; i < _sources.Length; i++)
            {
                _sources[i] = VoicePlayer.CreateSource(owner);
                _sources[i].loop = true;
                _sources[i].volume = 0f;
                _sources[i].outputAudioMixerGroup = group;
            }
        }

        /// <summary>Starts again from the clock in the next <see cref="Tick"/>.</summary>
        public void Rebuild() => _needsRebuild = true;

        /// <summary>The day turns. With a bar length above 0 the new clip waits for a bar.</summary>
        public void TurnTo(DayPhase phase, double now, double barLength)
        {
            if (!_needsRebuild) _plan.TurnTo(phase, now, barLength);
        }

        /// <summary>Call once in each frame, after the levels.</summary>
        public void Tick(DayPhase phase, float blend, double now, bool isMuted)
        {
            if (_clips.Count == 0) return;

            if (isMuted)
            {
                // A stopped source costs no battery. It starts again from the beginning.
                _plan.Stop();
                _needsRebuild = true;
            }
            else if (_needsRebuild)
            {
                _needsRebuild = false;
                _plan.Rebuild(phase, blend, now);
            }
            else
            {
                _plan.Tick(blend, now);
            }

            for (int i = 0; i < _sources.Length; i++) Follow(i);
        }

        private void Follow(int index)
        {
            LayerChannel channel = _plan[index];
            AudioSource source = _sources[index];
            if (!channel.IsOn)
            {
                if (_isPlaying[index]) source.Stop();
                _isPlaying[index] = false;
                return;
            }

            // Before it starts, or the first moment would have the volume of the last clip.
            if (source.volume != channel.Gain) source.volume = channel.Gain;
            if (_isPlaying[index] && _startCounts[index] == channel.StartCount) return;

            _isPlaying[index] = true;
            _startCounts[index] = channel.StartCount;
            source.Stop();
            source.clip = _clips[(int)channel.Phase];
            source.PlayScheduled(channel.StartsAt);
        }
    }
}
