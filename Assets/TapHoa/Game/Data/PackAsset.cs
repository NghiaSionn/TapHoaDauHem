using System;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// One pack of goods and decor that the player opens together, edited in the Inspector. The file is named after the
    /// ID. The items point at their pack, not the other way round. Rules: ADR-0003, section 7. Main thread only.
    /// </summary>
    /// <example><code>PackSource source = coffeeAsset.ToSource(); // for Logic</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Pack")]
    public sealed class PackAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Fixed ID, pack_ then a-z, 0-9 or _. Same as the file name. No unit.")]
        private string _id;

        [SerializeField, Tooltip("Name shown to the player. Characters, at most 10.")]
        private string _shortName;

        [SerializeField, Tooltip("Thousands of dong for opening it, from 50 to 2000.")]
        private int _price = 150;

        [SerializeField, Tooltip("Position among the packs of the computer panel, lowest first. No unit.")]
        private int _sortOrder;

        [SerializeField, Range(1, 100), Tooltip("The shop must have this level first. No unit.")]
        private int _level = 1;

        [SerializeField, Tooltip("Wood for goods and decor. Any other kind: the pack brings only this kind of shelf.")]
        private ShelfKind _kind;

        [SerializeField, Tooltip("The goods that the kind of shelf is for.")]
        private GoodAsset[] _shelfGoods = Array.Empty<GoodAsset>();

        [SerializeField, Tooltip("Picture of the kind of shelf on its cell. Empty for goods and decor.")]
        private Sprite _icon;

        /// <summary>Picture of the kind of shelf. Null for a pack of goods and decor.</summary>
        public Sprite Icon => _icon;

        /// <summary>The ID as edited.</summary>
        /// <example><code>source.PackId = _pack.Id;</code></example>
        public string Id => _id;

        /// <summary>Copies the current data to a new object for Logic. Checks nothing.</summary>
        /// <example><code>packs.Add(coffeeAsset.ToSource());</code></example>
        public PackSource ToSource() => new PackSource
        {
            Id = _id,
            ShortName = _shortName,
            Price = _price,
            SortOrder = _sortOrder,
            Level = _level,
            Kind = _kind,
            ShelfGoods = Array.ConvertAll(_shelfGoods, good => good == null ? string.Empty : good.ToSource().Id),
        };
    }
}
