using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Now and then the whole alley wants one good for a short time. Rules: design/gdd/craze.md. Not saved. Main thread
    /// only.
    /// </summary>
    /// <example><code>
    /// customers.Crave(craze);
    /// craze.Started += goodId => ShowNotice(goodId);
    /// </code></example>
    public sealed class Craze
    {
        private readonly IShelves _shelves;
        private readonly IItemCatalog _catalog;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly IRandom _random;
        private readonly Func<int> _level;
        private readonly ITuned<CrazeTuning> _tuning;
        private readonly List<string> _choices = new List<string>(16);

        private double _startsAt = double.PositiveInfinity;
        private double _endsAt;

        /// <summary>Starts without a craze.</summary>
        /// <param name="level">The level of the shop.</param>
        public Craze(
            IShelves shelves, IItemCatalog catalog, IGameClock clock, ISaveService saves, IRandom random,
            Func<int> level, ITuned<CrazeTuning> tuning)
        {
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _clock.PhaseChanged += OnPhaseChanged;
        }

        /// <summary>It begins. The good.</summary>
        public event Action<string> Started;

        /// <summary>The good that everybody wants now, or null.</summary>
        public string GoodId { get; private set; }

        /// <summary>The good of the newest craze, also when it is over. Null before the first one.</summary>
        public string LastGoodId { get; private set; }

        /// <summary>The shelf draws so many times more guests than a plain one.</summary>
        public float Pull => _tuning.Value.Pull;

        /// <summary>True when everybody wants this good now.</summary>
        /// <example><code>if (craze.Is(shelf.GoodId)) ShowFlame();</code></example>
        public bool Is(string goodId) => GoodId != null && GoodId == goodId;

        /// <summary>Call once for each frame.</summary>
        public void Tick()
        {
            if (!_saves.IsLoaded || _clock.IsPaused) return;

            double now = _clock.GameTime;
            if (GoodId != null)
            {
                if (Deadline.IsReached(now, _endsAt) || !IsOnAShelf(GoodId)) GoodId = null;
                return;
            }

            if (!Deadline.IsReached(now, _startsAt)) return;

            _startsAt = double.PositiveInfinity;
            string good = Choose();
            if (good == null) return;

            GoodId = LastGoodId = good;
            _endsAt = now + _tuning.Value.Length;
            Started?.Invoke(good);
        }

        private void OnPhaseChanged(PhaseChange change)
        {
            if (change.Instant || GoodId != null || _level() < _tuning.Value.Level) return;
            if (_random.Next01() < _tuning.Value.Chance) _startsAt = _clock.GameTime + _tuning.Value.Delay;
        }

        // Goods that sell well at this time anyway are left out: nobody would see a difference.
        private string Choose()
        {
            _choices.Clear();
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                string good = _shelves.All[i].GoodId;
                if (good == null || good == LastGoodId || _choices.Contains(good)) continue;
                if (_catalog.TryGetGood(good, out GoodDef def) && !def.BusyTime.Is(_clock.Phase)) _choices.Add(good);
            }

            return _choices.Count == 0 ? null : _choices[_random.Range(0, _choices.Count)];
        }

        private bool IsOnAShelf(string good)
        {
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                if (_shelves.All[i].GoodId == good) return true;
            }

            return false;
        }
    }
}
