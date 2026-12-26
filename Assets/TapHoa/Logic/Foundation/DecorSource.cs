namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The raw data of one decor item, copied from its asset and not checked yet. Pass it to
    /// <see cref="CatalogRules.Build"/>, which turns it into a <see cref="DecorDef"/>. Rules: ADR-0003, section 2.
    /// Not thread-safe.
    /// </summary>
    /// <example><code>
    /// var stool = new DecorSource
    /// {
    ///     Id = "decor_stool", ShortName = "Ghế", BuyPrice = 30, Width = 1, Depth = 1,
    ///     AllowedCells = PlaceableCells.Floor | PlaceableCells.Alley, Layer = DecorLayer.Standing,
    ///     HasIcon = true, HasModel = true,
    /// };
    /// </code></example>
    public sealed class DecorSource
    {
        /// <summary>Fixed ID, for example <c>decor_plant_pot</c>.</summary>
        public string Id { get; set; }

        /// <summary>Name shown to the player.</summary>
        public string ShortName { get; set; }

        /// <summary>Price the player pays for one piece, in thousands of dong.</summary>
        public int BuyPrice { get; set; }

        /// <summary>Width in grid cells.</summary>
        public int Width { get; set; }

        /// <summary>Depth in grid cells.</summary>
        public int Depth { get; set; }

        /// <summary>True when the player may turn the piece.</summary>
        public bool CanRotate { get; set; }

        /// <summary>Kinds of cell the piece may stand on.</summary>
        public PlaceableCells AllowedCells { get; set; }

        /// <summary>Layer the piece takes in its cells.</summary>
        public DecorLayer Layer { get; set; }

        /// <summary>True when the piece blocks walking.</summary>
        public bool BlocksPath { get; set; }

        /// <summary>Whether goods are sold from it: design/gdd/extra-shelves.md.</summary>
        /// <example><code>source.IsShelf = true;</code></example>
        public bool IsShelf { get; set; }

        /// <summary>Position in the computer panel.</summary>
        public int SortOrder { get; set; }

        /// <summary>True when the item is no longer sold.</summary>
        public bool Discontinued { get; set; }

        /// <summary>How often the gift machine gives it. None for what the computer sells.</summary>
        public DecorRarity Rarity { get; set; }

        /// <summary>True when the asset has an icon.</summary>
        public bool HasIcon { get; set; }

        /// <summary>True when the asset has a model.</summary>
        public bool HasModel { get; set; }

        /// <summary>ID of the pack that opens it. Null or empty when it is open from the start.</summary>
        public string PackId { get; set; }
    }
}
