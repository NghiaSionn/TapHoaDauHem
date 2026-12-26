using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>Kinds of cell a decor piece may stand on. Combine them with <c>|</c>.</summary>
    /// <example><code>bool fitsAlley = (decor.AllowedCells &amp; PlaceableCells.Alley) != 0;</code></example>
    [Flags]
    public enum PlaceableCells
    {
        /// <summary>No cell.</summary>
        None = 0,

        /// <summary>The floor inside the shop.</summary>
        Floor = 1,

        /// <summary>The strip of alley in front of the door.</summary>
        Alley = 2,
    }

    /// <summary>Layer of a decor piece. A cell holds one piece of each layer.</summary>
    /// <example><code>bool isRug = decor.Layer == DecorLayer.Floor;</code></example>
    public enum DecorLayer
    {
        /// <summary>Lies flat, like a rug. Other pieces may stand on it.</summary>
        Floor,

        /// <summary>Stands up, like a stool.</summary>
        Standing,
    }

    /// <summary>
    /// One decor item that passed the checks of <see cref="CatalogRules"/>. Immutable and thread-safe.
    /// </summary>
    /// <example><code>
    /// if (catalog.TryGetDecor("decor_stool", out DecorDef stool)) wallet -= stool.BuyPrice;
    /// </code></example>
    public sealed class DecorDef
    {
        /// <param name="packId">Null when it is open from the start.</param>
        internal DecorDef(DecorSource source, string packId = null)
        {
            Id = source.Id;
            ShortName = source.ShortName ?? string.Empty;
            BuyPrice = source.BuyPrice;
            Width = source.Width;
            Depth = source.Depth;
            CanRotate = source.CanRotate;
            AllowedCells = source.AllowedCells;
            Layer = source.Layer;
            BlocksPath = source.BlocksPath;
            IsShelf = source.IsShelf;
            SortOrder = source.SortOrder;
            Discontinued = source.Discontinued;
            PackId = packId;
            Rarity = source.Rarity;
        }

        /// <summary>Fixed ID, for example <c>decor_plant_pot</c>.</summary>
        public string Id { get; }

        /// <summary>Name shown to the player. Never null.</summary>
        public string ShortName { get; }

        /// <summary>Price the player pays for one piece, in thousands of dong.</summary>
        public int BuyPrice { get; }

        /// <summary>Width in grid cells.</summary>
        public int Width { get; }

        /// <summary>Depth in grid cells.</summary>
        public int Depth { get; }

        /// <summary>True when the player may turn the piece.</summary>
        public bool CanRotate { get; }

        /// <summary>Kinds of cell the piece may stand on.</summary>
        public PlaceableCells AllowedCells { get; }

        /// <summary>Layer the piece takes in its cells.</summary>
        public DecorLayer Layer { get; }

        /// <summary>True when the piece blocks walking.</summary>
        public bool BlocksPath { get; }

        /// <summary>
        /// Whether goods are sold from it. The cells in front of a shelf, on the side of the street, stay free.
        /// </summary>
        /// <example><code>if (decor.IsShelf) shelves++;</code></example>
        public bool IsShelf { get; }

        /// <summary>Position in the computer panel.</summary>
        public int SortOrder { get; }

        /// <summary>True when the item is no longer sold.</summary>
        public bool Discontinued { get; }

        /// <summary>ID of the pack that opens it, or null when it is open from the start.</summary>
        /// <example><code>bool canBuy = unlocks.IsOpen(decor.PackId);</code></example>
        public string PackId { get; }

        /// <summary>How often the gift machine gives it. None for what the computer sells.</summary>
        public DecorRarity Rarity { get; }

        /// <summary>True when only the gift machine gives it.</summary>
        public bool IsPrize => Rarity != DecorRarity.None;
    }
}
