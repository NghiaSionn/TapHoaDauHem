using System;
using System.Collections.Generic;
using System.Linq;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The <see cref="IUnlocks"/> of the game and its part of the save file. <see cref="PackShop"/> opens packs. The lists
    /// are made again only when a pack opens, so reading them allocates nothing. Rules: design/gdd/unlocks.md; ADR-0004,
    /// section 9. Main thread only.
    /// </summary>
    /// <example><code>
    /// var unlocks = new Unlocks(catalog, json, log);
    /// saveService.Register(unlocks);
    /// </code></example>
    public sealed class Unlocks : IUnlocks, ILaterSaveSection
    {
        private const int Version = 1;

        private readonly IItemCatalog _catalog;
        private readonly IJson _json;
        private readonly ILog _log;

        // In the order in which they were opened.
        private readonly List<string> _open = new List<string>();

        /// <summary>Starts with every pack closed.</summary>
        /// <example><code>var unlocks = new Unlocks(catalog, json, log);</code></example>
        public Unlocks(IItemCatalog catalog, IJson json, ILog log)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            UpdateLists();
        }

        /// <inheritdoc/>
        public IReadOnlyList<GoodDef> OpenGoods { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<DecorDef> OpenDecor { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<PackDef> ClosedPacks { get; private set; }

        /// <summary>
        /// True once a shelf has started to sell other goods, ever. The guide shows it only the first time.
        /// </summary>
        public bool HasSwapped { get; private set; }

        /// <inheritdoc/>
        public string Key => "unlocks";

        /// <inheritdoc/>
        public int LoadOrder => 15;

        /// <summary>True: the list only ever gets longer, so an old one doubles nothing.</summary>
        public bool CanRestoreFromBackup => true;

        /// <inheritdoc/>
        public event Action<string> PackOpened;

        /// <inheritdoc/>
        public int OpenPackCount { get; private set; }

        /// <inheritdoc/>
        public bool IsOpen(string packId) => packId == null || _open.Contains(packId);

        /// <summary>
        /// Opens a pack without asking for money, and tells nobody. For loading, when the shop holds something that only
        /// this pack gives. A pack that is open or unknown changes nothing.
        /// </summary>
        /// <example><code>unlocks.OpenOwned(good.PackId);</code></example>
        public void OpenOwned(string packId)
        {
            if (!TryAdd(packId)) return;

            _log.Warning($"Unlocks: {packId} was paid, or the shop has something of it, so it is open");
            UpdateLists();
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(
            new UnlocksSaveData { v = Version, packs = _open.ToArray(), swapped_once = HasSwapped });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out UnlocksSaveData data) || data.v != Version || data.packs == null) return false;

            Clear();
            HasSwapped = data.swapped_once;
            foreach (string packId in data.packs)
            {
                if (!TryAdd(packId) && !_open.Contains(packId)) _log.Warning($"Unlocks: dropped the pack {packId}");
            }

            UpdateLists();
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            Clear();
            UpdateLists();
        }

        /// <summary>Every pack is closed, except those of what the shop still has: see <see cref="OwnedPacks"/>.</summary>
        public void SetDamaged() => SetNewGame();

        /// <summary>Opens a pack that was paid.</summary>
        internal void Open(string packId)
        {
            if (!TryAdd(packId)) return;

            UpdateLists();
            PackOpened?.Invoke(packId);
        }

        internal void MarkSwapped() => HasSwapped = true;

        private bool TryAdd(string packId)
        {
            if (!_catalog.TryGetPack(packId, out _) || _open.Contains(packId)) return false;

            _open.Add(packId);
            return true;
        }

        private void Clear()
        {
            _open.Clear();
            HasSwapped = false;
        }

        private void UpdateLists()
        {
            // A better shelf brings nothing new to sell, so it does not count.
            OpenPackCount = _open.Count(id => _catalog.TryGetPack(id, out PackDef pack) && pack.Kind == ShelfKind.Wood);
            OpenGoods = _catalog.GoodsOnSale.Where(good => IsOpen(good.PackId)).ToList().AsReadOnly();
            OpenDecor = _catalog.DecorOnSale.Where(decor => IsOpen(decor.PackId)).ToList().AsReadOnly();
            ClosedPacks = _catalog.Packs.Where(pack => pack.HasItemOnSale && !IsOpen(pack.Id)).ToList().AsReadOnly();
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class UnlocksSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public string[] packs;
            public bool swapped_once;
        }
    }
}
