namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// What a shelf looks like and does. The player buys each kind once, as a pack. Rules: design/gdd/shelf-kinds.md.
    /// The scene keeps the numbers: never change them.
    /// </summary>
    /// <example><code>bool isCold = kinds.KindOf(shelf.GoodId) == ShelfKind.IceBox;</code></example>
    public enum ShelfKind : byte
    {
        /// <summary>The rack of steel and boards. Takes any goods. Every shop has it from the start. A pack of goods and decor also says this.</summary>
        Wood = 0,

        /// <summary>Cold drinks: guests like to take one more.</summary>
        IceBox = 1,

        /// <summary>Hangs in front of the eyes: more guests come here.</summary>
        Hanging = 2,

        /// <summary>Jars at the counter: guests take a sweet before they queue.</summary>
        CandyJar = 3,

        /// <summary>Ice cream: guests like to take one more.</summary>
        Freezer = 4,

        /// <summary>A show case with warm light, for bread and cakes: more guests come here and pay a little more.</summary>
        Bakery = 5,

        /// <summary>Bins and sacks, for rice and eggs: guests like to take one more.</summary>
        RiceStall = 6,

        /// <summary>A rack for bottles and heavy bags: guests in the queue remember what the kitchen lacks.</summary>
        Pantry = 7,

        /// <summary>A pile of cartons, for noodles: whole cartons are cheaper to order.</summary>
        Pallet = 8,

        /// <summary>A stand that turns, for small things: more guests come here and pay a little more.</summary>
        Carousel = 9,

        /// <summary>The stall for fruit and greens: guests like to take one more and pay a little more.</summary>
        Market = 10,
    }
}
