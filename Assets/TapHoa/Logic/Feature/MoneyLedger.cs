using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>The money of one day of the game, in thousands of đồng.</summary>
    public readonly struct LedgerDay
    {
        /// <summary>Takes the sums as they are.</summary>
        public LedgerDay(int earned, int goods, int things)
        {
            Earned = earned;
            Goods = goods;
            Things = things;
        }

        /// <summary>What came in.</summary>
        public int Earned { get; }

        /// <summary>What the goods for the shop cost.</summary>
        public int Goods { get; }

        /// <summary>What everything else cost: decor, packs, the gift machine, whoever knocks.</summary>
        public int Things { get; }
    }

    /// <summary>
    /// Writes down what came in and what was spent on each of the newest days. Rules: design/gdd/money-ledger.md. Main
    /// thread only.
    /// </summary>
    /// <example><code>LedgerDay today = ledger.DayAgo(0);</code></example>
    public sealed class MoneyLedger : ILaterSaveSection
    {
        /// <summary>So many days are kept, with today.</summary>
        public const int DayCount = 7;

        private const int Version = 1;

        private readonly IJson _json;

        // The newest day is at _today, the day before it one place lower, around the end.
        private readonly LedgerDay[] _days = new LedgerDay[DayCount];
        private int _today;

        /// <summary>Starts without any money written down.</summary>
        public MoneyLedger(IWallet wallet, IGameClock clock, IJson json)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            if (clock == null) throw new ArgumentNullException(nameof(clock));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            wallet.BalanceChanged += Write;
            clock.DayStarted += Turn;
        }

        /// <summary>Raised after every change of a day.</summary>
        public event Action Changed;

        /// <inheritdoc/>
        public string Key => "ledger";

        /// <inheritdoc/>
        public int LoadOrder => 104;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <summary>One day. 0 is today, 1 is yesterday, up to <see cref="DayCount"/> - 1.</summary>
        public LedgerDay DayAgo(int days) => _days[(_today - days + DayCount) % DayCount];

        /// <inheritdoc/>
        public string Capture()
        {
            var data = new LedgerSaveData { v = Version, days = new int[DayCount * 3] };
            for (int i = 0; i < DayCount; i++)
            {
                LedgerDay day = DayAgo(i);
                (data.days[i * 3], data.days[i * 3 + 1], data.days[i * 3 + 2]) = (day.Earned, day.Goods, day.Things);
            }

            return _json.Write(data);
        }

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out LedgerSaveData data) || data.v != Version || data.days == null
                || data.days.Length != DayCount * 3) return false;

            _today = DayCount - 1;
            for (int i = 0; i < DayCount; i++)
            {
                _days[_today - i] = new LedgerDay(
                    Math.Max(0, data.days[i * 3]), Math.Max(0, data.days[i * 3 + 1]), Math.Max(0, data.days[i * 3 + 2]));
            }

            Changed?.Invoke();
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            Array.Clear(_days, 0, DayCount);
            _today = 0;
            Changed?.Invoke();
        }

        /// <inheritdoc/>
        public void SetDamaged() => SetNewGame();

        private void Turn()
        {
            _today = (_today + 1) % DayCount;
            _days[_today] = default;
            Changed?.Invoke();
        }

        private void Write(MoneyChange change)
        {
            LedgerDay day = _days[_today];
            _days[_today] = change.Reason switch
            {
                MoneyReason.Restock => new LedgerDay(day.Earned, Math.Max(0, day.Goods - change.Delta), day.Things),
                MoneyReason.DecorPurchase or MoneyReason.Unlock or MoneyReason.GiftTurn or MoneyReason.Knock
                    or MoneyReason.Refund or MoneyReason.Resale =>
                    new LedgerDay(day.Earned, day.Goods, Math.Max(0, day.Things - change.Delta)),
                _ => new LedgerDay(Math.Max(0, day.Earned + change.Delta), day.Goods, day.Things),
            };
            Changed?.Invoke();
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class LedgerSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;

            // Today first. Earned, goods and things of each day.
            public int[] days;
        }
    }
}
