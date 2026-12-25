namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// How often a toy comes out of the gift machine. Rules: design/gdd/gift-machine.md. The numbers are in the item
    /// assets: never change them.
    /// </summary>
    /// <example><code>if (decor.Rarity == DecorRarity.Epic) PlayFanfare();</code></example>
    public enum DecorRarity : byte
    {
        /// <summary>Not a toy of the machine: the computer sells it.</summary>
        None = 0,

        /// <summary>Most turns.</summary>
        Common = 1,

        /// <summary>One turn in five.</summary>
        Rare = 2,

        /// <summary>Hardly ever.</summary>
        Epic = 3,
    }
}
