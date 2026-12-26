using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>The one who fills the shelves, for the eyes. Rules: design/gdd/helpers.md. Main thread only.</summary>
    /// <example><code>if (stocker.HasBox) Draw(stocker.Box, stocker.Position);</code></example>
    public interface IStockHelper
    {
        /// <summary>Where the feet are, in metres on the floor.</summary>
        Vector2 Position { get; }

        /// <summary>Where the face looks. 0 is +z, and it grows clockwise as seen from above.</summary>
        float FacingDegrees { get; }

        /// <summary>Whether there is a box in the hands.</summary>
        bool HasBox { get; }

        /// <summary>The box in the hands. Only when there is one.</summary>
        BoxData Box { get; }

        /// <summary>Raised when a unit leaves the box for a shelf.</summary>
        event Action<ItemFlewInfo> UnitFlew;
    }

    /// <summary>
    /// Somebody of the alley who takes the boxes at the door and fills the shelves, slower than the shopkeeper. A box
    /// is left alone for a moment, so the player may take it first. This class owns every unit in the hands. Rules:
    /// design/gdd/helpers.md; ADR-0009, sections 4 and 7. Main thread only. A frame allocates nothing.
    /// </summary>
    /// <example><code>
    /// var stocker = new StockHelper(ordering, ordering, carry, shelves, pathfinder, decorSession, clock, saves, catalog,
    ///     boxSpots, home, tuning, carryTuning, json, log);
    /// stocker.LetHelp(helpers);
    /// stocker.Tick(); // each frame, after the hands of the shopkeeper
    /// </code></example>
    public sealed class StockHelper : IStockHelper, IStockSource, ILaterSaveSection
    {
        private const int Version = 1;

        // A shelf calls for help when at least this part of it is free.
        private const int FreeShare = 2;

        // Beside the middle of the shelf, where the shopkeeper stands. Metres.
        private const float BesideTheMiddle = 0.4f;

        private readonly IOrdering _ordering;
        private readonly IDoorBoxLoad _doorLoad;
        private readonly ICarryStack _carry;
        private readonly IShelves _shelves;
        private readonly IPathfinder _pathfinder;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly IReadOnlyList<Vector2> _boxSpots;
        private readonly Vector2 _home;
        private readonly ITuned<HelperTuning> _tuning;
        private readonly ITuned<CarryTuning> _carryTuning;
        private readonly StockedGoods _stockedGoods;
        private readonly IJson _json;
        private readonly FloorWay _way = new FloorWay();

        private IHelpers _helpers;
        private Job _job;
        private Vector2 _position;
        private int _slot;
        private ShelfInfo _shelf;
        private double _nextUnitAt;

        /// <summary>Makes empty hands at the place where the helper waits for work.</summary>
        /// <param name="boxSpots">Where the boxes stand at the door, in metres on the floor, slot 0 first.</param>
        /// <param name="home">Where the helper waits, in metres on the floor.</param>
        public StockHelper(
            IOrdering ordering, IDoorBoxLoad doorLoad, ICarryStack carry, IShelves shelves, IPathfinder pathfinder,
            IDecorSession decor, IGameClock clock, ISaveService saves, IItemCatalog catalog,
            IReadOnlyList<Vector2> boxSpots, Vector2 home, ITuned<HelperTuning> tuning,
            ITuned<CarryTuning> carryTuning, IJson json, ILog log)
        {
            _ordering = ordering ?? throw new ArgumentNullException(nameof(ordering));
            _doorLoad = doorLoad ?? throw new ArgumentNullException(nameof(doorLoad));
            _carry = carry ?? throw new ArgumentNullException(nameof(carry));
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _boxSpots = boxSpots ?? throw new ArgumentNullException(nameof(boxSpots));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _carryTuning = carryTuning ?? throw new ArgumentNullException(nameof(carryTuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            if (decor == null) throw new ArgumentNullException(nameof(decor));

            _stockedGoods = new StockedGoods(catalog, nameof(StockHelper), log);
            _position = _home = home;
            decor.Exited += FindTheWayAgain;
        }

        private enum Job : byte
        {
            Resting,
            ToDoor,
            ToShelf,
            Filling,
            BringingBack,
        }

        /// <inheritdoc/>
        public event Action<ItemFlewInfo> UnitFlew;

        /// <inheritdoc/>
        public Vector2 Position => _position;

        /// <inheritdoc/>
        public float FacingDegrees { get; private set; }

        /// <inheritdoc/>
        public bool HasBox { get; private set; }

        /// <inheritdoc/>
        public BoxData Box { get; private set; }

        /// <inheritdoc/>
        public string Key => "stocker";

        /// <summary>After the door, which takes a box that nobody can hold.</summary>
        public int LoadOrder => 99;

        /// <summary>False: goods from one file and money from another could double them.</summary>
        public bool CanRestoreFromBackup => false;

        private bool IsStaffed => _helpers?.At(HelperRole.Shelves) != null;

        /// <summary>From now on somebody works when the helpers say so.</summary>
        /// <example><code>stocker.LetHelp(helpers);</code></example>
        public void LetHelp(IHelpers helpers) => _helpers = helpers ?? throw new ArgumentNullException(nameof(helpers));

        /// <inheritdoc/>
        public void AddStockTo(StockCount total)
        {
            if (HasBox) total.Add(Box.GoodId, Box.Count);
        }

        /// <summary>Walks, takes a box or puts a unit on a shelf. Call it once per frame.</summary>
        /// <example><code>stocker.Tick();</code></example>
        public void Tick()
        {
            if (!_saves.IsLoaded || _clock.IsPaused) return;

            if (!IsStaffed)
            {
                GoAway();
                return;
            }

            switch (_job)
            {
                case Job.Resting: Rest(); break;
                case Job.ToDoor: GoToTheDoor(); break;
                case Job.ToShelf: GoToTheShelf(); break;
                case Job.Filling: Fill(); break;
                default: BringBack(); break;
            }
        }

        /// <inheritdoc/>
        public string Capture()
        {
            var data = new CarrySaveData { v = Version, boxes = new BoxSaveData[HasBox ? 1 : 0] };
            if (HasBox)
            {
                data.boxes[0] = new BoxSaveData();
                data.boxes[0].Copy(Box);
            }

            return _json.Write(data);
        }

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out CarrySaveData data) || data.v != Version || data.boxes == null) return false;

            SetNewGame();
            foreach (BoxSaveData saved in data.boxes)
            {
                if (!_stockedGoods.TryRead(saved, report, out BoxData box)) continue;

                if (!HasBox) Hold(box);
                else if (!_doorLoad.TryPlaceLoaded(box)) StockedGoods.Refund(box, report);
            }

            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            HasBox = false;
            Box = default;
            _job = Job.Resting;
            _position = _home;
            _way.Clear();
        }

        /// <inheritdoc/>
        public void SetDamaged() => SetNewGame();

        // Nobody works any more. The goods go back to the door, as soon as there is a place.
        private void GoAway()
        {
            if (HasBox && !_ordering.TryReturnBox(Box, out _)) return;

            SetNewGame();
        }

        private void Rest()
        {
            if (HasBox) ChooseShelf();
            else if (TryFindBox(out _slot)) Go(Job.ToDoor, _boxSpots[_slot]);
            else if (Walk()) FacingDegrees = 180f;
        }

        private void GoToTheDoor()
        {
            // Somebody else may have been faster.
            if (!IsWanted(_slot))
            {
                GoHome();
                return;
            }

            if (!Walk() || !_ordering.TryTakeBox(_slot, out BoxData box)) return;

            Hold(box);
            ChooseShelf();
        }

        private void GoToTheShelf()
        {
            if (_shelf.GoodId != Box.GoodId) ChooseShelf();
            else if (Walk())
            {
                FacingDegrees = _shelf.PickFacingDegrees;
                _job = Job.Filling;
                _nextUnitAt = _clock.GameTime + UnitTime;
            }
        }

        private void Fill()
        {
            if (_shelf.GoodId != Box.GoodId || _shelf.FreeSpace <= 0)
            {
                ChooseShelf();
                return;
            }

            if (!Deadline.IsReached(_clock.GameTime, _nextUnitAt)) return;

            _nextUnitAt += UnitTime;
            string goodId = Box.GoodId;
            if (!_shelves.TryStock(_shelf.Id, goodId, Box.UnitCost, out int slot)) return;

            _helpers.AddWork(HelperRole.Shelves);

            Box = new BoxData(goodId, Box.Count - 1, Box.UnitCost, opened: true);
            HasBox = Box.Count > 0;
            UnitFlew?.Invoke(new ItemFlewInfo(goodId, _shelf.Id, slot, 0));
            if (!HasBox) GoHome();
        }

        private void BringBack()
        {
            ShelfInfo shelf = _shelves.FindShelfOf(Box.GoodId);
            if (shelf != null && NeedsHelp(shelf)) ChooseShelf();
            else if (Walk() && _ordering.TryReturnBox(Box, out _))
            {
                HasBox = false;
                GoHome();
            }
        }

        private void ChooseShelf()
        {
            _shelf = _shelves.FindShelfOf(Box.GoodId);
            if (_shelf == null || _shelf.FreeSpace <= 0)
            {
                Go(Job.BringingBack, _boxSpots.Count > 0 ? _boxSpots[0] : _home);
                return;
            }

            Vector2 side = FloorMath.Rotate(new Vector2(0f, BesideTheMiddle), _shelf.PickFacingDegrees + 90f);
            Go(Job.ToShelf, _shelf.StockSpot + side);
        }

        // The barest shelf first. No foreach: over an interface it allocates.
        private bool TryFindBox(out int slot)
        {
            slot = -1;
            int fewest = int.MaxValue;
            IReadOnlyList<DoorBox> boxes = _ordering.DoorBoxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (!IsWanted(boxes[i]) || !Deadline.IsReached(_clock.GameTime, boxes[i].LandsAt + _tuning.Value.WaitTime))
                {
                    continue;
                }

                int onShelf = _shelves.FindShelfOf(boxes[i].Box.GoodId).OnShelf;
                if (onShelf >= fewest) continue;

                fewest = onShelf;
                slot = boxes[i].Slot;
            }

            return slot >= 0;
        }

        private bool IsWanted(int slot)
        {
            IReadOnlyList<DoorBox> boxes = _ordering.DoorBoxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (boxes[i].Slot == slot) return IsWanted(boxes[i]);
            }

            return false;
        }

        // Not when the shopkeeper is on the way with the same goods.
        private bool IsWanted(in DoorBox box)
        {
            if (box.Slot >= _boxSpots.Count || _carry.IsBoxLocked(box.Slot) || _carry.IsHolding(box.Box.GoodId)) return false;

            ShelfInfo shelf = _shelves.FindShelfOf(box.Box.GoodId);
            return shelf != null && NeedsHelp(shelf);
        }

        private static bool NeedsHelp(ShelfInfo shelf) => shelf.FreeSpace * FreeShare >= shelf.Capacity;

        private float UnitTime => _carryTuning.Value.StockInterval / (_tuning.Value.Speed * Pace);

        private float Pace => _helpers == null ? 1f : _helpers.PaceOf(HelperRole.Shelves);

        private void Hold(BoxData box)
        {
            HasBox = true;
            Box = box;
        }

        private void GoHome() => Go(Job.Resting, _home);

        private void Go(Job job, Vector2 goal)
        {
            _job = job;
            _way.Find(_position, goal, _pathfinder);
        }

        private bool Walk()
        {
            Vector2 start = _position;
            bool isThere = _way.Walk(ref _position, _tuning.Value.WalkSpeed * Pace * _clock.GameDelta);
            Vector2 step = _position - start;
            if (step != Vector2.Zero) FacingDegrees = FloorMath.ToDegrees(step);
            return isThere;
        }

        private void FindTheWayAgain() => _way.Find(_position, _job == Job.Resting ? _home : _way.Goal, _pathfinder);
    }
}
