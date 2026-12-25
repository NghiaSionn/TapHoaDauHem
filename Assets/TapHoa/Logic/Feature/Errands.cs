using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What a neighbour asks for. The numbers are in the save file: never change them.</summary>
    public enum ErrandKind : byte
    {
        /// <summary>Nobody asks for anything now.</summary>
        None = 0,

        /// <summary>Sell some of one kind of goods.</summary>
        SellGood = 1,

        /// <summary>Serve some guests.</summary>
        ServeGuests = 2,

        /// <summary>Put goods on the shelves.</summary>
        StockShelves = 3,
    }

    /// <summary>What the screens need to know of the favours.</summary>
    public interface IErrands
    {
        /// <summary>What is asked for now, None between two favours.</summary>
        ErrandKind Kind { get; }

        /// <summary>The goods to sell. Null for the other kinds.</summary>
        string GoodId { get; }

        /// <summary>How much is done.</summary>
        int Done { get; }

        /// <summary>How much is asked for.</summary>
        int Target { get; }

        /// <summary>Raised when <see cref="Done"/> went up.</summary>
        event Action Progressed;

        /// <summary>Raised when a favour is done. True when the thanks was a ticket, false for money.</summary>
        event Action<bool> Finished;
    }

    /// <summary>
    /// Small favours for the neighbours, one at a time. There is no time limit, nothing is lost, and the work is what the
    /// player does anyway. The thanks is a ticket for the gift machine. Rules: design/gdd/errands.md. Main thread only.
    /// </summary>
    /// <example><code>errands.Tick(); // after Checkout</code></example>
    public sealed class Errands : IErrands, ILaterSaveSection
    {
        private const int Version = 1;

        private readonly IShelves _shelves;
        private readonly GiftMachine _machine;
        private readonly IWallet _wallet;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly IRandom _random;
        private readonly ITuned<GiftTuning> _tuning;
        private readonly IJson _json;

        private ErrandKind _last;
        private string _lastGoodId;
        private double _nextAt = double.NaN;

        /// <summary>Takes the places where the work happens, and the machine that the tickets are for.</summary>
        public Errands(
            IShelves shelves, ICheckout checkout, ICarryStack carry, GiftMachine machine, IWallet wallet,
            IGameClock clock, ISaveService saves, IRandom random, ITuned<GiftTuning> tuning, IJson json)
        {
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _machine = machine ?? throw new ArgumentNullException(nameof(machine));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            if (checkout == null) throw new ArgumentNullException(nameof(checkout));
            if (carry == null) throw new ArgumentNullException(nameof(carry));

            checkout.ItemScanned += item =>
            {
                if (item.GoodId == GoodId) Work(ErrandKind.SellGood);
            };
            checkout.Paid += paid => Work(ErrandKind.ServeGuests);
            carry.ItemFlew += item => Work(ErrandKind.StockShelves);
        }

        /// <inheritdoc/>
        public event Action Progressed;

        /// <inheritdoc/>
        public event Action<bool> Finished;

        /// <inheritdoc/>
        public ErrandKind Kind { get; private set; }

        /// <inheritdoc/>
        public string GoodId { get; private set; }

        /// <inheritdoc/>
        public int Done { get; private set; }

        /// <inheritdoc/>
        public int Target { get; private set; }

        /// <inheritdoc/>
        public string Key => "errands";

        /// <inheritdoc/>
        public int LoadOrder => 95;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <summary>Call once per frame, after Checkout and CarryStack.</summary>
        public void Tick()
        {
            if (!_saves.IsLoaded || _clock.IsPaused) return;

            // The player sells something else now, so nobody can ask for it any more.
            if (Kind == ErrandKind.SellGood && _shelves.FindShelfOf(GoodId) == null) Wait();

            if (Kind != ErrandKind.None && Done >= Target) Finish();
            if (Kind != ErrandKind.None) return;

            if (double.IsNaN(_nextAt)) _nextAt = _clock.GameTime + _tuning.Value.ErrandGap;
            if (Deadline.IsReached(_clock.GameTime, _nextAt)) Ask();
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new ErrandSaveData
        {
            v = Version,
            kind = (int)Kind,
            good = GoodId ?? string.Empty,
            done = Done,
            target = Target,
            last = (int)_last,
            last_good = _lastGoodId ?? string.Empty,
        });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out ErrandSaveData data) || data.v != Version) return false;

            SetNewGame();
            _last = Known(data.last);
            _lastGoodId = data.last_good;
            Kind = data.target > 0 ? Known(data.kind) : ErrandKind.None;
            if (Kind == ErrandKind.None) return true;

            GoodId = Kind == ErrandKind.SellGood ? data.good : null;
            Target = data.target;
            Done = Math.Clamp(data.done, 0, Target);
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            Wait();
            _last = ErrandKind.None;
            _lastGoodId = null;
        }

        /// <summary>As in a new shop: at most one favour is lost.</summary>
        public void SetDamaged() => SetNewGame();

        private static ErrandKind Known(int kind) =>
            kind >= (int)ErrandKind.None && kind <= (int)ErrandKind.StockShelves ? (ErrandKind)kind : ErrandKind.None;

        private void Work(ErrandKind kind)
        {
            if (Kind != kind || Done >= Target) return;

            Done++;
            Progressed?.Invoke();
        }

        private void Finish()
        {
            // With every toy at home a ticket would be worth nothing.
            bool isTicket = !_machine.HasAll;
            if (isTicket) _machine.AddTicket();
            else _wallet.Add(_tuning.Value.ErrandMoney, MoneyReason.Errand);

            Wait();
            _saves.RequestSave(SaveReason.MoneySpent);
            Finished?.Invoke(isTicket);
        }

        private void Wait()
        {
            Kind = ErrandKind.None;
            GoodId = null;
            Done = Target = 0;
            _nextAt = double.NaN;
        }

        // Never the same favour twice in a row.
        private void Ask()
        {
            GiftTuning tuning = _tuning.Value;
            int step = _random.Range(1, 3);
            Kind = _last == ErrandKind.None
                ? ErrandKind.SellGood
                : (ErrandKind)(((int)_last - 1 + step) % 3 + 1);
            _last = Kind;
            Target = Kind switch
            {
                ErrandKind.SellGood => tuning.ErrandUnits,
                ErrandKind.ServeGuests => tuning.ErrandGuests,
                _ => tuning.ErrandStock,
            };
            if (Kind != ErrandKind.SellGood) return;

            int count = _shelves.All.Count;
            int pick = _random.Range(0, count);
            if (_shelves.All[pick].GoodId == _lastGoodId) pick = (pick + 1) % count;
            GoodId = _lastGoodId = _shelves.All[pick].GoodId;
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class ErrandSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public int kind;
            public string good;
            public int done;
            public int target;
            public int last;
            public string last_good;
        }
    }
}
