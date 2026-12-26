using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Whether somebody knocks, and why not.</summary>
    public enum KnockAnswer : byte
    {
        /// <summary>Somebody knocks.</summary>
        Ok,

        /// <summary>The save file is not read yet.</summary>
        NotLoaded,

        /// <summary>The level of the shop is too low.</summary>
        NotYet,

        /// <summary>Everybody has come.</summary>
        AllKnown,

        /// <summary>There is too little money.</summary>
        NotEnoughMoney,

        /// <summary>After this knock there would be no money for a box of goods.</summary>
        WouldStrand,
    }

    /// <summary>What the checkout needs to know of the helpers.</summary>
    /// <example><code>if (till.IsStaffed) speed = till.Speed;</code></example>
    public interface ITillHelper
    {
        /// <summary>Whether somebody stands behind the counter.</summary>
        bool IsStaffed { get; }

        /// <summary>A guest waits so long before the helper begins. Seconds of game time.</summary>
        float WaitTime { get; }

        /// <summary>How fast the helper scans, as a part of the shopkeeper.</summary>
        float Speed { get; }
    }

    /// <summary>The helpers for the eyes and the board. Rules: design/gdd/helpers.md. Main thread only.</summary>
    /// <example><code>foreach (HelperDef person in helpers.All) Draw(person, helpers.Knows(person.Id));</code></example>
    public interface IHelpers
    {
        /// <summary>Everybody who may come, in the order of the board. The first one is a present.</summary>
        IReadOnlyList<HelperDef> All { get; }

        /// <summary>How many have come.</summary>
        int KnownCount { get; }

        /// <summary>Who works now. Null for nobody.</summary>
        HelperDef OnShift { get; }

        /// <summary>What the next knock costs. 0 is free.</summary>
        int NextPrice { get; }

        /// <summary>The part of the knocks that brings a star now: 1 when only stars are left.</summary>
        float StarChance { get; }

        /// <summary>At most so many knocks until a star comes for sure. 1: the next one. 0: no star is left.</summary>
        int KnocksToStar { get; }

        /// <summary>True when this one has come.</summary>
        bool Knows(string id);

        /// <summary>Lets somebody work, or nobody for null. Somebody unknown changes nothing.</summary>
        void SetOnShift(string id);

        /// <summary>Whether somebody would knock now.</summary>
        KnockAnswer CanKnock();

        /// <summary>Pays, and somebody new comes and starts to work. Nothing happens unless it is Ok.</summary>
        KnockAnswer TryKnock(out HelperDef person);

        /// <summary>Raised when somebody new has come.</summary>
        event Action<HelperDef> Met;

        /// <summary>Raised when somebody else works, or nobody.</summary>
        event Action ShiftChanged;
    }

    /// <summary>
    /// The people of the alley who help at the counter: who has come, who works, and who knocks next. Nobody comes twice,
    /// and nobody works better than another. Rules: design/gdd/helpers.md. Main thread only.
    /// </summary>
    /// <example><code>if (helpers.TryKnock(out HelperDef person) == KnockAnswer.Ok) Welcome(person);</code></example>
    public sealed class Helpers : IHelpers, ITillHelper, ILaterSaveSection
    {
        private const int Version = 1;

        private readonly IWallet _wallet;
        private readonly IMoneyRecovery _recovery;
        private readonly ISaveService _saves;
        private readonly IShopLevel _level;
        private readonly IRandom _random;
        private readonly ITuned<HelperTuning> _tuning;
        private readonly IJson _json;
        private readonly List<string> _known = new List<string>();
        private readonly List<HelperDef> _choice = new List<HelperDef>();

        private string _onShiftId;
        private int _knocks;
        private int _sinceStar;

        /// <summary>Takes what a knock is paid with, and the level that lets people come.</summary>
        public Helpers(
            IWallet wallet, IMoneyRecovery recovery, ISaveService saves, IShopLevel level, IRandom random,
            ITuned<HelperTuning> tuning, IJson json)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _level.LevelUp += _ => WelcomeThePresent();
        }

        /// <inheritdoc/>
        public event Action<HelperDef> Met;

        /// <inheritdoc/>
        public event Action ShiftChanged;

        /// <inheritdoc/>
        public IReadOnlyList<HelperDef> All => _tuning.Value.People;

        /// <inheritdoc/>
        public int KnownCount { get; private set; }

        /// <inheritdoc/>
        public HelperDef OnShift => _onShiftId == null ? null : Find(_onShiftId);

        /// <inheritdoc/>
        public bool IsStaffed => OnShift != null;

        /// <inheritdoc/>
        public float WaitTime => _tuning.Value.WaitTime;

        /// <inheritdoc/>
        public float Speed => _tuning.Value.Speed;

        /// <inheritdoc/>
        public int NextPrice => _knocks < _tuning.Value.Prices.Count ? _tuning.Value.Prices[_knocks] : 0;

        /// <inheritdoc/>
        public float StarChance => CountLeft(isStar: true) == 0 ? 0f
            : CountLeft(isStar: false) == 0 || KnocksToStar == 1 ? 1f
            : _tuning.Value.StarChance;

        /// <inheritdoc/>
        public int KnocksToStar => CountLeft(isStar: true) == 0 ? 0
            : Math.Min(Math.Max(1, _tuning.Value.StarWithin - _sinceStar), CountLeft(isStar: false) + 1);

        /// <inheritdoc/>
        public string Key => "helpers";

        /// <inheritdoc/>
        public int LoadOrder => 97;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <inheritdoc/>
        public bool Knows(string id) => _known.Contains(id);

        /// <inheritdoc/>
        public void SetOnShift(string id)
        {
            if (id == _onShiftId || id != null && (!Knows(id) || Find(id) == null)) return;

            _onShiftId = id;
            _saves.RequestSave(SaveReason.MoneySpent);
            ShiftChanged?.Invoke();
        }

        /// <inheritdoc/>
        public KnockAnswer CanKnock()
        {
            if (!_saves.IsLoaded) return KnockAnswer.NotLoaded;
            if (!_level.HasKnocks) return KnockAnswer.NotYet;
            if (KnownCount >= All.Count) return KnockAnswer.AllKnown;
            if (NextPrice == 0) return KnockAnswer.Ok;
            if (_wallet.Balance < NextPrice) return KnockAnswer.NotEnoughMoney;

            // The same rule as for everything that is not goods: money.md, rule 9.
            return _recovery.CanBuyDecor(NextPrice) ? KnockAnswer.Ok : KnockAnswer.WouldStrand;
        }

        /// <inheritdoc/>
        public KnockAnswer TryKnock(out HelperDef person)
        {
            person = null;
            KnockAnswer answer = CanKnock();
            if (answer != KnockAnswer.Ok) return answer;
            if (NextPrice > 0 && !_wallet.TrySpend(NextPrice, MoneyReason.Knock)) return KnockAnswer.NotEnoughMoney;

            person = PickSomebody();
            _knocks++;
            _sinceStar = person.IsStar ? 0 : _sinceStar + 1;
            Welcome(person);
            return KnockAnswer.Ok;
        }

        /// <summary>
        /// Lets the present come when the level is high enough. Also call it once after loading: an old save file may have
        /// the level without the person.
        /// </summary>
        /// <example><code>helpers.WelcomeThePresent();</code></example>
        public void WelcomeThePresent()
        {
            if (_level.HasFirstHelper && All.Count > 0 && !Knows(All[0].Id)) Welcome(All[0]);
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new HelperSaveData
        {
            v = Version,
            known = _known.ToArray(),
            on_shift = _onShiftId ?? string.Empty,
            knocks = _knocks,
            since_star = _sinceStar,
        });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out HelperSaveData data) || data.v != Version || data.known == null) return false;

            SetNewGame();

            // Somebody whom this version does not know stays in the list: a later version may have them again.
            foreach (string id in data.known)
            {
                if (!string.IsNullOrEmpty(id) && !Knows(id)) Remember(id);
            }

            _onShiftId = Knows(data.on_shift) ? data.on_shift : null;
            _knocks = Math.Max(0, data.knocks);
            _sinceStar = Math.Max(0, data.since_star);
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            _known.Clear();
            _onShiftId = null;
            KnownCount = _knocks = _sinceStar = 0;
        }

        /// <summary>The first one comes again by the level. The others knock again, from the first price on.</summary>
        public void SetDamaged() => SetNewGame();

        private void Welcome(HelperDef person)
        {
            Remember(person.Id);
            _onShiftId = person.Id;

            // At once: closing the game must not give the knock back.
            _saves.RequestSave(SaveReason.MoneySpent);
            Met?.Invoke(person);
            ShiftChanged?.Invoke();
        }

        private void Remember(string id)
        {
            _known.Add(id);
            KnownCount = 0;
            for (int i = 0; i < All.Count; i++)
            {
                if (Knows(All[i].Id)) KnownCount++;
            }
        }

        private HelperDef PickSomebody()
        {
            bool isStar = _random.Next01() < StarChance;
            _choice.Clear();

            // From the first one on too: a damaged save file may have lost the present.
            foreach (HelperDef person in All)
            {
                if (person.IsStar == isStar && !Knows(person.Id)) _choice.Add(person);
            }

            return _choice[_random.Range(0, _choice.Count)];
        }

        // No foreach: over an interface it allocates, and the board asks in every frame.
        private int CountLeft(bool isStar)
        {
            int count = 0;
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].IsStar == isStar && !Knows(All[i].Id)) count++;
            }

            return count;
        }

        private HelperDef Find(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Id == id) return All[i];
            }

            return null;
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class HelperSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public string[] known;
            public string on_shift;
            public int knocks;
            public int since_star;
        }
    }
}
