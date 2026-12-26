using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What pays for a turn of the gift machine. The machine takes them in this order.</summary>
    public enum GiftPay : byte
    {
        /// <summary>A ticket from a neighbour.</summary>
        Ticket,

        /// <summary>The shells of toys that came twice.</summary>
        Shells,

        /// <summary>The money of the shop.</summary>
        Money,
    }

    /// <summary>Whether the gift machine turns, and why not.</summary>
    public enum GiftAnswer : byte
    {
        /// <summary>It turns.</summary>
        Ok,

        /// <summary>The save file is not read yet.</summary>
        NotLoaded,

        /// <summary>The player has every toy.</summary>
        AllFound,

        /// <summary>The player owns the most decor allowed.</summary>
        TooManyOwned,

        /// <summary>There is no ticket, too few shells and too little money.</summary>
        NotEnoughMoney,

        /// <summary>After this turn there would be no money for a box of goods.</summary>
        WouldStrand,
    }

    /// <summary>What came out of the gift machine.</summary>
    public readonly struct GiftInfo
    {
        /// <summary>The toy.</summary>
        public readonly string DecorId;

        /// <summary>How often the machine gives it.</summary>
        public readonly DecorRarity Rarity;

        /// <summary>True when the player did not have it. It is in the tray then.</summary>
        public readonly bool IsNew;

        /// <summary>The shells that came instead of a second one.</summary>
        public readonly int Shells;

        /// <summary>What paid for the turn.</summary>
        public readonly GiftPay Pay;

        internal GiftInfo(string decorId, DecorRarity rarity, bool isNew, int shells, GiftPay pay)
        {
            DecorId = decorId;
            Rarity = rarity;
            IsNew = isNew;
            Shells = shells;
            Pay = pay;
        }
    }

    /// <summary>What the screens need to know of the gift machine.</summary>
    public interface IGiftMachine
    {
        /// <summary>Tickets that the player has.</summary>
        int Tickets { get; }

        /// <summary>Shells that the player has.</summary>
        int Shells { get; }

        /// <summary>How many different toys the player has had.</summary>
        int FoundCount { get; }

        /// <summary>True when the machine has nothing new any more.</summary>
        bool HasAll { get; }

        /// <summary>At most so many turns until a rare toy or better comes for sure. 1: the next one.</summary>
        int TurnsToRare { get; }

        /// <summary>At most so many turns until an epic toy comes for sure. 1: the next one.</summary>
        int TurnsToEpic { get; }

        /// <summary>What the next turn is paid with.</summary>
        GiftPay NextPay { get; }

        /// <summary>True when the player has had this toy.</summary>
        bool HasFound(string decorId);

        /// <summary>Whether the machine would turn now.</summary>
        GiftAnswer CanTurn();

        /// <summary>Pays for a turn and puts a new toy into the tray, or adds shells. Nothing happens unless it is Ok.</summary>
        GiftAnswer TryTurn(out GiftInfo gift);

        /// <summary>Raised after a turn. The toy is in the tray already.</summary>
        event Action<GiftInfo> Turned;

        /// <summary>Raised when a ticket came in.</summary>
        event Action TicketAdded;
    }

    /// <summary>
    /// The machine with the toy eggs in front of the shop. The chances never change behind the player's back: they are the
    /// numbers on the machine, and after a run of bad luck a good toy comes for sure. Rules: design/gdd/gift-machine.md.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// if (machine.TryTurn(out GiftInfo gift) == GiftAnswer.Ok) Show(gift);
    /// </code></example>
    public sealed class GiftMachine : IGiftMachine, ILaterSaveSection
    {
        private const int Version = 1;

        private readonly IItemCatalog _catalog;
        private readonly IWallet _wallet;
        private readonly IMoneyRecovery _recovery;
        private readonly IShopLayoutRead _layout;
        private readonly IDecorTrayInbox _tray;
        private readonly ISaveService _saves;
        private readonly IRandom _random;
        private readonly ITuned<GiftTuning> _tuning;
        private readonly ITuned<SharedTuning> _shared;
        private readonly IJson _json;
        private readonly ILog _log;
        private readonly List<string> _found = new List<string>();
        private readonly List<DecorDef> _choice = new List<DecorDef>();

        private int _sinceRare;
        private int _sinceEpic;

        /// <summary>Takes what it pays with and where the toys go.</summary>
        public GiftMachine(
            IItemCatalog catalog, IWallet wallet, IMoneyRecovery recovery, IShopLayoutRead layout, IDecorTrayInbox tray,
            ISaveService saves, IRandom random, ITuned<GiftTuning> tuning, ITuned<SharedTuning> shared, IJson json,
            ILog log)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _tray = tray ?? throw new ArgumentNullException(nameof(tray));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _shared = shared ?? throw new ArgumentNullException(nameof(shared));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <inheritdoc/>
        public event Action<GiftInfo> Turned;

        /// <inheritdoc/>
        public event Action TicketAdded;

        /// <inheritdoc/>
        public int Tickets { get; private set; }

        /// <inheritdoc/>
        public int Shells { get; private set; }

        /// <inheritdoc/>
        public int FoundCount { get; private set; }

        /// <inheritdoc/>
        public bool HasAll => FoundCount >= _catalog.Prizes.Count;

        /// <inheritdoc/>
        public int TurnsToRare => Math.Max(1, _tuning.Value.RareWithin - _sinceRare);

        /// <inheritdoc/>
        public int TurnsToEpic => Math.Max(1, _tuning.Value.EpicWithin - _sinceEpic);

        /// <inheritdoc/>
        public GiftPay NextPay => Tickets > 0 ? GiftPay.Ticket
            : Shells >= _tuning.Value.ShellsPerTurn ? GiftPay.Shells
            : GiftPay.Money;

        /// <inheritdoc/>
        public string Key => "gifts";

        /// <inheritdoc/>
        public int LoadOrder => 90;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <inheritdoc/>
        public bool HasFound(string decorId) => _found.Contains(decorId);

        /// <summary>A neighbour says thank you.</summary>
        public void AddTicket()
        {
            Tickets++;
            TicketAdded?.Invoke();
        }

        /// <summary>
        /// Gives a ticket, or money when the machine has nothing new: then a ticket would be worth nothing.
        /// </summary>
        /// <returns>True for a ticket.</returns>
        /// <example><code>bool isTicket = machine.GiveThanks();</code></example>
        public bool GiveThanks()
        {
            if (HasAll) _wallet.Add(_tuning.Value.ErrandMoney, MoneyReason.Errand);
            else AddTicket();
            return !HasAll;
        }

        /// <inheritdoc/>
        public GiftAnswer CanTurn()
        {
            if (!_saves.IsLoaded) return GiftAnswer.NotLoaded;
            if (HasAll) return GiftAnswer.AllFound;
            if (_layout.Placed.Count + _layout.Tray.Count >= _shared.Value.MaxOwnedDecor) return GiftAnswer.TooManyOwned;
            if (NextPay != GiftPay.Money) return GiftAnswer.Ok;
            if (_wallet.Balance < _tuning.Value.Price) return GiftAnswer.NotEnoughMoney;

            // The same rule as for everything that is not goods: money.md, rule 9.
            return _recovery.CanBuyDecor(_tuning.Value.Price) ? GiftAnswer.Ok : GiftAnswer.WouldStrand;
        }

        /// <inheritdoc/>
        public GiftAnswer TryTurn(out GiftInfo gift)
        {
            gift = default;
            GiftAnswer answer = CanTurn();
            if (answer != GiftAnswer.Ok) return answer;

            GiftPay pay = NextPay;
            if (!TryPay(pay)) return GiftAnswer.NotEnoughMoney;

            DecorDef toy = PickToy(PickRarity());
            bool isNew = !HasFound(toy.Id);
            int shells = 0;
            if (isNew)
            {
                Remember(toy.Id);
                LayoutResult added = _tray.AddToTray(toy.Id, 0);
                if (!added.Ok) _log.Error($"GiftMachine: the tray refused {toy.Id}: {added.Fail}");
            }
            else
            {
                shells = _tuning.Value.ShellsFor(toy.Rarity);
                Shells += shells;
            }

            gift = new GiftInfo(toy.Id, toy.Rarity, isNew, shells, pay);

            // At once: closing the game must not give the turn back.
            _saves.RequestSave(SaveReason.MoneySpent);
            Turned?.Invoke(gift);
            return GiftAnswer.Ok;
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new GiftSaveData
        {
            v = Version,
            tickets = Tickets,
            shells = Shells,
            since_rare = _sinceRare,
            since_epic = _sinceEpic,
            found = _found.ToArray(),
        });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out GiftSaveData data) || data.v != Version || data.found == null) return false;

            Clear();
            Tickets = Math.Max(0, data.tickets);
            Shells = Math.Max(0, data.shells);
            _sinceRare = Math.Max(0, data.since_rare);
            _sinceEpic = Math.Max(0, data.since_epic);

            // A toy that this version does not know stays in the list: a later version may have it again.
            foreach (string id in data.found)
            {
                if (!string.IsNullOrEmpty(id) && !_found.Contains(id)) Remember(id);
            }

            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            Clear();
            Tickets = _tuning.Value.FirstTickets;
        }

        /// <summary>The toys on the floor and in the tray are safe in the layout, so they count as found.</summary>
        public void SetDamaged()
        {
            SetNewGame();
            foreach (PlacedDecor placed in _layout.Placed) RememberToy(placed.DecorId);
            foreach (TrayItem item in _layout.Tray) RememberToy(item.DecorId);
        }

        private void RememberToy(string id)
        {
            if (!HasFound(id) && _catalog.TryGetDecor(id, out DecorDef decor) && decor.IsPrize) Remember(id);
        }

        private void Remember(string id)
        {
            _found.Add(id);
            FoundCount = 0;
            foreach (DecorDef prize in _catalog.Prizes)
            {
                if (_found.Contains(prize.Id)) FoundCount++;
            }
        }

        private void Clear()
        {
            _found.Clear();
            Tickets = Shells = FoundCount = _sinceRare = _sinceEpic = 0;
        }

        private bool TryPay(GiftPay pay)
        {
            switch (pay)
            {
                case GiftPay.Ticket:
                    Tickets--;
                    return true;
                case GiftPay.Shells:
                    Shells -= _tuning.Value.ShellsPerTurn;
                    return true;
                default:
                    return _wallet.TrySpend(_tuning.Value.Price, MoneyReason.GiftTurn);
            }
        }

        private DecorRarity PickRarity()
        {
            GiftTuning tuning = _tuning.Value;
            float roll = _random.Next01();
            DecorRarity rarity = roll < tuning.EpicChance ? DecorRarity.Epic
                : roll < tuning.EpicChance + tuning.RareChance ? DecorRarity.Rare
                : DecorRarity.Common;
            if (rarity == DecorRarity.Common && TurnsToRare == 1) rarity = DecorRarity.Rare;
            if (TurnsToEpic == 1) rarity = DecorRarity.Epic;

            _sinceEpic = rarity == DecorRarity.Epic ? 0 : _sinceEpic + 1;
            _sinceRare = rarity == DecorRarity.Common ? _sinceRare + 1 : 0;
            return rarity;
        }

        // A toy that the player has gets a second try, so the last ones of a kind do not take for ever.
        private DecorDef PickToy(DecorRarity rarity)
        {
            _choice.Clear();
            foreach (DecorDef prize in _catalog.Prizes)
            {
                if (prize.Rarity == rarity) _choice.Add(prize);
            }

            // Only in broken data: a rarity without a toy.
            if (_choice.Count == 0) _choice.AddRange(_catalog.Prizes);

            DecorDef toy = _choice[_random.Range(0, _choice.Count)];
            return HasFound(toy.Id) ? _choice[_random.Range(0, _choice.Count)] : toy;
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class GiftSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public int tickets;
            public int shells;
            public int since_rare;
            public int since_epic;
            public string[] found;
        }
    }
}
