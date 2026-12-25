using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The <see cref="IWallet"/> of the game and its part of the save file. A new wallet holds 0 until
    /// <see cref="SetNewGame"/>, <see cref="TryRestore"/> or <see cref="SetDamaged"/>. Rules: design/gdd/money.md;
    /// ADR-0009. Not thread-safe: main thread only. Allocates nothing after construction, except when it logs,
    /// saves or loads.
    /// </summary>
    /// <example><code>
    /// var wallet = new Wallet(log, tuning, json);
    /// wallet.SetNewGame(); // Balance is 60
    /// bool isPaid = wallet.TrySpend(36, MoneyReason.Restock); // Balance is 24
    /// </code></example>
    public sealed class Wallet : IWallet, IWalletLoad, ISaveSection
    {
        /// <summary>
        /// The most the wallet holds. A fixed rule, not a balance value: design/gdd/money.md, Tuning Knobs,
        /// max_balance.
        /// </summary>
        public const int MaxBalance = 9_999_999;

        // design/gdd/save-load.md: a saved decor total above this cannot be right.
        private const int MaxSavedDecorSpent = 9_999_999;

        private const int SaveVersion = 1;

        // What a field keeps when the JSON does not have it.
        private const int MissingNumber = int.MinValue;

        private readonly ILog _log;
        private readonly ITuned<MoneyTuning> _tuning;
        private readonly IJson _json;

        private readonly List<string> _paidPacks = new List<string>();

        // Null when the total could not be read, or nothing was loaded yet.
        private int? _savedDecorSpent;

        /// <summary>Makes an empty wallet.</summary>
        /// <param name="log">Where refused amounts, money lost at the cap and repaired save data are reported.</param>
        /// <param name="tuning">Gives the money of a new shop. Read at each use.</param>
        /// <param name="json">Writes and reads the save data.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        /// <example><code>var wallet = new Wallet(log, tuning, json);</code></example>
        public Wallet(ILog log, ITuned<MoneyTuning> tuning, IJson json)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
        }

        /// <inheritdoc/>
        public int Balance { get; private set; }

        /// <inheritdoc/>
        public int DecorSpent { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<string> PaidPacks => _paidPacks;

        /// <inheritdoc/>
        public string Key => "money";

        /// <inheritdoc/>
        public int LoadOrder => 10;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => false;

        /// <inheritdoc/>
        public event Action<MoneyChange> BalanceChanged;

        /// <inheritdoc/>
        public int Add(int amount, MoneyReason reason, bool isDecor = false)
        {
            if (amount <= 0)
            {
                _log.Error($"Wallet: cannot add {amount} ({reason}), the amount must be more than 0");
                return 0;
            }

            // Compared with the room left, so a huge amount cannot overflow.
            int added = Math.Min(amount, MaxBalance - Balance);
            if (added < amount)
            {
                _log.Warning($"Wallet: adding {amount} ({reason}) passes the cap, only {added} added");
            }

            // The whole amount, even when the cap takes less: the item is no longer owned.
            // Changed before the balance, so a BalanceChanged listener reads both new numbers.
            if (isDecor)
            {
                if (amount > DecorSpent)
                {
                    _log.Warning($"Wallet: taking {amount} ({reason}) off decor spent {DecorSpent}, kept at 0");
                }

                DecorSpent = Math.Max(DecorSpent - amount, 0);
            }

            if (added > 0)
            {
                SetBalance(Balance + added, reason);
            }

            return added;
        }

        /// <inheritdoc/>
        public bool TrySpend(int amount, MoneyReason reason)
        {
            if (amount <= 0)
            {
                _log.Error($"Wallet: cannot spend {amount} ({reason}), the amount must be more than 0");
                return false;
            }

            if (amount > Balance)
            {
                return false;
            }

            if (reason == MoneyReason.DecorPurchase)
            {
                DecorSpent += amount;
            }

            SetBalance(Balance - amount, reason);
            return true;
        }

        /// <inheritdoc/>
        public int TakeBackDecor(int pricePaid, int amount)
        {
            // Changed before the balance, so a BalanceChanged listener reads both new numbers.
            SetDecorSpent(DecorSpent - pricePaid);
            return Add(amount, MoneyReason.Resale);
        }

        /// <inheritdoc/>
        public bool TryBuyPack(string packId, int price)
        {
            if (!TrySpend(price, MoneyReason.Unlock)) return false;

            if (!_paidPacks.Contains(packId)) _paidPacks.Add(packId);
            return true;
        }

        /// <inheritdoc/>
        public bool TryGetSavedDecorSpent(out int amount)
        {
            amount = _savedDecorSpent ?? 0;
            return _savedDecorSpent.HasValue;
        }

        /// <inheritdoc/>
        public void SetDecorSpent(int amount)
        {
            if (amount < 0)
            {
                _log.Warning($"Wallet: decor spent cannot be {amount}, set to 0");
            }

            DecorSpent = Math.Max(amount, 0);
        }

        /// <inheritdoc/>
        public string Capture() =>
            _json.Write(new SaveData
            {
                v = SaveVersion, balance = Balance, decor_spent = DecorSpent, paid_packs = _paidPacks.ToArray(),
            });

        /// <summary>
        /// Reads the save data. Unlike other sections it repairs a bad number with a warning and still returns
        /// true (design/gdd/money.md, core rule 11). Returns false and changes nothing for bad JSON or an unknown
        /// version. Raises no event and does not use <paramref name="report"/>.
        /// </summary>
        /// <example><code>if (!wallet.TryRestore(json, report)) wallet.SetDamaged();</code></example>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out SaveData data) || data.v != SaveVersion)
            {
                return false;
            }

            Balance = RepairBalance(data.balance);

            // A file from before the packs has none. An unknown ID stays: a later version may know it again.
            SetPaidPacks(data.paid_packs);

            bool isDecorSpentKnown = data.decor_spent >= 0 && data.decor_spent <= MaxSavedDecorSpent;
            if (!isDecorSpentKnown)
            {
                _log.Warning($"Wallet: saved decor spent {Describe(data.decor_spent)} cannot be used, set to 0");
            }

            _savedDecorSpent = isDecorSpentKnown ? data.decor_spent : (int?)null;
            DecorSpent = _savedDecorSpent ?? 0;
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            Balance = _tuning.Value.StartMoney;
            DecorSpent = 0;
            _savedDecorSpent = 0;
            SetPaidPacks(null);
        }

        /// <inheritdoc/>
        public void SetDamaged()
        {
            Balance = _tuning.Value.StartMoney;
            DecorSpent = 0;
            _savedDecorSpent = null;
            SetPaidPacks(null);
        }

        private void SetPaidPacks(string[] packIds)
        {
            _paidPacks.Clear();
            foreach (string packId in packIds ?? Array.Empty<string>())
            {
                if (!string.IsNullOrEmpty(packId) && !_paidPacks.Contains(packId)) _paidPacks.Add(packId);
            }
        }

        private int RepairBalance(int saved)
        {
            int repaired = saved == MissingNumber
                ? _tuning.Value.StartMoney
                : Math.Min(Math.Max(saved, 0), MaxBalance);
            if (repaired != saved)
            {
                _log.Warning($"Wallet: saved balance {Describe(saved)} cannot be used, set to {repaired}");
            }

            return repaired;
        }

        private static string Describe(int saved) => saved == MissingNumber ? "(missing)" : saved.ToString();

        private void SetBalance(int newBalance, MoneyReason reason)
        {
            int oldBalance = Balance;
            Balance = newBalance;
            BalanceChanged?.Invoke(new MoneyChange(oldBalance, newBalance, reason));
        }

        // The field names are the names in the save file. Never change them.
        [Serializable]
        private sealed class SaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;

            public int balance = MissingNumber;

            public int decor_spent = MissingNumber;

            public string[] paid_packs;
        }
    }
}
