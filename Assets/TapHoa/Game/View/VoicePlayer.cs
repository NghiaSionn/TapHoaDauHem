using System.Collections.Generic;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>Plays the calls of the rules on a fixed number of audio sources. ADR-0011, section 3.</summary>
    /// <remarks>It never uses PlayOneShot: a new pitch would bend the sound that still plays there.</remarks>
    /// <example><code>voices.Play(new SoundCall(SoundId.Press), 0f);</code></example>
    internal sealed class VoicePlayer
    {
        private readonly AudioSource[] _sources;
        private readonly SoundDef[] _defs;
        private readonly AudioClip[][] _clips;
        private readonly SoundPicker _picker;
        private readonly VoiceTable _table;
        private readonly MixLevels _levels;
        private readonly IAudioClock _clock;
        private readonly SoundBankAsset _bank;
        private bool _isSuspended;

        public VoicePlayer(
            GameObject owner, SoundBankAsset bank, MixLevels levels, IAudioClock clock, IRandom random,
            ITuned<AudioTuning> tuning)
        {
            _bank = bank;
            _defs = bank.CreateDefs();
            _clips = bank.CreateClips();
            _levels = levels;
            _clock = clock;
            _picker = new SoundPicker(_defs, random, tuning);
            _table = new VoiceTable(tuning.Value.MaxVoices);
            _sources = new AudioSource[_table.Count];
            for (int i = 0; i < _sources.Length; i++) _sources[i] = CreateSource(owner);
        }

        /// <summary>Plays every call of the list.</summary>
        public void Play(List<SoundCall> calls, float pan)
        {
            for (int i = 0; i < calls.Count; i++) Play(calls[i], pan);
        }

        /// <summary>Plays one sound now, or after its delay. A muted group takes no voice, and so does the background.</summary>
        public void Play(in SoundCall call, float pan)
        {
            // While the listener is paused a new sound would wait and come out on the way back.
            if (_isSuspended) return;

            SoundDef def = _defs[(int)call.Id];
            if (def == null || _levels.IsMuted(def.Group)) return;

            SoundPick pick = _picker.Pick(call);
            double now = _clock.DspTime;
            double startsAt = now + call.Delay;
            float duration = def.ClipLengths[pick.Variant] / pick.Pitch;
            if (!_table.TryClaim(call.Id, def.Priority, def.MaxCopies, now, startsAt, duration, out int voice)) return;

            AudioSource source = _sources[voice];
            source.Stop();
            source.clip = _clips[(int)call.Id][pick.Variant];
            source.outputAudioMixerGroup = _bank.GetGroup(def.Group);
            source.pitch = pick.Pitch;
            source.volume = pick.Volume;
            source.panStereo = pan;
            if (call.Delay > 0f) source.PlayScheduled(startsAt);
            else source.Play();
        }

        /// <summary>Stops everything, also what waits for its time.</summary>
        public void StopAll()
        {
            foreach (AudioSource source in _sources)
            {
                if (source != null) source.Stop();
            }

            _table.Clear();
        }

        /// <summary>Stops everything and plays nothing more until <see cref="Resume"/>.</summary>
        public void Suspend()
        {
            _isSuspended = true;
            StopAll();
        }

        /// <summary>Plays again.</summary>
        public void Resume() => _isSuspended = false;

        internal static AudioSource CreateSource(GameObject owner)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
