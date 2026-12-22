namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// What a kind of goods is made of, which decides how it sounds when handled. Rules: ADR-0011.
    /// </summary>
    /// <example><code>bool hasSound = material != SoundMaterial.None;</code></example>
    public enum SoundMaterial : byte
    {
        /// <summary>Not set yet.</summary>
        None,

        /// <summary>Glossy wrapper, like instant noodles.</summary>
        Wrapper,

        /// <summary>Metal can, like a soft drink.</summary>
        Can,

        /// <summary>Puffed snack bag.</summary>
        SnackBag,

        /// <summary>Small pieces of candy.</summary>
        Candy,
    }
}
