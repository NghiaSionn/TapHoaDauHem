using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What a guest looks at. The numbers are places in the save file: never change them.</summary>
    public enum ShopMark
    {
        /// <summary>No litter on the floor.</summary>
        Clean = 0,

        /// <summary>Decor in the shop.</summary>
        Pretty = 1,

        /// <summary>Goods on every shelf.</summary>
        Stocked = 2,

        /// <summary>A short wait at the counter.</summary>
        Quick = 3,

        /// <summary>Everything was fine. Only in <see cref="Opinion"/>.</summary>
        AllGood = 4,
    }

    /// <summary>What a guest shows on the way out.</summary>
    public readonly struct Opinion
    {
        /// <summary>Copies the values.</summary>
        public Opinion(int customerId, ShopMark mark)
        {
            CustomerId = customerId;
            Mark = mark;
        }

        /// <summary>Who.</summary>
        public int CustomerId { get; }

        /// <summary>What was wrong, or <see cref="ShopMark.AllGood"/>.</summary>
        public ShopMark Mark { get; }
    }

    /// <summary>The stars of the shop. Rules: design/gdd/shop-stars.md. Main thread only.</summary>
    /// <example><code>bar.fillAmount = stars.MarkOf(ShopMark.Clean);</code></example>
    public interface IShopStars
    {
        /// <summary>1 to 5, with parts of a star.</summary>
        float Stars { get; }

        /// <summary>How many guests come, where 1 is the usual number.</summary>
        float GuestFactor { get; }

        /// <summary>One of the four marks, 0 to 1.</summary>
        float MarkOf(ShopMark mark);

        /// <summary>A guest shows a picture over the head.</summary>
        event Action<Opinion> OpinionShown;
    }

    /// <summary>
    /// What the last guests thought of the shop: each one moves the four marks a little. Low stars cost nothing but some
    /// guests. Rules: design/gdd/shop-stars.md. Main thread only.
    /// </summary>
    /// <example><code>
    /// var stars = new ShopStars(customers, litter.CountOnFloor, charm.Count, clock, tuning, json);
    /// customers.ComeFor(stars);
    /// </code></example>
    public sealed class ShopStars : IShopStars, ILaterSaveSection
    {
        private const int Version = 1;
        private const int MarkCount = 4;
        private const float NewShop = 0.5f;

        // In the save file a mark is a whole number.
        private const float SavedParts = 1000f;

        private readonly Func<int> _litterCount;
        private readonly Func<int> _decorPoints;
        private readonly IGameClock _clock;
        private readonly ITuned<StarTuning> _tuning;
        private readonly IJson _json;
        private readonly float[] _marks = { NewShop, NewShop, NewShop, NewShop };
        private double _shownAt = double.NegativeInfinity;

        /// <summary>Listens to the guests at once.</summary>
        /// <param name="customers">Say when a visit is over.</param>
        /// <param name="litterCount">Pieces on the floor now.</param>
        /// <param name="decorPoints">Points of the decor that stands in the shop. Asked once for each guest.</param>
        public ShopStars(
            ICustomersRead customers, Func<int> litterCount, Func<int> decorPoints, IGameClock clock,
            ITuned<StarTuning> tuning, IJson json)
        {
            if (customers == null) throw new ArgumentNullException(nameof(customers));
            _litterCount = litterCount ?? throw new ArgumentNullException(nameof(litterCount));
            _decorPoints = decorPoints ?? throw new ArgumentNullException(nameof(decorPoints));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            customers.VisitEnded += OnVisitEnded;
        }

        /// <inheritdoc/>
        public event Action<Opinion> OpinionShown;

        /// <inheritdoc/>
        public float Stars => 1f + (_marks[0] + _marks[1] + _marks[2] + _marks[3]) * 4f / MarkCount;

        /// <inheritdoc/>
        public float GuestFactor
        {
            get
            {
                StarTuning tuning = _tuning.Value;
                return tuning.FewGuests + (tuning.ManyGuests - tuning.FewGuests) * (Stars - 1f) / 4f;
            }
        }

        /// <inheritdoc/>
        public string Key => "stars";

        /// <inheritdoc/>
        public int LoadOrder => 100;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <inheritdoc/>
        public float MarkOf(ShopMark mark) => _marks[(int)mark];

        /// <inheritdoc/>
        public string Capture() => _json.Write(new StarSaveData
        {
            v = Version, clean = Saved(0), pretty = Saved(1), stocked = Saved(2), quick = Saved(3),
        });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out StarSaveData data) || data.v != Version) return false;

            _marks[0] = Restored(data.clean);
            _marks[1] = Restored(data.pretty);
            _marks[2] = Restored(data.stocked);
            _marks[3] = Restored(data.quick);
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            for (int i = 0; i < MarkCount; i++) _marks[i] = NewShop;
        }

        /// <summary>Like a new shop: the next guests say how it is.</summary>
        public void SetDamaged() => SetNewGame();

        private void OnVisitEnded(VisitInfo visit)
        {
            StarTuning tuning = _tuning.Value;
            ShopMark worst = ShopMark.AllGood;
            float least = 1f;
            Rate(ShopMark.Stocked, visit.Bought ? 1f - visit.EmptyShelves * 0.5f : 0f);
            if (visit.Bought) Rate(ShopMark.Quick, (tuning.WaitLong - visit.Wait) / (tuning.WaitLong - tuning.WaitFine));
            Rate(ShopMark.Clean, 1f - (float)_litterCount() / tuning.DirtyCount);
            Rate(ShopMark.Pretty, (float)_decorPoints() / tuning.PrettyPoints);

            // Neither glad nor cross: nothing to show.
            bool isCross = least < tuning.ComplaintBelow;
            if (!isCross && worst != ShopMark.AllGood) return;
            if (!Deadline.IsReached(_clock.GameTime, _shownAt + tuning.ComplaintGap)) return;

            _shownAt = _clock.GameTime;
            OpinionShown?.Invoke(new Opinion(visit.CustomerId, worst));

            void Rate(ShopMark mark, float value)
            {
                value = Math.Clamp(value, 0f, 1f);
                _marks[(int)mark] += tuning.OpinionWeight * (value - _marks[(int)mark]);
                if (value >= least) return;

                least = value;
                worst = mark;
            }
        }

        private int Saved(int mark) => (int)MathF.Round(_marks[mark] * SavedParts);

        private static float Restored(int saved) => Math.Clamp(saved / SavedParts, 0f, 1f);

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class StarSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public int clean;
            public int pretty;
            public int stocked;
            public int quick;
        }
    }
}
