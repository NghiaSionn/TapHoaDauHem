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

        /// <summary>Who does this work now. Null for nobody.</summary>
        /// <example><code>HelperDef cashier = helpers.At(HelperRole.Counter);</code></example>
        HelperDef At(HelperRole role);

        /// <summary>What this one does now. Somebody unknown rests.</summary>
        HelperRole RoleOf(string id);

        /// <summary>What the next knock costs. 0 is free.</summary>
        int NextPrice { get; }

        /// <summary>The part of the knocks that brings a star now: 1 when only stars are left.</summary>
        float StarChance { get; }

        /// <summary>At most so many knocks until a star comes for sure. 1: the next one. 0: no star is left.</summary>
        int KnocksToStar { get; }

        /// <summary>True when this one has come.</summary>
        bool Knows(string id);

        /// <summary>
        /// Gives somebody this work, and whoever did it before rests. Somebody unknown, or work that waits for a level,
        /// changes nothing.
        /// </summary>
        /// <example><code>helpers.SetRole("help_teo", HelperRole.Shelves);</code></example>
        void SetRole(string id, HelperRole role);

        /// <summary>
        /// Gives somebody the next work that nobody does, and after the last one a rest. When everybody has work, who
        /// rests goes to the counter.
        /// </summary>
        /// <example><code>helpers.SendOn("help_teo"); // the player tapped the face</code></example>
        void SendOn(string id);

        /// <summary>Whether somebody would knock now.</summary>
        KnockAnswer CanKnock();

        /// <summary>Pays, and somebody new comes and starts to work. Nothing happens unless it is Ok.</summary>
        KnockAnswer TryKnock(out HelperDef person);

        /// <summary>Points of skill, from 0. The person keeps them in every role.</summary>
        int SkillOf(string id);

        /// <summary>How fast the one with this work is. 1 is somebody new.</summary>
        float PaceOf(HelperRole role);

        /// <summary>Whoever has this work did one unit, piece or box of it.</summary>
        void AddWork(HelperRole role);

        /// <summary>Somebody got a point of skill.</summary>
        event Action<HelperDef> GotBetter;

        /// <summary>Raised when somebody new has come.</summary>
        event Action<HelperDef> Met;

        /// <summary>Raised when somebody has other work, or none.</summary>
        event Action ShiftChanged;
    }

    /// <summary>
    /// The people of the alley who help: who has come, who does what, and who knocks next. Nobody comes twice,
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

        // Beside the names, in the same order.
        private readonly List<int> _work = new List<int>();
        private readonly List<HelperDef> _choice = new List<HelperDef>();

        // By role. The place of those who rest stays empty.
        private readonly string[] _workers = new string[(int)HelperRole.Floor + 1];

        private bool _isFromBeforeTheRoles;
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
            _level.LevelUp += OnLevelUp;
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
        public HelperDef At(HelperRole role) => _workers[(int)role] == null ? null : Find(_workers[(int)role]);

        /// <inheritdoc/>
        public bool IsStaffed => At(HelperRole.Counter) != null;

        /// <inheritdoc/>
        public float WaitTime => _tuning.Value.WaitTime;

        /// <inheritdoc/>
        public float Speed => _tuning.Value.Speed * PaceOf(HelperRole.Counter);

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
        public event Action<HelperDef> GotBetter;

        /// <summary>How many have work now.</summary>
        public int WorkingCount
        {
            get
            {
                int count = 0;
                for (int i = 1; i < _workers.Length; i++)
                {
                    if (At((HelperRole)i) != null) count++;
                }

                return count;
            }
        }

        /// <inheritdoc/>
        public int SkillOf(string id)
        {
            int index = _known.IndexOf(id);
            return index < 0 ? 0 : _tuning.Value.SkillFor(_work[index]);
        }

        /// <inheritdoc/>
        public float PaceOf(HelperRole role) => 1f + _tuning.Value.SkillBonus * SkillOf(_workers[(int)role]);

        /// <inheritdoc/>
        public void AddWork(HelperRole role)
        {
            HelperDef person = At(role);
            if (person == null) return;

            int index = _known.IndexOf(person.Id);
            int before = SkillOf(person.Id);
            _work[index] += _tuning.Value.WorkOf(role);
            if (SkillOf(person.Id) == before) return;

            _saves.RequestSave(SaveReason.MoneySpent);
            GotBetter?.Invoke(person);
            ShiftChanged?.Invoke();
        }

        /// <summary>For the event of the till.</summary>
        public void AddScan(ItemScannedInfo item)
        {
            if (item.IsByHelper) AddWork(HelperRole.Counter);
        }

        /// <inheritdoc/>
        public bool Knows(string id) => _known.Contains(id);

        /// <inheritdoc/>
        public HelperRole RoleOf(string id)
        {
            for (int i = 1; i < _workers.Length; i++)
            {
                if (_workers[i] == id && id != null) return (HelperRole)i;
            }

            return HelperRole.Resting;
        }

        /// <inheritdoc/>
        public void SetRole(string id, HelperRole role)
        {
            if (!Knows(id) || Find(id) == null || RoleOf(id) == role || _level.Level < _level.LevelFor(role)) return;

            Put(id, role);
            _saves.RequestSave(SaveReason.MoneySpent);
            ShiftChanged?.Invoke();
        }

        /// <inheritdoc/>
        public void SendOn(string id)
        {
            HelperRole now = RoleOf(id);
            HelperRole next = NextFree(now);
            SetRole(id, next == HelperRole.Resting && now == HelperRole.Resting ? HelperRole.Counter : next);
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

            // Whoever rested because there was nothing else to do gets the new work.
            if (!_isFromBeforeTheRoles) return;

            _isFromBeforeTheRoles = false;
            for (HelperRole role = NextFree(HelperRole.Resting); role != HelperRole.Resting; role = NextFree(role)) Fill(role);
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new HelperSaveData
        {
            v = Version,
            roles = "yes",
            known = _known.ToArray(),
            work = _work.ToArray(),
            on_shift = _workers[(int)HelperRole.Counter] ?? string.Empty,
            on_shelves = _workers[(int)HelperRole.Shelves] ?? string.Empty,
            on_orders = _workers[(int)HelperRole.Orders] ?? string.Empty,
            on_floor = _workers[(int)HelperRole.Floor] ?? string.Empty,
            knocks = _knocks,
            since_star = _sinceStar,
        });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out HelperSaveData data) || data.v != Version || data.known == null) return false;

            SetNewGame();

            // Somebody whom this version does not know stays in the list: a later version may have them again.
            for (int i = 0; i < data.known.Length; i++)
            {
                string id = data.known[i];
                if (string.IsNullOrEmpty(id) || Knows(id)) continue;

                // A file from before the skill has no list of work.
                Remember(id);
                if (data.work != null && i < data.work.Length) _work[_work.Count - 1] = Math.Max(0, data.work[i]);
            }

            _isFromBeforeTheRoles = string.IsNullOrEmpty(data.roles);
            Restore(data.on_shift, HelperRole.Counter);
            Restore(data.on_shelves, HelperRole.Shelves);
            Restore(data.on_orders, HelperRole.Orders);
            Restore(data.on_floor, HelperRole.Floor);
            _knocks = Math.Max(0, data.knocks);
            _sinceStar = Math.Max(0, data.since_star);
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            _known.Clear();
            _work.Clear();
            Array.Clear(_workers, 0, _workers.Length);
            _isFromBeforeTheRoles = false;
            KnownCount = _knocks = _sinceStar = 0;
        }

        /// <summary>The first one comes again by the level. The others knock again, from the first price on.</summary>
        public void SetDamaged() => SetNewGame();

        private void Welcome(HelperDef person)
        {
            Remember(person.Id);

            // Without other work, the new one takes the counter: the player wants to see the new face.
            HelperRole free = NextFree(HelperRole.Resting);
            Put(person.Id, free == HelperRole.Resting ? HelperRole.Counter : free);

            // At once: closing the game must not give the knock back.
            _saves.RequestSave(SaveReason.MoneySpent);
            Met?.Invoke(person);
            ShiftChanged?.Invoke();
        }

        private void OnLevelUp(int level)
        {
            WelcomeThePresent();
            for (int i = 1; i < _workers.Length; i++)
            {
                if (_level.LevelFor((HelperRole)i) == level) Fill((HelperRole)i);
            }
        }

        // Gives work that nobody does to the first one who rests.
        private void Fill(HelperRole role)
        {
            if (At(role) != null) return;

            for (int i = 0; i < All.Count; i++)
            {
                if (!Knows(All[i].Id) || RoleOf(All[i].Id) != HelperRole.Resting) continue;

                SetRole(All[i].Id, role);
                return;
            }
        }

        // The next work after this one that is open and that nobody does, or rest.
        private HelperRole NextFree(HelperRole after)
        {
            for (int i = (int)after + 1; i < _workers.Length; i++)
            {
                if (At((HelperRole)i) == null && _level.Level >= _level.LevelFor((HelperRole)i)) return (HelperRole)i;
            }

            return HelperRole.Resting;
        }

        private void Put(string id, HelperRole role)
        {
            _workers[(int)RoleOf(id)] = null;
            if (role != HelperRole.Resting) _workers[(int)role] = id;
        }

        private void Restore(string id, HelperRole role)
        {
            if (!string.IsNullOrEmpty(id) && Knows(id) && RoleOf(id) == HelperRole.Resting) Put(id, role);
        }

        private void Remember(string id)
        {
            _known.Add(id);
            _work.Add(0);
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

            // Beside the names. Empty in a file from before the skill.
            public int[] work;
            public string on_shift;
            public string on_shelves;
            public string on_orders;
            public string on_floor;

            // Empty in a file from before there was more than the counter.
            public string roles;
            public int knocks;
            public int since_star;
        }
    }
}
