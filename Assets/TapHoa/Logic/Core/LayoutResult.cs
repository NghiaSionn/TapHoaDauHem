namespace TapHoa.Logic.Core
{
    /// <summary>Why the shop layout refused a change. Rules: ADR-0005, section 2.</summary>
    public enum LayoutFail : byte
    {
        /// <summary>It was not refused.</summary>
        None,

        /// <summary>A cell of the piece is off the grid.</summary>
        OutsideGrid,

        /// <summary>The piece may not stand on one of the cells.</summary>
        WrongCellKind,

        /// <summary>Another piece of the same layer is in the way.</summary>
        Occupied,

        /// <summary>No placed piece has this number, or no item of the catalog has this ID.</summary>
        UnknownId,

        /// <summary>The tray has no item at this index.</summary>
        BadTrayIndex,

        /// <summary>The player owns the most decor allowed.</summary>
        TooManyOwned,

        /// <summary>The layout has no save data yet.</summary>
        NotLoaded,

        /// <summary>Nobody could get to a shelf, the counter, the computer or the delivery place any more.</summary>
        ClosesWay,
    }

    /// <summary>What came of one change to the shop layout. A refused change did nothing at all. Immutable.</summary>
    /// <example><code>
    /// LayoutResult result = layout.PlaceFromTray(0, cell, Facing.Deg0);
    /// if (!result.Ok) ShakePiece(result.Fail);
    /// </code></example>
    public readonly struct LayoutResult
    {
        /// <summary>The reason, or <see cref="LayoutFail.None"/>.</summary>
        public readonly LayoutFail Fail;

        /// <summary>Number of the piece that was placed, moved or put away. 0 when refused or for the tray.</summary>
        public readonly int PlacedId;

        internal LayoutResult(LayoutFail fail, int placedId)
        {
            Fail = fail;
            PlacedId = placedId;
        }

        /// <summary>True when the change was made.</summary>
        public bool Ok => Fail == LayoutFail.None;
    }
}
