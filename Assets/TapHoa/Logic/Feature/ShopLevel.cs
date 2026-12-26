using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>The level of the shop. Rules: design/gdd/shop-level.md. Main thread only.</summary>
    /// <example><code>bar.Fill((float)level.Points / level.PointsNeeded);</code></example>
    public interface IShopLevel
    {
        /// <summary>From 1. It never goes down.</summary>
        int Level { get; }

        /// <summary>Points since the last level.</summary>
        int Points { get; }

        /// <summary>Points for the next level. At the last level: for the next ticket.</summary>
        int PointsNeeded { get; }

        /// <summary>Whether the first helper has a reason to come.</summary>
        bool HasFirstHelper { get; }

        /// <summary>Whether people knock.</summary>
        bool HasKnocks { get; }

        /// <summary>From this level on somebody may do this work.</summary>
        int LevelFor(HelperRole role);

        /// <summary>From this level on guests drop litter.</summary>
        int LitterLevel { get; }

        /// <summary>Raised with the new level, once for each.</summary>
        event Action<int> LevelUp;
    }

    /// <summary>
    /// The good name of the shop: every unit sold and every favour makes it known a little further. Rules:
    /// design/gdd/shop-level.md. Main thread only.
    /// </summary>
    /// <example><code>var level = new ShopLevel(saveService, tuning, json);
    /// checkout.ItemScanned += level.AddUnit;</code></example>
    public sealed class ShopLevel : IShopLevel, ILaterSaveSection
    {
        private const int Version = 1;

        private readonly ISaveService _saves;
        private readonly ITuned<LevelTuning> _tuning;
        private readonly IJson _json;

        /// <summary>Creates the level of a new shop.</summary>
        public ShopLevel(ISaveService saves, ITuned<LevelTuning> tuning, IJson json)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
        }

        /// <inheritdoc/>
        public event Action<int> LevelUp;

        /// <summary>Raised when the last level is full once more.</summary>
        public event Action TicketEarned;

        /// <inheritdoc/>
        public int Level { get; private set; } = 1;

        /// <inheritdoc/>
        public int Points { get; private set; }

        /// <inheritdoc/>
        public int PointsNeeded => _tuning.Value.PointsFor(Level);

        /// <inheritdoc/>
        public bool HasFirstHelper => Level >= _tuning.Value.HelperLevel;

        /// <inheritdoc/>
        public bool HasKnocks => Level >= _tuning.Value.KnockLevel;

        /// <inheritdoc/>
        public int LevelFor(HelperRole role) => _tuning.Value.LevelFor(role);

        /// <inheritdoc/>
        public int LitterLevel => _tuning.Value.LitterLevel;

        /// <inheritdoc/>
        public string Key => "level";

        /// <inheritdoc/>
        public int LoadOrder => 96;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <summary>A unit is sold, whoever scanned it.</summary>
        /// <example><code>checkout.ItemScanned += level.AddUnit;</code></example>
        public void AddUnit(ItemScannedInfo item) => Add(_tuning.Value.PointsPerUnit);

        /// <summary>A favour is done.</summary>
        /// <example><code>errands.Finished += level.AddErrand;</code></example>
        public void AddErrand(bool isTicket) => Add(_tuning.Value.PointsPerErrand);

        /// <summary>
        /// Raises the level without a word, for a save file that has more than its level allows. Call it while loading.
        /// </summary>
        /// <example><code>level.RaiseTo(highestLevelOfTheOpenPacks);</code></example>
        public void RaiseTo(int level)
        {
            level = Math.Min(level, _tuning.Value.LastLevel);
            if (level <= Level) return;

            Level = level;
            Points = 0;
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new LevelSaveData { v = Version, level = Level, points = Points });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out LevelSaveData data) || data.v != Version) return false;

            Level = Math.Clamp(data.level, 1, _tuning.Value.LastLevel);
            Points = Math.Clamp(data.points, 0, PointsNeeded - 1);
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            Level = 1;
            Points = 0;
        }

        /// <summary>The packs that are open raise it again.</summary>
        public void SetDamaged() => SetNewGame();

        private void Add(int points)
        {
            Points += points;
            while (Points >= PointsNeeded)
            {
                Points -= PointsNeeded;
                bool isLast = Level >= _tuning.Value.LastLevel;
                if (!isLast) Level++;
                _saves.RequestSave(SaveReason.MoneySpent);
                if (isLast) TicketEarned?.Invoke();
                else LevelUp?.Invoke(Level);
            }
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class LevelSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public int level;
            public int points;
        }
    }
}
