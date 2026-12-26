using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>The packaging of long ago, for the eyes and the book. Main thread only.</summary>
    /// <example><code>if (old.IsOn("good_noodle")) ShowBrownPaper();</code></example>
    public interface IOldPackaging
    {
        /// <summary>The goods that have an old packaging, in the order of the book.</summary>
        IReadOnlyList<string> All { get; }

        /// <summary>True when the old packaging of these goods was in a box.</summary>
        bool Has(string goodId);

        /// <summary>True when the shelves show it.</summary>
        bool IsOn(string goodId);

        /// <summary>Shows it or puts it away. One that the player does not have changes nothing.</summary>
        void Toggle(string goodId);

        /// <summary>Raised with the goods when a box was opened.</summary>
        event Action<string> BoxOpened;

        /// <summary>Raised when the shelves must look different.</summary>
        event Action Changed;
    }

    /// <summary>
    /// The old boxes of the grandmother: some levels give one, with the packaging of long ago for goods that the shop
    /// sells. No box has the same as another. Only the look changes, never the price. Rules: design/gdd/shop-level.md,
    /// core rule 4. Main thread only.
    /// </summary>
    /// <example><code>oldPackaging.OpenBoxes(); // once after loading</code></example>
    public sealed class OldPackaging : IOldPackaging, ILaterSaveSection
    {
        private const int Version = 1;

        private readonly IShopLevel _level;
        private readonly IUnlocks _unlocks;
        private readonly ISaveService _saves;
        private readonly IRandom _random;
        private readonly ITuned<LevelTuning> _tuning;
        private readonly IJson _json;
        private readonly List<string> _owned = new List<string>();
        private readonly List<string> _off = new List<string>();
        private readonly List<string> _choice = new List<string>();

        /// <summary>Takes the goods that have an old packaging, and the level that gives the boxes.</summary>
        public OldPackaging(
            IReadOnlyList<string> goodIds, IShopLevel level, IUnlocks unlocks, ISaveService saves, IRandom random,
            ITuned<LevelTuning> tuning, IJson json)
        {
            All = goodIds ?? throw new ArgumentNullException(nameof(goodIds));
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _unlocks = unlocks ?? throw new ArgumentNullException(nameof(unlocks));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _level.LevelUp += _ => OpenBoxes();
            _unlocks.PackOpened += _ => OpenBoxes();
        }

        /// <inheritdoc/>
        public event Action<string> BoxOpened;

        /// <inheritdoc/>
        public event Action Changed;

        /// <inheritdoc/>
        public IReadOnlyList<string> All { get; }

        /// <inheritdoc/>
        public string Key => "old_packaging";

        /// <inheritdoc/>
        public int LoadOrder => 98;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <inheritdoc/>
        public bool Has(string goodId) => _owned.Contains(goodId);

        /// <inheritdoc/>
        public bool IsOn(string goodId) => Has(goodId) && !_off.Contains(goodId);

        /// <inheritdoc/>
        public void Toggle(string goodId)
        {
            if (!Has(goodId)) return;

            if (!_off.Remove(goodId)) _off.Add(goodId);
            _saves.RequestSave(SaveReason.MoneySpent);
            Changed?.Invoke();
        }

        /// <summary>
        /// Opens every box that the level has given. A box without anything new for the goods of this shop waits. Also
        /// call it once after loading, for a save file from before the boxes.
        /// </summary>
        /// <example><code>oldPackaging.OpenBoxes();</code></example>
        public void OpenBoxes()
        {
            // Packs also open while the game loads. Then nothing is known yet.
            if (!_saves.IsLoaded) return;

            while (_owned.Count < _tuning.Value.BoxesAt(_level.Level) && TryPick(out string goodId))
            {
                _owned.Add(goodId);
                _saves.RequestSave(SaveReason.MoneySpent);
                BoxOpened?.Invoke(goodId);
                Changed?.Invoke();
            }
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new OldSaveData { v = Version, owned = _owned.ToArray(), off = _off.ToArray() });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out OldSaveData data) || data.v != Version || data.owned == null) return false;

            SetNewGame();
            foreach (string id in data.owned)
            {
                if (!string.IsNullOrEmpty(id) && !Has(id)) _owned.Add(id);
            }

            foreach (string id in data.off ?? Array.Empty<string>())
            {
                if (Has(id) && !_off.Contains(id)) _off.Add(id);
            }

            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            _owned.Clear();
            _off.Clear();
        }

        /// <summary>The level gives the boxes again.</summary>
        public void SetDamaged() => SetNewGame();

        private bool TryPick(out string goodId)
        {
            _choice.Clear();
            foreach (string id in All)
            {
                if (!Has(id) && IsSold(id)) _choice.Add(id);
            }

            goodId = _choice.Count == 0 ? null : _choice[_random.Range(0, _choice.Count)];
            return goodId != null;
        }

        private bool IsSold(string goodId)
        {
            foreach (GoodDef good in _unlocks.OpenGoods)
            {
                if (good.Id == goodId) return true;
            }

            return false;
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class OldSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public string[] owned;
            public string[] off;
        }
    }
}
