using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>Which screen the player looks at. The same step points at another thing on each.</summary>
    internal enum GuideScreen : byte
    {
        Shop,
        GoodsTab,
        DecorTab,
        Decorating,
    }

    /// <summary>
    /// Looks at the shop and finds what the guide can point at. It remembers only the box that it showed last. Rules:
    /// design/gdd/guide-hints.md, 1 and 8. Main thread only. A call allocates nothing.
    /// </summary>
    /// <example><code>
    /// var work = new GuideWork(ordering, carry, shelves, swap, customers, rings, shopkeeper, catalog, shop, layout, clock,
    ///     boxSpots, counterSpotId, tuning);
    /// </code></example>
    public sealed class GuideWork
    {
        private const int NoSlot = -1;

        private static readonly GuideTarget Counter = new GuideTarget(GuideTargetKind.Counter);
        private static readonly GuideTarget Computer = new GuideTarget(GuideTargetKind.Computer);
        private static readonly GuideTarget Button = new GuideTarget(GuideTargetKind.DecorateButton);
        private static readonly GuideTarget TrayCell = new GuideTarget(GuideTargetKind.FirstTrayCell);

        private static readonly GuideTarget GoodsTab =
            new GuideTarget(GuideTargetKind.PanelTab, tab: PanelTab.Goods);

        private static readonly GuideTarget DecorTab =
            new GuideTarget(GuideTargetKind.PanelTab, tab: PanelTab.Decor);

        private readonly IOrdering _ordering;
        private readonly ICarryStack _carry;
        private readonly IShelves _shelves;
        private readonly IShelfSwap _swap;
        private readonly ICustomerQueue _queue;
        private readonly IInteractionRings _rings;
        private readonly IShopkeeper _shopkeeper;
        private readonly IItemCatalog _catalog;
        private readonly IDecorShop _shop;
        private readonly IShopLayoutRead _layout;
        private readonly IGameClock _clock;
        private readonly IReadOnlyList<Vector2> _boxSpots;
        private readonly string _counterSpotId;
        private readonly ITuned<GuideTuning> _tuning;
        private readonly ITillHelper _helper;

        private int _shownSlot = NoSlot;

        /// <summary>Only keeps what it looks at.</summary>
        /// <param name="boxSpots">Where the boxes stand at the door, slot 0 first.</param>
        /// <param name="counterSpotId">The ring behind the counter. Null when the shop has none.</param>
        public GuideWork(
            IOrdering ordering, ICarryStack carry, IShelves shelves, IShelfSwap swap, ICustomerQueue queue,
            IInteractionRings rings, IShopkeeper shopkeeper, IItemCatalog catalog, IDecorShop shop, IShopLayoutRead layout, IGameClock clock,
            IReadOnlyList<Vector2> boxSpots, string counterSpotId, ITuned<GuideTuning> tuning, ITillHelper helper = null)
        {
            _ordering = ordering;
            _carry = carry;
            _shelves = shelves;
            _swap = swap;
            _queue = queue;
            _rings = rings;
            _shopkeeper = shopkeeper;
            _catalog = catalog;
            _shop = shop;
            _layout = layout;
            _clock = clock;
            _boxSpots = boxSpots;
            _counterSpotId = counterSpotId;
            _tuning = tuning;
            _helper = helper;
        }

        /// <summary>Finds the target of a step, 1 to 7. Returns false when the step has none now.</summary>
        internal bool TryFindStep(int step, GuideScreen screen, out GuideTarget target)
        {
            target = default;
            switch (step)
            {
                case 1:
                    return TryFindBox(onlyForEmptyShelves: false, out target);
                case 2:
                    return TryFindShelf(out target);
                case 3:
                    target = Counter;
                    return _queue.WaitingCount > 0;
                case 4:
                    return TryFindGoodToOrder(screen, out target);
                case 5:
                    string decorId = CheapestDecor();
                    return decorId != null && TryKeepStep(step, screen, decorId, default, out target);
                case 6:
                    target = Button;
                    return _layout.Tray.Count > 0;
                case 7:
                    target = screen == GuideScreen.Decorating ? TrayCell : Button;
                    return _layout.Tray.Count > 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(step));
            }
        }

        /// <summary>
        /// Points at the same thing again after its reason has gone, on the screen of now. Returns false when it is not
        /// there any more.
        /// </summary>
        /// <param name="cellId">The cell of the panel that the step showed last. Null when it showed none.</param>
        internal bool TryKeepStep(int step, GuideScreen screen, string cellId, in GuideTarget last, out GuideTarget target)
        {
            switch (step)
            {
                case 4:
                    return TryPlaceCell(PanelTab.Goods, cellId, screen, out target);
                case 5:
                    return TryPlaceCell(PanelTab.Decor, cellId, screen, out target);
                default:
                    // The box is in the hands, or the tray is empty.
                    target = last;
                    return step == 2 || step == 3;
            }
        }

        /// <summary>
        /// Finds the shelf that can sell the carried goods without one, until the player has changed a shelf once. Rules:
        /// design/gdd/guide-hints.md, 3b.
        /// </summary>
        internal bool TryFindFirstSwap(out GuideTarget target)
        {
            target = default;
            return !_swap.HasSwapped && _swap.HomelessGoodId != null && TryFindNearestBareShelf(out target);
        }

        /// <summary>Finds the most urgent work for a player who stands still.</summary>
        internal bool TryFindNudge(out GuideTarget target)
        {
            target = Counter;
            bool isStaffed = _helper != null && _helper.IsStaffed;
            if (_queue.WaitingCount > 0 && !isStaffed && !IsAtCounter()) return true;
            if (TryFindShelf(out target) || TryFindShelfForAnyBox(out target)) return true;
            if (TryFindBox(onlyForEmptyShelves: true, out target)) return true;

            target = Computer;
            return _ordering.DoorBoxes.Count == 0 && _ordering.Incoming.Count == 0 && AreAllShelvesEmpty()
                && CheapestGood() != null;
        }

        // The computer is the way to the goods, whether or not the player can pay for some now.
        private bool TryFindGoodToOrder(GuideScreen screen, out GuideTarget target)
        {
            target = Computer;
            if (screen == GuideScreen.Shop || screen == GuideScreen.Decorating) return true;

            string goodId = CheapestGood();
            return goodId != null && TryPlaceCell(PanelTab.Goods, goodId, screen, out target);
        }

        // At the computer while the panel is closed, at the tab while the other list is in front, else at the cell.
        private static bool TryPlaceCell(PanelTab tab, string cellId, GuideScreen screen, out GuideTarget target)
        {
            target = Computer;
            if (screen == GuideScreen.Shop || screen == GuideScreen.Decorating) return true;

            bool isInFront = tab == PanelTab.Goods == (screen == GuideScreen.GoodsTab);
            if (!isInFront)
            {
                target = tab == PanelTab.Goods ? GoodsTab : DecorTab;
                return true;
            }

            target = new GuideTarget(
                tab == PanelTab.Goods ? GuideTargetKind.GoodCell : GuideTargetKind.DecorCell, cellId);
            return cellId != null;
        }

        // The box of the last call keeps the arrow until another one is clearly nearer.
        private bool TryFindBox(bool onlyForEmptyShelves, out GuideTarget target)
        {
            int nearest = NoSlot;
            float best = float.PositiveInfinity;
            float shown = float.PositiveInfinity;
            IReadOnlyList<DoorBox> boxes = _ordering.DoorBoxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                DoorBox box = boxes[i];
                if (!CanBePicked(box) || onlyForEmptyShelves && !HasEmptyShelf(box.Box.GoodId)) continue;

                float distance = Vector2.Distance(_shopkeeper.Position, _boxSpots[box.Slot]);
                if (box.Slot == _shownSlot) shown = distance;
                if (distance >= best) continue;

                best = distance;
                nearest = box.Slot;
            }

            if (float.IsPositiveInfinity(shown) || shown - best >= _tuning.Value.BoxSwitch) _shownSlot = nearest;
            target = new GuideTarget(GuideTargetKind.DoorBox, slot: Math.Max(_shownSlot, 0));
            return _shownSlot != NoSlot;
        }

        private bool CanBePicked(in DoorBox box) => box.Slot < _boxSpots.Count && !_carry.IsBoxLocked(box.Slot)
            && Deadline.IsReached(_clock.GameTime, box.LandsAt);

        // The shelf for the box that is emptied first.
        private bool TryFindShelf(out GuideTarget target)
        {
            target = default;
            return _carry.TryGetNextBox(out BoxData box) && TryFindShelfFor(box.GoodId, out target);
        }

        // The next box may have no place while a lower one does: the shelf takes that one.
        private bool TryFindShelfForAnyBox(out GuideTarget target)
        {
            for (int i = _carry.Boxes.Count - 1; i >= 0; i--)
            {
                if (TryFindShelfFor(_carry.Boxes[i].GoodId, out target)) return true;
            }

            target = default;
            return false;
        }

        private bool TryFindShelfFor(string goodId, out GuideTarget target)
        {
            ShelfInfo shelf = _shelves.FindShelfOf(goodId);
            if (shelf == null) return TryFindNearestBareShelf(out target);

            target = new GuideTarget(GuideTargetKind.Shelf, shelf.Id);
            return shelf.FreeSpace > 0;
        }

        private bool TryFindNearestBareShelf(out GuideTarget target)
        {
            ShelfInfo nearest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                ShelfInfo shelf = _shelves.All[i];
                float distance = Vector2.Distance(_shopkeeper.Position, shelf.PickSpot);
                if (!shelf.IsBare || _carry.IsHolding(shelf.GoodId) || distance >= best) continue;

                best = distance;
                nearest = shelf;
            }

            target = nearest == null ? default : new GuideTarget(GuideTargetKind.Shelf, nearest.Id);
            return nearest != null;
        }

        private bool HasEmptyShelf(string goodId)
        {
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                if (_shelves.All[i].GoodId == goodId && _shelves.All[i].OnShelf == 0) return true;
            }

            return false;
        }

        private bool AreAllShelvesEmpty()
        {
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                if (_shelves.All[i].OnShelf > 0) return false;
            }

            return true;
        }

        private bool IsAtCounter()
        {
            for (int i = 0; i < _rings.InsideSpots.Count; i++)
            {
                if (_rings.InsideSpots[i] == _counterSpotId) return true;
            }

            return false;
        }

        // Null when nothing can be ordered. The first of the list wins a tie.
        private string CheapestGood()
        {
            GoodDef best = null;
            IReadOnlyList<GoodDef> goods = _catalog.GoodsOnSale;
            for (int i = 0; i < goods.Count; i++)
            {
                if ((best == null || goods[i].BoxCost < best.BoxCost)
                    && _ordering.CanOrder(goods[i].Id) == OrderResult.Ok) best = goods[i];
            }

            return best?.Id;
        }

        private string CheapestDecor()
        {
            DecorDef best = null;
            IReadOnlyList<DecorDef> decors = _catalog.DecorOnSale;
            for (int i = 0; i < decors.Count; i++)
            {
                if ((best == null || decors[i].BuyPrice < best.BuyPrice)
                    && _shop.CanBuy(decors[i].Id) == DecorBuyResult.Ok) best = decors[i];
            }

            return best?.Id;
        }
    }
}
