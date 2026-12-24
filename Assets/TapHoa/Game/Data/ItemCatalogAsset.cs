using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The list of every item of the game, and the model that stands in for a missing one. Rules: ADR-0003,
    /// sections 1 and 2. Main thread only.
    /// </summary>
    /// <example><code>
    /// var goods = new List&lt;GoodSource&gt;();
    /// var decors = new List&lt;DecorSource&gt;();
    /// var packs = new List&lt;PackSource&gt;();
    /// var emptySlots = new List&lt;(string ListName, int Index)&gt;();
    /// var problems = new List&lt;DataProblem&gt;();
    /// catalogAsset.ReadSources(goods, decors, emptySlots);
    /// catalogAsset.ReadPacks(packs, emptySlots);
    /// ItemCatalog catalog = CatalogRules.Build(goods, decors, packs, problems);
    /// </code></example>
    [CreateAssetMenu(menuName = "TapHoa/Item Catalog")]
    public sealed class ItemCatalogAsset : ScriptableObject
    {
        /// <summary>Name of the goods list in a report of empty slots.</summary>
        public const string GoodsListName = "Goods";

        /// <summary>Name of the decor list in a report of empty slots.</summary>
        public const string DecorListName = "Decors";

        /// <summary>Name of the pack list in a report of empty slots.</summary>
        public const string PackListName = "Packs";

        [SerializeField, Tooltip("Every kind of goods, in catalog order. No unit.")]
        private GoodAsset[] _goods = new GoodAsset[0];

        [SerializeField, Tooltip("Every decor item, in catalog order. No unit.")]
        private DecorAsset[] _decors = new DecorAsset[0];

        [SerializeField, Tooltip("Every pack, in catalog order. No unit.")]
        private PackAsset[] _packs = new PackAsset[0];

        [SerializeField, Tooltip("Mesh used for a decor item without a model. Metres.")]
        private Mesh _fallbackModel;

        /// <summary>The goods slots as edited. A slot may be empty (null).</summary>
        /// <example><code>for (int i = 0; i &lt; catalogAsset.Goods.Count; i++) { }</code></example>
        public IReadOnlyList<GoodAsset> Goods => _goods;

        /// <summary>The decor slots as edited. A slot may be empty (null).</summary>
        /// <example><code>for (int i = 0; i &lt; catalogAsset.Decors.Count; i++) { }</code></example>
        public IReadOnlyList<DecorAsset> Decors => _decors;

        /// <summary>The pack slots as edited. A slot may be empty (null).</summary>
        /// <example><code>for (int i = 0; i &lt; catalogAsset.Packs.Count; i++) { }</code></example>
        public IReadOnlyList<PackAsset> Packs => _packs;

        /// <summary>Mesh used for a decor item without a model.</summary>
        /// <example><code>Mesh mesh = decor.Model != null ? decor.Model : catalogAsset.FallbackModel;</code></example>
        public Mesh FallbackModel => _fallbackModel;

        /// <summary>
        /// Copies every listed item, in list order, and reports each empty slot, which is skipped. Adds to the
        /// three lists without clearing them, and logs nothing.
        /// </summary>
        /// <param name="goods">The data of the goods is added here.</param>
        /// <param name="decors">The data of the decor is added here.</param>
        /// <param name="emptySlots">
        /// <see cref="GoodsListName"/> or <see cref="DecorListName"/>, with the position of the slot in that
        /// list, counted from 0.
        /// </param>
        /// <example><code>catalogAsset.ReadSources(goods, decors, emptySlots);</code></example>
        public void ReadSources(
            List<GoodSource> goods, List<DecorSource> decors, List<(string ListName, int Index)> emptySlots)
        {
            for (int i = 0; i < _goods.Length; i++)
            {
                if (_goods[i] != null) goods.Add(_goods[i].ToSource());
                else emptySlots.Add((GoodsListName, i));
            }

            for (int i = 0; i < _decors.Length; i++)
            {
                if (_decors[i] != null) decors.Add(_decors[i].ToSource());
                else emptySlots.Add((DecorListName, i));
            }
        }

        /// <summary>Copies every listed pack, in list order, in the same way as <see cref="ReadSources"/>.</summary>
        /// <param name="packs">The data of the packs is added here.</param>
        /// <param name="emptySlots"><see cref="PackListName"/> with the position of each empty slot.</param>
        /// <example><code>catalogAsset.ReadPacks(packs, emptySlots);</code></example>
        public void ReadPacks(List<PackSource> packs, List<(string ListName, int Index)> emptySlots)
        {
            for (int i = 0; i < _packs.Length; i++)
            {
                if (_packs[i] != null) packs.Add(_packs[i].ToSource());
                else emptySlots.Add((PackListName, i));
            }
        }
    }
}
