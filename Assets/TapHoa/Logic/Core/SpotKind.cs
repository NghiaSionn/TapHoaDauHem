namespace TapHoa.Logic.Core
{
    /// <summary>What the shopkeeper does at a spot of the shop. Rules: ADR-0008.</summary>
    public enum SpotKind : byte
    {
        /// <summary>Takes money from customers.</summary>
        Counter,

        /// <summary>Orders goods and buys decor.</summary>
        Computer,

        /// <summary>Picks up the boxes that were delivered.</summary>
        Delivery,

        /// <summary>Puts goods on a shelf.</summary>
        Shelf,

        /// <summary>In front of the machine with the toy eggs. It works like the computer.</summary>
        GiftMachine,
    }
}
