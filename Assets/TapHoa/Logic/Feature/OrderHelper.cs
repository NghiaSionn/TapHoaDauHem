using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Somebody of the alley who orders a box when a shelf runs low, one after the other. Two places at the door stay
    /// free for the player. Rules: design/gdd/helpers.md. Main thread only.
    /// </summary>
    /// <example><code>
    /// var orderer = new OrderHelper(helpers, ordering, shelves, onTheWay, catalog, clock, saves, tuning);
    /// orderer.Tick(); // each frame, after the shelves
    /// </code></example>
    public sealed class OrderHelper
    {
        // A shelf runs low when at least this part of it is free, with everything counted that is on the way.
        private const int FreeShare = 2;

        private const int PlacesForThePlayer = 2;

        private readonly IHelpers _helpers;
        private readonly IOrdering _ordering;
        private readonly IShelves _shelves;
        private readonly IReadOnlyList<IStockSource> _onTheWay;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly ITuned<HelperTuning> _tuning;
        private readonly StockCount _coming = new StockCount();

        private double _nextLookAt = double.NegativeInfinity;

        /// <summary>Takes what the helper looks at.</summary>
        /// <param name="onTheWay">Everything that has goods which will come to a shelf.</param>
        public OrderHelper(
            IHelpers helpers, IOrdering ordering, IShelves shelves, IReadOnlyList<IStockSource> onTheWay,
            IGameClock clock, ISaveService saves, ITuned<HelperTuning> tuning)
        {
            _helpers = helpers ?? throw new ArgumentNullException(nameof(helpers));
            _ordering = ordering ?? throw new ArgumentNullException(nameof(ordering));
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _onTheWay = onTheWay ?? throw new ArgumentNullException(nameof(onTheWay));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <summary>Raised with the goods after an order.</summary>
        public event Action<string> Ordered;

        /// <summary>Looks at the shelves now and then. Call it once per frame.</summary>
        /// <example><code>orderer.Tick();</code></example>
        public void Tick()
        {
            if (!_saves.IsLoaded || _clock.IsPaused || _helpers.At(HelperRole.Orders) == null
                || !Deadline.IsReached(_clock.GameTime, _nextLookAt)) return;

            _nextLookAt = _clock.GameTime + _tuning.Value.OrderTime / _helpers.PaceOf(HelperRole.Orders);
            if (_ordering.UsedDoorSlots > _ordering.MaxDoorBoxes - 1 - PlacesForThePlayer) return;

            string goodId = FindWhatRunsOut();
            if (goodId == null || _ordering.TryOrder(goodId) != OrderResult.Ok) return;

            _helpers.AddWork(HelperRole.Orders);
            Ordered?.Invoke(goodId);
        }

        // The goods of the barest shelf that can be ordered.
        private string FindWhatRunsOut()
        {
            _coming.Clear();
            for (int i = 0; i < _onTheWay.Count; i++) _onTheWay[i].AddStockTo(_coming);

            string found = null;
            long most = 0;
            IReadOnlyList<ShelfInfo> shelves = _shelves.All;
            for (int i = 0; i < shelves.Count; i++)
            {
                ShelfInfo shelf = shelves[i];
                long free = shelf.FreeSpace - _coming.CountOf(shelf.GoodId);
                if (free * FreeShare < shelf.Capacity || free <= most
                    || _ordering.CanOrder(shelf.GoodId) != OrderResult.Ok) continue;

                most = free;
                found = shelf.GoodId;
            }

            return found;
        }
    }
}
