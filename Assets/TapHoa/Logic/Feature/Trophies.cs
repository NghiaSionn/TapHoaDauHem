using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What stands on the shelf of goods that sold well. Never change the numbers.</summary>
    public enum Cup : byte
    {
        /// <summary>Not enough sold yet.</summary>
        None,

        /// <summary>The first one.</summary>
        Bronze,

        /// <summary>The second one.</summary>
        Silver,

        /// <summary>The last one.</summary>
        Gold,
    }

    /// <summary>Goods got a cup.</summary>
    public readonly struct CupWonInfo
    {
        /// <summary>Makes the message.</summary>
        internal CupWonInfo(string goodId, Cup cup, int reward, int added)
        {
            GoodId = goodId;
            Cup = cup;
            Reward = reward;
            Added = added;
        }

        /// <summary>ID of the goods.</summary>
        public string GoodId { get; }

        /// <summary>The new cup.</summary>
        public Cup Cup { get; }

        /// <summary>What it brings, in thousands of đồng.</summary>
        public int Reward { get; }

        /// <summary>What of it fitted into the wallet.</summary>
        public int Added { get; }
    }

    /// <summary>The cups, for the shelves.</summary>
    /// <example><code>bool isGold = trophies.CupOf("good_noodle") == Cup.Gold;</code></example>
    public interface ITrophies
    {
        /// <summary>The best cup of the goods.</summary>
        Cup CupOf(string goodId);

        /// <summary>Units that were scanned at the counter.</summary>
        int SoldOf(string goodId);

        /// <summary>Goods got a cup, and the reward is paid.</summary>
        event Action<CupWonInfo> Won;
    }

    /// <summary>Counts what is scanned and gives the cups: design/gdd/trophies.md.</summary>
    /// <example><code>
    /// var trophies = new Trophies(wallet, saves, tuning, json);
    /// checkout.ItemScanned += trophies.AddUnit;
    /// </code></example>
    public sealed class Trophies : ITrophies, ILaterSaveSection
    {
        private const int Version = 1;

        private readonly IWallet _wallet;
        private readonly ISaveService _saves;
        private readonly ITuned<TrophyTuning> _tuning;
        private readonly IJson _json;

        // With room for every kind of goods, so the first sale of one asks for no memory.
        private const int Room = 64;

        // Also goods that this version does not sell: a later one may have them again.
        private readonly Dictionary<string, int> _sold = new Dictionary<string, int>(Room, StringComparer.Ordinal);

        /// <summary>Without cups until the save file is read.</summary>
        public Trophies(IWallet wallet, ISaveService saves, ITuned<TrophyTuning> tuning, IJson json)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
        }

        /// <inheritdoc/>
        public event Action<CupWonInfo> Won;

        /// <inheritdoc/>
        public string Key => "cups";

        /// <inheritdoc/>
        public int LoadOrder => 102;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <inheritdoc/>
        public Cup CupOf(string goodId) => _tuning.Value.CupFor(SoldOf(goodId));

        /// <inheritdoc/>
        public int SoldOf(string goodId) => goodId != null && _sold.TryGetValue(goodId, out int units) ? units : 0;

        /// <summary>For the event of the till.</summary>
        public void AddUnit(ItemScannedInfo item) => Add(item.GoodId);

        /// <summary>One unit of these goods was sold at the counter.</summary>
        public void Add(string goodId)
        {
            Cup before = CupOf(goodId);
            _sold[goodId] = SoldOf(goodId) + 1;
            Cup now = CupOf(goodId);
            if (now <= before) return;

            int reward = _tuning.Value.RewardFor(now);
            int added = reward > 0 ? _wallet.Add(reward, MoneyReason.Trophy) : 0;

            // At once: closing the game must not bring the reward a second time.
            _saves.RequestSave(SaveReason.MoneySpent);
            Won?.Invoke(new CupWonInfo(goodId, now, reward, added));
        }

        /// <inheritdoc/>
        public string Capture()
        {
            var data = new CupSaveData { v = Version, goods = new string[_sold.Count], sold = new int[_sold.Count] };
            _sold.Keys.CopyTo(data.goods, 0);
            _sold.Values.CopyTo(data.sold, 0);
            return _json.Write(data);
        }

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out CupSaveData data) || data.v != Version || data.goods == null || data.sold == null
                || data.goods.Length != data.sold.Length) return false;

            SetNewGame();
            for (int i = 0; i < data.goods.Length; i++)
            {
                if (!string.IsNullOrEmpty(data.goods[i])) _sold[data.goods[i]] = Math.Max(0, data.sold[i]);
            }

            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame() => _sold.Clear();

        /// <inheritdoc/>
        public void SetDamaged() => SetNewGame();

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class CupSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public string[] goods;
            public int[] sold;
        }
    }
}
