using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// One decor item, edited in the Inspector. The file is named after the ID. Rules: ADR-0003, sections 1 and 2.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// DecorSource source = stoolAsset.ToSource(); // numbers and flags, for Logic
    /// Mesh model = stoolAsset.Model;              // stays in Game
    /// </code></example>
    [CreateAssetMenu(menuName = "TapHoa/Decor")]
    public sealed class DecorAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Fixed ID, decor_ then a-z, 0-9 or _. Same as the file name. No unit.")]
        private string _id;

        [SerializeField, Tooltip("Name shown to the player. Characters, at most 10.")]
        private string _shortName;

        [SerializeField, Tooltip("Thousands of dong for one piece.")]
        private int _buyPrice = 1;

        [SerializeField, Tooltip("Grid cells.")]
        private int _width = 1;

        [SerializeField, Tooltip("Grid cells.")]
        private int _depth = 1;

        [SerializeField, Tooltip("On when the player may turn the piece.")]
        private bool _canRotate = true;

        [SerializeField, Tooltip("Kinds of cell the piece may stand on. No unit.")]
        private PlaceableCells _allowedCells = PlaceableCells.Floor | PlaceableCells.Alley;

        [SerializeField, Tooltip("Layer the piece takes in its cells. No unit.")]
        private DecorLayer _layer = DecorLayer.Standing;

        [SerializeField, Tooltip("On when the piece blocks walking.")]
        private bool _blocksPath;

        [SerializeField, Tooltip("On when the shop sells goods from it. It then faces the street and cannot turn.")]
        private bool _isShelf;

        [SerializeField, Tooltip("Position in the computer panel, lowest first. No unit.")]
        private int _sortOrder;

        [SerializeField, Tooltip("On when the item is no longer sold.")]
        private bool _discontinued;

        [SerializeField, Tooltip("The pack that opens the item. Empty when it is open from the start. No unit.")]
        private PackAsset _pack;

        [SerializeField, Tooltip("How often the gift machine gives it. None: the computer sells it. No unit.")]
        private DecorRarity _rarity;

        [SerializeField, Tooltip("Picture in the computer panel. No unit.")]
        private Sprite _icon;

        [SerializeField, Tooltip("Mesh shown in the shop. Metres.")]
        private Mesh _model;

        [SerializeField, Tooltip("For a piece with a picture of its own. Empty for the colours all clay shares. No unit.")]
        private Material _material;

        /// <summary>Picture of the piece, or null when not set.</summary>
        /// <example><code>image.sprite = decor.Icon;</code></example>
        public Sprite Icon => _icon;

        /// <summary>
        /// Mesh of the piece, or null when not set. Then use <see cref="ItemCatalogAsset.FallbackModel"/>.
        /// </summary>
        /// <example><code>Mesh mesh = decor.Model != null ? decor.Model : catalog.FallbackModel;</code></example>
        public Mesh Model => _model;

        /// <summary>Material of a piece with a picture of its own, or null for the one all clay shares.</summary>
        /// <example><code>renderer.sharedMaterial = decor.Material != null ? decor.Material : clay;</code></example>
        public Material Material => _material;

        /// <summary>Copies the current data to a new object for Logic. Checks nothing.</summary>
        /// <example><code>decors.Add(stoolAsset.ToSource());</code></example>
        public DecorSource ToSource() => new DecorSource
        {
            Id = _id,
            ShortName = _shortName,
            BuyPrice = _buyPrice,
            Width = _width,
            Depth = _depth,
            CanRotate = _canRotate,
            AllowedCells = _allowedCells,
            Layer = _layer,
            BlocksPath = _blocksPath,
            IsShelf = _isShelf,
            SortOrder = _sortOrder,
            Discontinued = _discontinued,
            Rarity = _rarity,
            HasIcon = _icon != null,
            HasModel = _model != null,
            PackId = _pack == null ? null : _pack.Id,
        };
    }
}
