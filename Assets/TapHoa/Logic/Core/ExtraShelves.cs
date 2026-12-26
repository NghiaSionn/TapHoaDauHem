using System;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The shelves the player bought and put somewhere: design/gdd/extra-shelves.md. Each one is a piece of decor in the
    /// layout. While the game loads it takes one of the empty places of <see cref="Shelves"/> and keeps it, also when the
    /// player moves it. A change made later counts from the next load on: see <see cref="IsStale"/>.
    /// </summary>
    /// <example><code>
    /// var extras = new ExtraShelves(layout, catalog, slotCount: 3);
    /// var shelves = new Shelves(defs, catalog, clock, saves, tuning, shared, json, log, size, extras);
    /// </code></example>
    public sealed class ExtraShelves
    {
        /// <summary>From the middle of the shelf to the middle of who takes goods from it. Metres.</summary>
        public const float SpotDistance = 1f;

        private readonly IShopLayoutRead _layout;
        private readonly IItemCatalog _catalog;
        private readonly Slot[] _slots;

        /// <summary>Creates it for the empty places that the scene has.</summary>
        /// <example><code>var extras = new ExtraShelves(layout, catalog, _extraShelfViews.Length);</code></example>
        public ExtraShelves(IShopLayoutRead layout, IItemCatalog catalog, int slotCount)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (slotCount < 0) throw new ArgumentOutOfRangeException(nameof(slotCount));

            _slots = new Slot[slotCount];
        }

        /// <summary>How many the shop can have.</summary>
        /// <example><code>if (extras.OwnedCount >= extras.SlotCount) return DecorBuyResult.TooManyOwned;</code></example>
        public int SlotCount => _slots.Length;

        /// <summary>How many sell goods now.</summary>
        /// <example><code>float guests = 1f + 0.05f * extras.WorkingCount;</code></example>
        public int WorkingCount { get; private set; }

        /// <summary>Whether a shelf stands somewhere else than when the file was written.</summary>
        /// <example><code>if (extras.HasMoved) OpenTheCover();</code></example>
        public bool HasMoved { get; private set; }

        /// <summary>How many the player has, also those in the tray.</summary>
        /// <example><code>int needed = size.ShelfCount + extras.OwnedCount;</code></example>
        public int OwnedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _layout.Placed.Count; i++)
                {
                    if (IsShelf(_layout.Placed[i].DecorId)) count++;
                }

                for (int i = 0; i < _layout.Tray.Count; i++)
                {
                    if (IsShelf(_layout.Tray[i].DecorId)) count++;
                }

                return count;
            }
        }

        /// <summary>Whether the player moved, placed or put away a shelf since the game loaded.</summary>
        /// <example><code>if (extras.IsStale) BuildAgain();</code></example>
        public bool IsStale
        {
            get
            {
                int found = 0;
                for (int i = 0; i < _layout.Placed.Count; i++)
                {
                    PlacedDecor piece = _layout.Placed[i];
                    if (!IsShelf(piece.DecorId)) continue;

                    int slot = SlotOf(piece.Id);
                    if (slot < 0 || _slots[slot].X != piece.Origin.X || _slots[slot].Z != piece.Origin.Z) return true;

                    found++;
                }

                return found != WorkingCount;
            }
        }

        /// <summary>Whether that decor is a shelf.</summary>
        /// <example><code>bool isHidden = extras.IsShelf(piece.DecorId) &amp;&amp; !isDecorating;</code></example>
        public bool IsShelf(string decorId) => _catalog.TryGetDecor(decorId, out DecorDef decor) && decor.IsShelf;

        /// <summary>The middle of the shelf in that place. False when the place is empty.</summary>
        /// <example><code>view.gameObject.SetActive(extras.TryGetCenter(i, out Vector2 center));</code></example>
        public bool TryGetCenter(int slot, out Vector2 center)
        {
            center = _slots[slot].Center;
            return _slots[slot].PieceId != 0;
        }

        // Who had a place keeps it. A new shelf takes the place of one that is gone, with its goods, before an empty one.
        internal void Load(ShelfPlaceSaveData[] saved, Func<int, string> idOf)
        {
            Array.Clear(_slots, 0, _slots.Length);
            WorkingCount = 0;
            HasMoved = false;
            var had = new bool[_slots.Length];
            for (int i = 0; i < _slots.Length; i++)
            {
                string id = idOf(i);
                ShelfPlaceSaveData old = Array.Find(saved, place => place != null && place.shelf == id);
                if (old == null || old.piece == 0) continue;

                had[i] = true;
                if (!TryFindPiece(old.piece, out PlacedDecor piece) || SlotOf(piece.Id) >= 0)
                {
                    HasMoved = true;
                    continue;
                }

                Fill(i, piece);
                HasMoved |= piece.Origin.X != old.x || piece.Origin.Z != old.z;
            }

            for (int i = 0; i < _layout.Placed.Count; i++)
            {
                PlacedDecor piece = _layout.Placed[i];
                if (!IsShelf(piece.DecorId) || SlotOf(piece.Id) >= 0) continue;

                int slot = FindEmpty(had, true);
                if (slot < 0) slot = FindEmpty(had, false);
                if (slot < 0) return;

                Fill(slot, piece);
                HasMoved = true;
            }
        }

        internal ShelfPlaceSaveData[] Write(Func<int, string> idOf)
        {
            var places = new ShelfPlaceSaveData[WorkingCount];
            int count = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].PieceId == 0) continue;

                places[count++] = new ShelfPlaceSaveData
                {
                    shelf = idOf(i), piece = _slots[i].PieceId, x = _slots[i].X, z = _slots[i].Z,
                };
            }

            return places;
        }

        private void Fill(int slot, in PlacedDecor piece)
        {
            _catalog.TryGetDecor(piece.DecorId, out DecorDef decor);
            _slots[slot] = new Slot
            {
                PieceId = piece.Id, X = piece.Origin.X, Z = piece.Origin.Z,
                Center = DecorFootprint.Center(_layout, decor, piece.Origin, piece.Facing),
            };
            WorkingCount++;
        }

        private int FindEmpty(bool[] had, bool wanted)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].PieceId == 0 && had[i] == wanted) return i;
            }

            return -1;
        }

        private bool TryFindPiece(int pieceId, out PlacedDecor piece)
        {
            for (int i = 0; i < _layout.Placed.Count; i++)
            {
                piece = _layout.Placed[i];
                if (piece.Id == pieceId && IsShelf(piece.DecorId)) return true;
            }

            piece = default;
            return false;
        }

        private int SlotOf(int pieceId)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].PieceId == pieceId) return i;
            }

            return -1;
        }

        private struct Slot
        {
            // 0 for an empty place.
            public int PieceId;
            public int X;
            public int Z;
            public Vector2 Center;
        }
    }
}
