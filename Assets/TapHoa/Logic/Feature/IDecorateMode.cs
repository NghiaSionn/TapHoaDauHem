using System;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Feature
{
    /// <summary>The piece that follows the finger.</summary>
    public readonly struct DragPreview
    {
        /// <summary>The item. Null when nothing is dragged.</summary>
        public readonly string DecorId;

        /// <summary>The piece, 0 when it comes from the tray.</summary>
        public readonly int PlacedId;

        /// <summary>Its near left cell. Only means something while <see cref="IsVisible"/>.</summary>
        public readonly Cell Origin;

        /// <summary>How it is turned.</summary>
        public readonly Facing Facing;

        /// <summary>False over the tray, over a button and outside the shop.</summary>
        public readonly bool IsVisible;

        /// <summary>True when it may be put there.</summary>
        public readonly bool IsValid;

        /// <summary>True while the finger is over the tray.</summary>
        public readonly bool IsOverTray;

        /// <summary>True while the finger is over the junk collector, who buys the piece.</summary>
        public readonly bool IsOverSell;

        internal DragPreview(
            string decorId, int placedId, Cell origin, Facing facing, bool isVisible, bool isValid, bool isOverTray,
            bool isOverSell = false)
        {
            IsOverSell = isOverSell;
            DecorId = decorId;
            PlacedId = placedId;
            Origin = origin;
            Facing = facing;
            IsVisible = isVisible;
            IsValid = isValid;
            IsOverTray = isOverTray;
        }

        /// <summary>True while a piece is dragged.</summary>
        public bool IsDragging => DecorId != null;
    }

    /// <summary>A piece was put down.</summary>
    public readonly struct DecorDroppedInfo
    {
        /// <summary>The item.</summary>
        public readonly string DecorId;

        /// <summary>The piece.</summary>
        public readonly int PlacedId;

        /// <summary>False when it stood in the shop before.</summary>
        public readonly bool FromTray;

        internal DecorDroppedInfo(string decorId, int placedId, bool fromTray)
        {
            DecorId = decorId;
            PlacedId = placedId;
            FromTray = fromTray;
        }
    }

    /// <summary>A piece was dropped where it cannot be. It is back where it came from.</summary>
    public readonly struct DropRejectedInfo
    {
        /// <summary>The item.</summary>
        public readonly string DecorId;

        /// <summary>The piece, 0 when it came from the tray.</summary>
        public readonly int PlacedId;

        internal DropRejectedInfo(string decorId, int placedId)
        {
            DecorId = decorId;
            PlacedId = placedId;
        }
    }

    /// <summary>A piece from the tray was sold.</summary>
    public readonly struct DecorSoldInfo
    {
        /// <summary>The item.</summary>
        public readonly string DecorId;

        /// <summary>What it brought, in thousands of đồng.</summary>
        public readonly int Amount;

        internal DecorSoldInfo(string decorId, int amount)
        {
            DecorId = decorId;
            Amount = amount;
        }
    }

    /// <summary>The player asked to turn a piece.</summary>
    public readonly struct RotateInfo
    {
        /// <summary>The item.</summary>
        public readonly string DecorId;

        /// <summary>The piece.</summary>
        public readonly int PlacedId;

        /// <summary>True when there was no room and it stays as it was.</summary>
        public readonly bool IsRejected;

        internal RotateInfo(string decorId, int placedId, bool isRejected)
        {
            DecorId = decorId;
            PlacedId = placedId;
            IsRejected = isRejected;
        }
    }

    /// <summary>
    /// The mode in which the player puts decor in its place. Rules: design/gdd/decorate-mode.md; ADR-0006, section 4.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// commands.Run(() => mode.TryEnter()); // the button of the HUD
    /// DragPreview ghost = mode.Preview;    // every frame, for the picture
    /// </code></example>
    public interface IDecorateMode
    {
        /// <summary>True from entering to leaving.</summary>
        bool IsActive { get; }

        /// <summary>Starts. Returns false while the game loads and when it is already on.</summary>
        bool TryEnter();

        /// <summary>Saves and ends. Does nothing when it is off.</summary>
        void Exit();

        /// <summary>Puts a dragged piece back at once, without an event.</summary>
        void CancelDrag();

        /// <summary>Turns the selected piece. Does nothing without one, during a drag, and when it cannot turn.</summary>
        void RotateSelected();

        /// <summary>Puts the selected piece in the tray. Does nothing without one and during a drag.</summary>
        void StowSelected();

        /// <summary>The piece that follows the finger.</summary>
        DragPreview Preview { get; }

        /// <summary>
        /// What the piece that follows the finger brings at the junk collector, in thousands of đồng. 0 when it does not
        /// come from the tray or cannot be sold.
        /// </summary>
        int SellPrice { get; }

        /// <summary>The selected piece, 0 for none.</summary>
        int SelectedId { get; }

        /// <summary>How far the tray is scrolled to the left, in dp.</summary>
        float TrayScroll { get; }

        /// <summary>Raised with the item when a drag starts.</summary>
        event Action<string> ItemLifted;

        /// <summary>Raised after a piece was put down.</summary>
        event Action<DecorDroppedInfo> DecorDropped;

        /// <summary>Raised after a drop that changed nothing.</summary>
        event Action<DropRejectedInfo> DropRejected;

        /// <summary>Raised after the player turned a piece, or tried to.</summary>
        event Action<RotateInfo> Rotated;

        /// <summary>Raised with the item after a piece went into the tray.</summary>
        event Action<string> DecorPutAway;

        /// <summary>Raised after a piece from the tray was sold.</summary>
        event Action<DecorSoldInfo> DecorSold;
    }
}
