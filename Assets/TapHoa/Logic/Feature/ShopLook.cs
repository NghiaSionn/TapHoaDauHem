using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What a tap on a floor or a paint did.</summary>
    public enum LookResult
    {
        /// <summary>Paid, and the shop looks like it now.</summary>
        Bought,

        /// <summary>It was paid before. The shop looks like it now.</summary>
        Changed,

        /// <summary>The shop looks like it already.</summary>
        InUse,

        /// <summary>It costs more than the balance, or the player could not buy goods any more.</summary>
        NotEnoughMoney,

        /// <summary>No such look, or the game is still loading.</summary>
        Refused,
    }

    /// <summary>The floor, the paint and the name of the shop. Main thread only.</summary>
    /// <example><code>sign.text = look.Name;</code></example>
    public interface IShopLook
    {
        /// <summary>ID of the floor.</summary>
        string Floor { get; }

        /// <summary>ID of the paint.</summary>
        string Wall { get; }

        /// <summary>On the sign.</summary>
        string Name { get; }

        /// <summary>The floor, the paint, the name or what is paid changed. Raised after a load too.</summary>
        event Action Changed;

        /// <summary>Whether it is paid.</summary>
        bool IsOwned(string id);

        /// <summary>Pays when that is needed, and changes the shop at once.</summary>
        LookResult Tap(string id);

        /// <summary>Writes a new name on the sign. False when nothing readable is left of it.</summary>
        bool TryRename(string text);
    }

    /// <summary>The <see cref="IShopLook"/> of the game. Rules: design/gdd/shop-look.md.</summary>
    /// <example><code>var look = new ShopLook(wallet, recovery, saveService, tuning, json);</code></example>
    public sealed class ShopLook : IShopLook, ILaterSaveSection
    {
        private const int Version = 1;

        private readonly IWallet _wallet;
        private readonly IMoneyRecovery _recovery;
        private readonly ISaveService _saves;
        private readonly ITuned<LookTuning> _tuning;
        private readonly IJson _json;
        private readonly List<string> _owned = new List<string>();

        /// <summary>Connects it. A new shop until the game is loaded.</summary>
        public ShopLook(
            IWallet wallet, IMoneyRecovery recovery, ISaveService saves, ITuned<LookTuning> tuning, IJson json)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            SetNewGame();
        }

        /// <inheritdoc/>
        public event Action Changed;

        /// <inheritdoc/>
        public string Floor { get; private set; }

        /// <inheritdoc/>
        public string Wall { get; private set; }

        /// <inheritdoc/>
        public string Name { get; private set; }

        /// <inheritdoc/>
        public string Key => "look";

        /// <inheritdoc/>
        public int LoadOrder => 101;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <inheritdoc/>
        public bool IsOwned(string id) => TryFind(id, out LookItem item) && (item.Price == 0 || _owned.Contains(id));

        /// <inheritdoc/>
        public LookResult Tap(string id)
        {
            if (!_saves.IsLoaded || !TryFind(id, out LookItem item)) return LookResult.Refused;
            if (id == Floor || id == Wall) return LookResult.InUse;

            bool isOwned = IsOwned(id);
            if (!isOwned)
            {
                if (!_recovery.CanBuyDecor(item.Price) || !_wallet.TrySpend(item.Price, MoneyReason.DecorPurchase))
                {
                    return LookResult.NotEnoughMoney;
                }

                _owned.Add(id);
            }

            Use(item);
            _saves.RequestSave(isOwned ? SaveReason.DecorEdit : SaveReason.MoneySpent);
            Changed?.Invoke();
            return isOwned ? LookResult.Changed : LookResult.Bought;
        }

        /// <inheritdoc/>
        public bool TryRename(string text)
        {
            string name = ShopName.Clean(text);
            if (!_saves.IsLoaded || name.Length == 0) return false;
            if (name == Name) return true;

            Name = name;
            _saves.RequestSave(SaveReason.DecorEdit);
            Changed?.Invoke();
            return true;
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new LookSaveData
        {
            v = Version, floor = Floor, wall = Wall, name = Name, owned = _owned.ToArray(),
        });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out LookSaveData data) || data.v != Version) return false;

            Reset();
            foreach (string id in data.owned ?? Array.Empty<string>())
            {
                // A look that is not in the game any more is kept: it may come back.
                if (!string.IsNullOrEmpty(id) && !_owned.Contains(id)) _owned.Add(id);
            }

            if (IsOwned(data.floor) && TryFind(data.floor, out LookItem floor)) Use(floor);
            if (IsOwned(data.wall) && TryFind(data.wall, out LookItem wall)) Use(wall);
            string name = ShopName.Clean(data.name);
            if (name.Length > 0) Name = name;
            Changed?.Invoke();
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            Reset();
            Changed?.Invoke();
        }

        /// <summary>Like a new shop.</summary>
        public void SetDamaged() => SetNewGame();

        private void Reset()
        {
            _owned.Clear();
            Name = ShopName.Default;
            foreach (LookItem item in _tuning.Value.Items)
            {
                if (item.Price == 0) Use(item);
            }
        }

        private void Use(LookItem item)
        {
            if (item.Kind == LookKind.Floor) Floor = item.Id;
            else Wall = item.Id;
        }

        private bool TryFind(string id, out LookItem found)
        {
            foreach (LookItem item in _tuning.Value.Items)
            {
                if (item.Id != id) continue;

                found = item;
                return true;
            }

            found = default;
            return false;
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class LookSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public string floor;
            public string wall;
            public string name;
            public string[] owned;
        }
    }
}
