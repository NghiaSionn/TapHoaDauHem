using System.Collections.Generic;

namespace TapHoa.Logic.Presentation
{
    /// <summary>The four groups of design/gdd/asmr-audio.md, rule 1.</summary>
    /// <example><code>float level = levels.Db(SoundGroup.Alley);</code></example>
    public enum SoundGroup : byte
    {
        /// <summary>Everything that happens in the shop.</summary>
        Sfx,

        /// <summary>The panel, the buttons, the money and the guide.</summary>
        Ui,

        /// <summary>The alley, both the background and the single sounds.</summary>
        Alley,

        /// <summary>The music.</summary>
        Music,
    }

    /// <summary>Which sound gives way when too many play at once, the lowest first.</summary>
    /// <example><code>bool isCut = SoundPriority.AlleyOneShot &lt; SoundPriority.Ui;</code></example>
    public enum SoundPriority : byte
    {
        /// <summary>Single sounds of the alley.</summary>
        AlleyOneShot,

        /// <summary>Steps of customers.</summary>
        CustomerStep,

        /// <summary>The other sounds of the shop.</summary>
        Sfx,

        /// <summary>The UI.</summary>
        Ui,
    }

    /// <summary>What the rules need to know about one sound of the sound bank.</summary>
    /// <example><code>var beep = new SoundDef(SoundGroup.Sfx, SoundPriority.Sfx, true, 0f, 4, new[] { 0.2f });</code></example>
    public sealed class SoundDef
    {
        /// <summary>Creates the description of one sound.</summary>
        public SoundDef(
            SoundGroup group, SoundPriority priority, bool isPitched, float gainDb, int maxCopies,
            IReadOnlyList<float> clipLengths)
        {
            Group = group;
            Priority = priority;
            IsPitched = isPitched;
            GainDb = gainDb;
            MaxCopies = maxCopies;
            ClipLengths = clipLengths;
        }

        /// <summary>The group whose level it follows.</summary>
        public SoundGroup Group { get; }

        /// <summary>Who gives way when every voice is taken.</summary>
        public SoundPriority Priority { get; }

        /// <summary>True for a note of the scale, which never gets a random pitch.</summary>
        public bool IsPitched { get; }

        /// <summary>Its own level. Never above 0: Unity cannot play a file louder than it is.</summary>
        public float GainDb { get; }

        /// <summary>The most copies at once.</summary>
        public int MaxCopies { get; }

        /// <summary>Seconds, one number for each variant.</summary>
        public IReadOnlyList<float> ClipLengths { get; }
    }

    /// <summary>One sound to play, before a variant is chosen.</summary>
    /// <example><code>into.Add(new SoundCall(SoundId.TillCoins, delay: 0.12f));</code></example>
    public readonly struct SoundCall
    {
        /// <summary>Which sound.</summary>
        public readonly SoundId Id;

        /// <summary>The step of the scale, 0 for the root. Only for a sound with a pitch.</summary>
        public readonly int ScaleStep;

        /// <summary>Quieter by this much, 0 or less.</summary>
        public readonly float ExtraDb;

        /// <summary>Seconds from now.</summary>
        public readonly float Delay;

        /// <summary>Creates a call.</summary>
        public SoundCall(SoundId id, int scaleStep = 0, float extraDb = 0f, float delay = 0f)
        {
            Id = id;
            ScaleStep = scaleStep;
            ExtraDb = extraDb;
            Delay = delay;
        }
    }

    /// <summary>How to play one call.</summary>
    /// <example><code>source.pitch = pick.Pitch;</code></example>
    public readonly struct SoundPick
    {
        /// <summary>Which clip of the sound.</summary>
        public readonly int Variant;

        /// <summary>1 is the pitch of the file.</summary>
        public readonly float Pitch;

        /// <summary>0 to 1.</summary>
        public readonly float Volume;

        internal SoundPick(int variant, float pitch, float volume)
        {
            Variant = variant;
            Pitch = pitch;
            Volume = volume;
        }
    }
}
