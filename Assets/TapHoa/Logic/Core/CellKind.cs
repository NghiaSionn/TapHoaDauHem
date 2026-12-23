namespace TapHoa.Logic.Core
{
    /// <summary>What a cell of the shop grid is. Rules: design/gdd/shop-layout.md, core rule 2.</summary>
    public enum CellKind : byte
    {
        /// <summary>Not part of the shop. Nobody walks here.</summary>
        Outside,

        /// <summary>Floor inside the shop. Takes decor.</summary>
        Floor,

        /// <summary>The strip of alley in front of the door. Takes decor.</summary>
        Alley,

        /// <summary>Kept free for walking, queueing and boxes. Takes no decor.</summary>
        Aisle,

        /// <summary>Under a shelf, the counter or the computer. Nobody walks here.</summary>
        Blocked,
    }

    /// <summary>Questions about a <see cref="CellKind"/>.</summary>
    public static class CellKindExtensions
    {
        /// <summary>True when the shopkeeper and customers may stand on a cell of this kind.</summary>
        /// <example><code>if (!layout.KindAt(cell).IsWalkable()) return;</code></example>
        public static bool IsWalkable(this CellKind kind) =>
            kind == CellKind.Floor || kind == CellKind.Alley || kind == CellKind.Aisle;
    }
}
