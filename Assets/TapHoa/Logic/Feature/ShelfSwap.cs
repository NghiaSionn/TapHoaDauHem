using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What the screen needs to know about shelves that can sell other goods. Main thread only.</summary>
    /// <example><code>float turned = swap.TurningShelfId == shelf.Id ? swap.Progress : 0f;</code></example>
    public interface IShelfSwap
    {
        /// <summary>
        /// The carried goods that no shelf sells, or null. With two of them, the box that would be emptied first.
        /// </summary>
        string HomelessGoodId { get; }

        /// <summary>
        /// True when standing still at this shelf would make it sell <see cref="HomelessGoodId"/>. A bare shelf whose own
        /// goods are in the hands is filled with those instead.
        /// </summary>
        /// <example><code>Sprite icon = IconOf(swap.IsOffered(shelf) ? swap.HomelessGoodId : shelf.GoodId);</code></example>
        bool IsOffered(ShelfInfo shelf);

        /// <summary>The shelf that is about to sell <see cref="HomelessGoodId"/>, or null.</summary>
        string TurningShelfId { get; }

        /// <summary>True once a shelf has started to sell other goods, ever in this shop.</summary>
        bool HasSwapped { get; }

        /// <summary>How long the shopkeeper has stood still there, from 0 to 1. 0 without such a shelf.</summary>
        float Progress { get; }
    }

    /// <summary>
    /// Lets a bare shelf sell the carried goods once the shopkeeper has stood still at it for a moment. Walking past never
    /// changes a shelf. Rules: design/gdd/unlocks.md, core rules 9 to 14; ADR-0009, section 9. Main thread only.
    /// </summary>
    /// <example><code>
    /// var swap = new ShelfSwap(shelves, carry, rings, shopkeeper, clock, saves, catalog, unlocks, places, tuning);
    /// swap.Tick(); // each frame, before the carried boxes, so the first unit flies in the same frame
    /// </code></example>
    public sealed class ShelfSwap : IShelfSwap
    {
        private readonly IShelves _shelves;
        private readonly ICarryStack _carry;
        private readonly IInteractionRings _rings;
        private readonly IShopkeeper _shopkeeper;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly IItemCatalog _catalog;
        private readonly Unlocks _unlocks;
        private readonly CarryPlaces _places;
        private readonly ITuned<UnlockTuning> _tuning;

        private string _turningGoodId;
        private double _startedAt;

        /// <summary>Connects the rule to what it looks at.</summary>
        /// <param name="shelves">Told to sell other goods.</param>
        /// <param name="carry">The boxes in the hands.</param>
        /// <param name="rings">Says at which shelves the shopkeeper stands, the nearest first.</param>
        /// <param name="shopkeeper">Says whether it stands still.</param>
        /// <param name="clock">Counts the time to stand still.</param>
        /// <param name="saves">Nothing happens before the game is loaded.</param>
        /// <param name="catalog">Says in which pack goods are.</param>
        /// <param name="unlocks">Says what is open, and remembers the first change.</param>
        /// <param name="places">Which spot belongs to which shelf.</param>
        /// <param name="tuning">How long to stand still.</param>
        public ShelfSwap(
            IShelves shelves, ICarryStack carry, IInteractionRings rings, IShopkeeper shopkeeper, IGameClock clock,
            ISaveService saves, IItemCatalog catalog, Unlocks unlocks, CarryPlaces places, ITuned<UnlockTuning> tuning)
        {
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _carry = carry ?? throw new ArgumentNullException(nameof(carry));
            _rings = rings ?? throw new ArgumentNullException(nameof(rings));
            _shopkeeper = shopkeeper ?? throw new ArgumentNullException(nameof(shopkeeper));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _unlocks = unlocks ?? throw new ArgumentNullException(nameof(unlocks));
            _places = places ?? throw new ArgumentNullException(nameof(places));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <inheritdoc/>
        public string HomelessGoodId { get; private set; }

        /// <inheritdoc/>
        public string TurningShelfId { get; private set; }

        /// <inheritdoc/>
        public bool HasSwapped => _unlocks.HasSwapped;

        /// <inheritdoc/>
        public float Progress => TurningShelfId == null
            ? 0f
            : new TimedMotion(_startedAt, _tuning.Value.SwapHold).Progress(_clock.GameTime);

        /// <inheritdoc/>
        public bool IsOffered(ShelfInfo shelf) =>
            HomelessGoodId != null && shelf.IsBare && !_carry.IsHolding(shelf.GoodId);

        /// <summary>Counts, and changes the shelf at the end. Call it once per frame, after the rings.</summary>
        /// <example><code>swap.Tick();</code></example>
        public void Tick()
        {
            HomelessGoodId = _saves.IsLoaded ? FindHomelessGood() : null;
            ShelfInfo shelf = CanTurn() ? FindBareShelfHere() : null;
            if (shelf == null)
            {
                TurningShelfId = _turningGoodId = null;
                return;
            }

            // Another shelf or other goods: the player meant something else, so the time starts again.
            if (shelf.Id != TurningShelfId || HomelessGoodId != _turningGoodId)
            {
                TurningShelfId = shelf.Id;
                _turningGoodId = HomelessGoodId;
                _startedAt = _clock.GameTime;
            }

            if (!Deadline.IsReached(_clock.GameTime, _startedAt + _tuning.Value.SwapHold)) return;

            if (_shelves.TrySetGood(shelf.Id, HomelessGoodId)) _unlocks.MarkSwapped();
            TurningShelfId = _turningGoodId = null;
            HomelessGoodId = FindHomelessGood();
        }

        // A spot stays "inside" while the game decorates or is away, but nothing may happen in it then.
        private bool CanTurn() =>
            HomelessGoodId != null && !_rings.IsLocked && !_shopkeeper.IsMoving && !CanStockHere();

        // An opened box first, then the highest: design/gdd/carry-stock.md, core rule 4.
        private string FindHomelessGood()
        {
            string found = null;
            IReadOnlyList<BoxData> boxes = _carry.Boxes;
            for (int i = boxes.Count - 1; i >= 0; i--)
            {
                string goodId = boxes[i].GoodId;
                if (_shelves.FindShelfOf(goodId) != null || !IsOpen(goodId)) continue;
                if (boxes[i].Opened) return goodId;
                found ??= goodId;
            }

            return found;
        }

        private bool IsOpen(string goodId) =>
            _catalog.TryGetGood(goodId, out GoodDef good) && _unlocks.IsOpen(good.PackId);

        // The same question as design/gdd/carry-stock.md, core rule 3: then the hands work and the shelf waits.
        private bool CanStockHere()
        {
            IReadOnlyList<BoxData> boxes = _carry.Boxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                ShelfInfo shelf = _shelves.FindShelfOf(boxes[i].GoodId);
                if (shelf != null && shelf.FreeSpace > 0 && IsHere(shelf.Id)) return true;
            }

            return false;
        }

        private bool IsHere(string shelfId)
        {
            IReadOnlyList<string> inside = _rings.InsideSpots;
            for (int i = 0; i < inside.Count; i++)
            {
                if (_places.ShelfBySpot.TryGetValue(inside[i], out string id) && id == shelfId) return true;
            }

            return false;
        }

        private ShelfInfo FindBareShelfHere()
        {
            IReadOnlyList<string> inside = _rings.InsideSpots;
            for (int i = 0; i < inside.Count; i++)
            {
                if (!_places.ShelfBySpot.TryGetValue(inside[i], out string shelfId)) continue;

                for (int s = 0; s < _shelves.All.Count; s++)
                {
                    if (_shelves.All[s].Id == shelfId && _shelves.All[s].IsBare) return _shelves.All[s];
                }
            }

            return null;
        }
    }
}
