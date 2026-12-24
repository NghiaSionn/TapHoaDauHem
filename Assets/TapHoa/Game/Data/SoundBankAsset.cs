using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using UnityEngine.Audio;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// Every clip of the game with its group and level, and the mixer they go through. For the sound designer.
    /// Rules: design/gdd/asmr-audio.md.
    /// </summary>
    /// <example><code>SoundDef[] defs = bank.CreateDefs();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Sound Bank")]
    public sealed class SoundBankAsset : ScriptableObject
    {
        /// <summary>Clips of the alley and of the music: one for each part of the day.</summary>
        public const int PhaseCount = 3;

        // A piece that is no whole number of bars would drift from its own beat when it repeats. Seconds.
        private const float MostBarError = 0.01f;

        [SerializeField, Tooltip("The mixer with one group for each group of sounds.")]
        private AudioMixer _mixer;

        [SerializeField, Tooltip("Groups of the mixer, in this order: shop, UI, alley, music.")]
        private AudioMixerGroup[] _groups = Array.Empty<AudioMixerGroup>();

        [SerializeField, Tooltip("One line for each sound.")]
        private Line[] _lines = Array.Empty<Line>();

        [SerializeField, Tooltip("Background of the alley: morning, afternoon, night. Each repeats without a gap.")]
        private AudioClip[] _alleyLoops = Array.Empty<AudioClip>();

        [SerializeField, Tooltip("Music: morning, afternoon, night. All have the same tempo and a whole number of bars.")]
        private AudioClip[] _music = Array.Empty<AudioClip>();

        [SerializeField, Tooltip("Single sounds of the alley in the morning.")]
        private SoundId[] _morning = Array.Empty<SoundId>();

        [SerializeField, Tooltip("Single sounds of the alley in the afternoon.")]
        private SoundId[] _afternoon = Array.Empty<SoundId>();

        [SerializeField, Tooltip("Single sounds of the alley at night.")]
        private SoundId[] _night = Array.Empty<SoundId>();

        /// <summary>The mixer.</summary>
        public AudioMixer Mixer => _mixer;

        /// <summary>Backgrounds of the alley, by <see cref="DayPhase"/>.</summary>
        public IReadOnlyList<AudioClip> AlleyLoops => _alleyLoops;

        /// <summary>Pieces of music, by <see cref="DayPhase"/>.</summary>
        public IReadOnlyList<AudioClip> Music => _music;

        /// <summary>The group of the mixer, or null when it is missing.</summary>
        public AudioMixerGroup GetGroup(SoundGroup group) =>
            (int)group < _groups.Length ? _groups[(int)group] : null;

        /// <summary>The single sounds of the alley in one part of the day.</summary>
        public IReadOnlyList<SoundId> GetAlleySounds(DayPhase phase) => phase switch
        {
            DayPhase.Morning => _morning,
            DayPhase.Afternoon => _afternoon,
            _ => _night,
        };

        /// <summary>Copies the numbers for the rules, one for each <see cref="SoundId"/>. Null where a line is missing.</summary>
        public SoundDef[] CreateDefs()
        {
            var defs = new SoundDef[IdCount()];
            foreach (Line line in _lines)
            {
                if (HasGap(line.Clips)) continue;

                float[] lengths = Array.ConvertAll(line.Clips, clip => (float)clip.samples / clip.frequency);
                defs[(int)line.Id] = new SoundDef(
                    line.Group, line.Priority, line.IsPitched, line.GainDb, line.MaxCopies, lengths);
            }

            return defs;
        }

        /// <summary>Every clip by <see cref="SoundId"/> and variant.</summary>
        public AudioClip[][] CreateClips()
        {
            var clips = new AudioClip[IdCount()][];
            foreach (Line line in _lines) clips[(int)line.Id] = line.Clips;
            return clips;
        }

        /// <summary>Adds an error for each sound that is missing or cannot be played right.</summary>
        /// <example><code>bank.Check(problems);</code></example>
        public void Check(List<DataProblem> problems)
        {
            if (_mixer == null) Add(problems, "the mixer is not set");
            if (_groups.Length != 4 || Array.Exists(_groups, group => group == null))
            {
                Add(problems, "there must be 4 groups of the mixer");
            }

            foreach (SoundId id in (SoundId[])Enum.GetValues(typeof(SoundId)))
            {
                if (id == SoundId.None) continue;

                Line[] found = Array.FindAll(_lines, line => line.Id == id);
                if (found.Length == 1) CheckLine(found[0], problems);
                else Add(problems, $"{id} is there {found.Length} times, not once");
            }

            CheckLoops(_alleyLoops, "alley loops", problems);
            CheckLoops(_music, "music", problems);
            foreach (DayPhase phase in (DayPhase[])Enum.GetValues(typeof(DayPhase)))
            {
                foreach (SoundId id in GetAlleySounds(phase))
                {
                    Line line = Array.Find(_lines, each => each.Id == id);
                    bool isAlley = line.Group == SoundGroup.Alley && line.Priority == SoundPriority.AlleyOneShot;
                    if (!isAlley) Add(problems, $"{id} is no single sound of the alley, but {phase} has it");
                    if (id == SoundId.Rooster) Add(problems, $"{id} is only for dawn, but {phase} has it");
                }

                if (GetAlleySounds(phase).Count < 2) Add(problems, $"{phase} needs 2 or more sounds of the alley");
            }
        }

        /// <summary>Adds an error for each piece of music that does not end on a bar of 4 beats.</summary>
        /// <example><code>bank.CheckBars(tuning.MusicBpm, problems);</code></example>
        public void CheckBars(float bpm, List<DataProblem> problems)
        {
            float bar = 4f * 60f / bpm;
            foreach (AudioClip clip in _music)
            {
                if (clip == null) continue;

                float length = (float)clip.samples / clip.frequency;
                float error = Mathf.Abs(length - Mathf.Round(length / bar) * bar);
                if (error > MostBarError) Add(problems, $"{clip.name} is no whole number of bars at {bpm} bpm");
            }
        }

        private void CheckLine(Line line, List<DataProblem> problems)
        {
            if (HasGap(line.Clips))
            {
                Add(problems, $"{line.Id} has no clip or an empty slot");
            }

            if (line.GainDb > 0f) Add(problems, $"{line.Id} is above 0 dB, a file cannot play louder than it is");
            if (line.MaxCopies < 1) Add(problems, $"{line.Id} must allow 1 copy or more");
            if (line.Group == SoundGroup.Music) Add(problems, $"{line.Id} is in the group of the music");
        }

        private void CheckLoops(AudioClip[] loops, string label, List<DataProblem> problems)
        {
            if (loops.Length != PhaseCount || HasGap(loops))
            {
                Add(problems, $"{label} must be {PhaseCount} clips");
            }
        }

        // Not Array.IndexOf: in the editor an empty slot is an object that only the == of Unity knows as null.
        private static bool HasGap(AudioClip[] clips) =>
            clips == null || clips.Length == 0 || Array.Exists(clips, clip => clip == null);

        private void Add(List<DataProblem> problems, string message) =>
            problems.Add(new DataProblem(Severity.Error, name, message));

        private static int IdCount()
        {
            int most = 0;
            foreach (SoundId id in (SoundId[])Enum.GetValues(typeof(SoundId))) most = Mathf.Max(most, (int)id);
            return most + 1;
        }

        [Serializable]
        private struct Line
        {
            [Tooltip("Which sound.")]
            public SoundId Id;

            [Tooltip("Variants. The same one never plays twice in a row.")]
            public AudioClip[] Clips;

            [Tooltip("The group whose level it follows.")]
            public SoundGroup Group;

            [Tooltip("Who gives way when too many sounds play.")]
            public SoundPriority Priority;

            [Tooltip("A note of the scale. It gets no random pitch.")]
            public bool IsPitched;

            [Range(-30f, 0f), Tooltip("Its own level in dB.")]
            public float GainDb;

            [Range(1, 8), Tooltip("The most copies at once.")]
            public int MaxCopies;
        }
    }
}
