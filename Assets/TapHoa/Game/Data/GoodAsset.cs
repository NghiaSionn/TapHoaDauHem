using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// One kind of goods, edited in the Inspector. The file is named after the ID. Rules: ADR-0003, sections 1 and 2.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// GoodSource source = noodleAsset.ToSource(); // numbers and flags, for Logic
    /// Sprite icon = noodleAsset.Icon;             // stays in Game
    /// </code></example>
    [CreateAssetMenu(menuName = "TapHoa/Good")]
    public sealed class GoodAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Fixed ID, good_ then a-z, 0-9 or _. Same as the file name. No unit.")]
        private string _id;

        [SerializeField, Tooltip("Name shown to the player. Characters, at most 10.")]
        private string _shortName;

        [SerializeField, Tooltip("Thousands of dong for one unit.")]
        private int _buyPrice = 1;

        [SerializeField, Tooltip("Thousands of dong for one unit.")]
        private int _sellPrice = 2;

        [SerializeField, Tooltip("Units in one box.")]
        private int _unitsPerBox = 6;

        [SerializeField, Tooltip("Colour of the box tape. RGB, no unit.")]
        private Color _tapeColor = Color.white;

        [SerializeField, Tooltip("Pattern of the box tape. No unit.")]
        private TapePattern _tapePattern;

        [SerializeField, Tooltip("Picture in the computer panel and on the box. No unit.")]
        private Sprite _icon;

        [SerializeField, Tooltip("The part of the day in which guests want it more. No unit.")]
        private BusyTime _busyTime;

        [SerializeField, Tooltip("What the goods sound like. None means not set yet.")]
        private SoundMaterial _soundMaterial;

        [SerializeField, Tooltip("Position in the computer panel, lowest first. No unit.")]
        private int _sortOrder;

        [SerializeField, Tooltip("On when the item is no longer sold.")]
        private bool _discontinued;

        [SerializeField, Tooltip("The pack that opens the item. Empty when it is open from the start. No unit.")]
        private PackAsset _pack;

        /// <summary>Colour of the box tape.</summary>
        /// <example><code>tapeRenderer.color = good.TapeColor;</code></example>
        public Color TapeColor => _tapeColor;

        /// <summary>Pattern of the box tape.</summary>
        /// <example><code>bool isDotted = good.TapePattern == TapePattern.Dots;</code></example>
        public TapePattern TapePattern => _tapePattern;

        /// <summary>Picture of the goods, or null when not set.</summary>
        /// <example><code>image.sprite = good.Icon;</code></example>
        public Sprite Icon => _icon;

        /// <summary>What the goods sound like.</summary>
        /// <example><code>SoundMaterial material = good.SoundMaterial;</code></example>
        public SoundMaterial SoundMaterial => _soundMaterial;

        /// <summary>Copies the current data to a new object for Logic. Checks nothing.</summary>
        /// <example><code>goods.Add(noodleAsset.ToSource());</code></example>
        public GoodSource ToSource() => new GoodSource
        {
            Id = _id,
            ShortName = _shortName,
            BuyPrice = _buyPrice,
            SellPrice = _sellPrice,
            UnitsPerBox = _unitsPerBox,
            SortOrder = _sortOrder,
            Discontinued = _discontinued,
            BusyTime = _busyTime,
            HasIcon = _icon != null,
            HasSound = _soundMaterial != SoundMaterial.None,
            PackId = _pack == null ? null : _pack.Id,
        };
    }
}
