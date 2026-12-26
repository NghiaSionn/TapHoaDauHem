using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The pictures, meshes and sound materials of the items, looked up by the same ID as in
    /// <see cref="IItemCatalog"/>. Only items the catalog holds are known, discontinued ones included. The
    /// tables are filled once, in the constructor, and a lookup allocates nothing. Rules: ADR-0003, section 2,
    /// and ADR-0011. Main thread only.
    /// </summary>
    /// <example><code>
    /// var visuals = new ItemVisuals(catalogAsset, catalog);
    /// if (visuals.TryGetGood("good_noodle", out ItemVisuals.GoodVisual noodle)) image.sprite = noodle.Icon;
    /// </code></example>
    public sealed class ItemVisuals
    {
        private readonly Dictionary<string, GoodVisual> _goods =
            new Dictionary<string, GoodVisual>(StringComparer.Ordinal);

        private readonly Dictionary<string, DecorVisual> _decors =
            new Dictionary<string, DecorVisual>(StringComparer.Ordinal);

        private readonly Dictionary<string, Sprite> _packs = new Dictionary<string, Sprite>(StringComparer.Ordinal);

        /// <summary>
        /// Reads every item of <paramref name="catalogAsset"/> that <paramref name="catalog"/> holds. Empty slots
        /// are skipped. Of two assets with the same ID the first is used, as in the catalog.
        /// </summary>
        /// <param name="catalogAsset">The assets with the pictures, and the fallback model.</param>
        /// <param name="catalog">The catalog built from the same assets.</param>
        /// <exception cref="ArgumentNullException">A parameter is missing.</exception>
        /// <example><code>var visuals = new ItemVisuals(catalogAsset, catalog);</code></example>
        public ItemVisuals(ItemCatalogAsset catalogAsset, IItemCatalog catalog)
        {
            if (catalogAsset == null) throw new ArgumentNullException(nameof(catalogAsset));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            AddGoods(catalogAsset.Goods, catalog);
            AddDecors(catalogAsset.Decors, catalogAsset.FallbackModel, catalog);
            foreach (PackAsset pack in catalogAsset.Packs)
            {
                if (pack != null && pack.Icon != null && pack.Id != null) _packs.TryAdd(pack.Id, pack.Icon);
            }
        }

        /// <summary>Finds the picture of a pack that brings a kind of shelf.</summary>
        /// <returns>False for a pack of goods and decor.</returns>
        /// <example><code>if (visuals.TryGetPack(pack.Id, out Sprite shelf)) image.sprite = shelf;</code></example>
        public bool TryGetPack(string id, out Sprite icon)
        {
            icon = null;
            return id != null && _packs.TryGetValue(id, out icon);
        }

        /// <summary>Finds what goods look and sound like.</summary>
        /// <returns>False when the catalog has no goods with this ID. Null is allowed.</returns>
        /// <example><code>if (visuals.TryGetGood(id, out var good)) tape.color = good.TapeColor;</code></example>
        public bool TryGetGood(string id, out GoodVisual visual)
        {
            visual = default;
            return id != null && _goods.TryGetValue(id, out visual);
        }

        /// <summary>Finds what a decor item looks like.</summary>
        /// <returns>False when the catalog has no decor item with this ID. Null is allowed.</returns>
        /// <example><code>if (visuals.TryGetDecor(id, out var decor)) image.sprite = decor.Icon;</code></example>
        public bool TryGetDecor(string id, out DecorVisual visual)
        {
            visual = default;
            return id != null && _decors.TryGetValue(id, out visual);
        }

        private void AddGoods(IReadOnlyList<GoodAsset> assets, IItemCatalog catalog)
        {
            for (int i = 0; i < assets.Count; i++)
            {
                GoodAsset asset = assets[i];
                if (asset == null) continue;

                string id = asset.ToSource().Id;
                if (!catalog.TryGetGood(id, out _) || _goods.ContainsKey(id)) continue;

                SoundMaterial material =
                    asset.SoundMaterial == SoundMaterial.None ? SoundMaterial.Wrapper : asset.SoundMaterial;
                _goods.Add(id, new GoodVisual(
                    asset.Icon, asset.TapeColor, asset.TapePattern, material, asset.ToSource().BusyTime));
            }
        }

        private void AddDecors(IReadOnlyList<DecorAsset> assets, Mesh fallbackModel, IItemCatalog catalog)
        {
            for (int i = 0; i < assets.Count; i++)
            {
                DecorAsset asset = assets[i];
                if (asset == null) continue;

                string id = asset.ToSource().Id;
                if (!catalog.TryGetDecor(id, out _) || _decors.ContainsKey(id)) continue;

                Mesh model = asset.Model != null ? asset.Model : fallbackModel;
                _decors.Add(id, new DecorVisual(asset.Icon, model, asset.Material));
            }
        }

        /// <summary>What one kind of goods looks and sounds like.</summary>
        /// <example><code>
        /// if (visuals.TryGetGood(id, out ItemVisuals.GoodVisual good)) image.sprite = good.Icon;
        /// </code></example>
        public readonly struct GoodVisual
        {
            internal GoodVisual(
                Sprite icon, Color tapeColor, TapePattern tapePattern, SoundMaterial soundMaterial, BusyTime busyTime)
            {
                BusyTime = busyTime;
                Icon = icon;
                TapeColor = tapeColor;
                TapePattern = tapePattern;
                SoundMaterial = soundMaterial;
            }

            /// <summary>Picture of the goods.</summary>
            /// <example><code>image.sprite = good.Icon;</code></example>
            public Sprite Icon { get; }

            /// <summary>Colour of the box tape.</summary>
            /// <example><code>tapeRenderer.color = good.TapeColor;</code></example>
            public Color TapeColor { get; }

            /// <summary>Pattern of the box tape.</summary>
            /// <example><code>bool isDotted = good.TapePattern == TapePattern.Dots;</code></example>
            public TapePattern TapePattern { get; }

            /// <summary>
            /// What the goods sound like. Never None: goods without a material get
            /// <see cref="TapHoa.Logic.Foundation.SoundMaterial.Wrapper"/>.
            /// </summary>
            /// <example><code>SoundMaterial material = good.SoundMaterial;</code></example>
            public SoundMaterial SoundMaterial { get; }

            /// <summary>The part of the day in which guests want it more.</summary>
            public BusyTime BusyTime { get; }
        }

        /// <summary>What one decor item looks like.</summary>
        /// <example><code>
        /// if (visuals.TryGetDecor(id, out ItemVisuals.DecorVisual decor)) image.sprite = decor.Icon;
        /// </code></example>
        public readonly struct DecorVisual
        {
            internal DecorVisual(Sprite icon, Mesh model, Material material)
            {
                Icon = icon;
                Model = model;
                Material = material;
            }

            /// <summary>Picture of the piece.</summary>
            /// <example><code>image.sprite = decor.Icon;</code></example>
            public Sprite Icon { get; }

            /// <summary>
            /// Mesh of the piece, or the fallback model when it has none. Null when neither is set.
            /// </summary>
            /// <example><code>if (decor.Model != null) meshFilter.sharedMesh = decor.Model;</code></example>
            public Mesh Model { get; }

            /// <summary>Material of a piece with a picture of its own. Null for the one all clay shares.</summary>
            /// <example><code>if (decor.Material != null) renderer.sharedMaterial = decor.Material;</code></example>
            public Material Material { get; }
        }
    }
}
