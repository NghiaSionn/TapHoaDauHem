using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The shop grid and the decor on it, to read. Do not keep a copy of what <see cref="KindAt"/> gives without
    /// listening to <see cref="MapChanged"/>. Go through the lists by index: <c>foreach</c> allocates.
    /// Loading raises no event. Before the game is loaded the grid has no cell. Rules: ADR-0005. Main thread only.
    /// </summary>
    /// <example><code>bool canWalk = layout.KindAt(layout.WorldToCell(position)).IsWalkable();</code></example>
    public interface IShopLayoutRead
    {
        /// <summary>Cells from left to right. 0 before loading.</summary>
        int Width { get; }

        /// <summary>Cells from near to far. 0 before loading.</summary>
        int Depth { get; }

        /// <summary>Decor on the floor, by rising number.</summary>
        IReadOnlyList<PlacedDecor> Placed { get; }

        /// <summary>Decor that was bought and not placed, oldest first.</summary>
        IReadOnlyList<TrayItem> Tray { get; }

        /// <summary>The fixed points of the map. Throws before loading.</summary>
        ShopAnchors Anchors { get; }

        /// <summary>Raised after a piece was put on the floor.</summary>
        event Action<DecorPlacedInfo> DecorPlaced;

        /// <summary>Raised after a piece was moved or turned.</summary>
        event Action<DecorMovedInfo> DecorMoved;

        /// <summary>Raised after a piece went to the tray.</summary>
        event Action<DecorStowedInfo> DecorStowed;

        /// <summary>Raised with the number of items in the tray. Comes after the event about the piece.</summary>
        event Action<int> TrayChanged;

        /// <summary>For a later version, when the shop grows. Nothing raises it yet.</summary>
        event Action<MapChangedInfo> MapChanged;

        /// <summary>Returns the kind of a cell now, <see cref="CellKind.Outside"/> for one off the grid.</summary>
        CellKind KindAt(Cell cell);

        /// <summary>True when a piece of the standing layer is on the cell. False off the grid.</summary>
        bool HasStandingDecor(Cell cell);

        /// <summary>
        /// Whether a person can stand on this cell: it is walkable, no solid decor is on it, and there is a way to it from
        /// the alley. False before the game is loaded.
        /// </summary>
        /// <example><code>if (layout.IsOpen(layout.WorldToCell(place))) WalkTo(place);</code></example>
        bool IsOpen(Cell cell);

        /// <summary>
        /// Returns the number of the piece of this layer that covers the cell, 0 when there is none or the cell is
        /// off the grid.
        /// </summary>
        /// <example><code>int touched = layout.PlacedIdAt(cell, DecorLayer.Standing);</code></example>
        int PlacedIdAt(Cell cell, DecorLayer layer);

        /// <summary>
        /// True when the piece may be put there. Allocates nothing, so it may be called every frame.
        /// </summary>
        /// <param name="decorId">The item's ID in the catalog.</param>
        /// <param name="origin">The near left cell of the piece as it is turned.</param>
        /// <param name="facing">How the piece is turned.</param>
        /// <param name="ignorePlacedId">The piece that is being moved, so it is not in its own way. 0 for none.</param>
        /// <example><code>bool isGreen = layout.IsValid(piece.DecorId, cell, piece.Facing, piece.Id);</code></example>
        bool IsValid(string decorId, Cell origin, Facing facing, int ignorePlacedId = 0);

        /// <summary>Returns the cell of a floor point, which may be off the grid. Throws before loading.</summary>
        Cell WorldToCell(Vector2 floor);

        /// <summary>Returns the middle of a cell in metres. Throws before loading.</summary>
        Vector2 CellCenter(Cell cell);

        /// <summary>Returns how many of this item the player owns, placed and in the tray together.</summary>
        int OwnedCount(string decorId);
    }

    /// <summary>
    /// Changes decor on the floor. Only the decorate mode gets it. A refused call does nothing and raises no event.
    /// Rules: design/gdd/shop-layout.md, core rule 7. Main thread only.
    /// </summary>
    /// <example><code>if (!layout.Move(piece.Id, cell, piece.Facing).Ok) SlideBack();</code></example>
    public interface IShopLayoutEdit
    {
        /// <summary>Takes the item at an index of the tray and puts it on the floor.</summary>
        LayoutResult PlaceFromTray(int trayIndex, Cell origin, Facing facing);

        /// <summary>Moves a piece, and turns it when the facing differs.</summary>
        LayoutResult Move(int placedId, Cell origin, Facing facing);

        /// <summary>Turns a piece 90 degrees clockwise. The near left cell stays the same.</summary>
        LayoutResult Rotate(int placedId);

        /// <summary>Takes a piece off the floor and puts it at the end of the tray.</summary>
        LayoutResult Stow(int placedId);

        /// <summary>
        /// Takes an item out of the tray for good. The caller pays for it. Refused with
        /// <see cref="LayoutFail.BadTrayIndex"/> when there is none.
        /// </summary>
        /// <param name="trayIndex">Its index in <see cref="IShopLayoutRead.Tray"/>.</param>
        LayoutResult RemoveFromTray(int trayIndex);
    }

    /// <summary>Takes decor that was just bought. Only the decor shop gets it. Main thread only.</summary>
    public interface IDecorTrayInbox
    {
        /// <summary>
        /// Puts an item at the end of the tray. Refused when the player owns the most decor allowed.
        /// </summary>
        /// <param name="decorId">The item's ID in the catalog.</param>
        /// <param name="pricePaid">In thousands of dong, 0 or more.</param>
        /// <example><code>LayoutResult result = inbox.AddToTray("decor_rug", 70);</code></example>
        LayoutResult AddToTray(string decorId, int pricePaid);
    }

    /// <summary>Counts the hearts of new decor. Only the customers get it. Main thread only.</summary>
    public interface IDecorHearts
    {
        /// <summary>Takes one heart off a piece, never below 0. Raises no event.</summary>
        /// <example><code>hearts.SpendHeart(piece.Id);</code></example>
        void SpendHeart(int placedId);
    }
}
