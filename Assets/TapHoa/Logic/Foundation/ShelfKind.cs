namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// What a shelf looks like and does. The player buys each kind once, as a pack. Rules: design/gdd/shelf-kinds.md.
    /// The scene keeps the numbers: never change them.
    /// </summary>
    /// <example><code>bool isCold = kinds.KindOf(shelf.GoodId) == ShelfKind.IceBox;</code></example>
    public enum ShelfKind : byte
    {
        /// <summary>Takes any goods. Every shop has it from the start. A pack of goods and decor also says this.</summary>
        Wood = 0,

        /// <summary>Cold drinks: guests like to take one more.</summary>
        IceBox = 1,

        /// <summary>Hangs in front of the eyes: more guests come here.</summary>
        Hanging = 2,

        /// <summary>Jars at the counter: guests take a sweet before they queue.</summary>
        CandyJar = 3,

        /// <summary>Ice cream: guests like to take one more.</summary>
        Freezer = 4,
    }
}
