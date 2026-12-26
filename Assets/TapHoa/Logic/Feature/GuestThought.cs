namespace TapHoa.Logic.Feature
{
    /// <summary>What a guest has in mind. design/gdd/guest-thoughts.md, States and Transitions.</summary>
    public enum ThoughtKind : byte
    {
        /// <summary>Nothing to show but the face.</summary>
        None,

        /// <summary>Wants this good.</summary>
        Good,

        /// <summary>Did not get this good: its shelf was empty.</summary>
        Missing,

        /// <summary>Takes a basket.</summary>
        Basket,

        /// <summary>Wants to pay.</summary>
        Pay,
    }

    /// <summary>The face of a guest.</summary>
    public enum GuestMood : byte
    {
        /// <summary>Smiles.</summary>
        Happy,

        /// <summary>One thing went wrong.</summary>
        SoSo,

        /// <summary>Two things or more went wrong.</summary>
        Sad,
    }

    /// <summary>What a guest thinks right now.</summary>
    /// <example><code>if (thoughts.TryGet(out GuestThought thought)) Draw(thought.Kind, thought.GoodId, thought.Mood);</code></example>
    public readonly struct GuestThought
    {
        /// <summary>The kind of thing.</summary>
        public readonly ThoughtKind Kind;

        /// <summary>The good, for <see cref="ThoughtKind.Good"/> and <see cref="ThoughtKind.Missing"/>. Else null.</summary>
        public readonly string GoodId;

        /// <summary>The face.</summary>
        public readonly GuestMood Mood;

        /// <summary>Takes the values as they are.</summary>
        public GuestThought(ThoughtKind kind, string goodId, GuestMood mood)
        {
            Kind = kind;
            GoodId = goodId;
            Mood = mood;
        }
    }
}
