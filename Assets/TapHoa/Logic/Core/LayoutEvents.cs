using System.Collections.Generic;

namespace TapHoa.Logic.Core
{
    /// <summary>A piece of decor was put on the floor.</summary>
    /// <example><code>private void OnDecorPlaced(DecorPlacedInfo info) => Spawn(info.Id, info.DecorId);</code></example>
    public readonly struct DecorPlacedInfo
    {
        /// <summary>The new number of the piece.</summary>
        public readonly int Id;

        /// <summary>The item's ID in the catalog.</summary>
        public readonly string DecorId;

        /// <summary>The near left cell.</summary>
        public readonly Cell Origin;

        /// <summary>How the piece is turned.</summary>
        public readonly Facing Facing;

        /// <summary>True when it came out of the tray.</summary>
        public readonly bool FromTray;

        internal DecorPlacedInfo(PlacedDecor piece, bool fromTray)
        {
            Id = piece.Id;
            DecorId = piece.DecorId;
            Origin = piece.Origin;
            Facing = piece.Facing;
            FromTray = fromTray;
        }
    }

    /// <summary>A piece of decor was moved or turned.</summary>
    /// <example><code>private void OnDecorMoved(DecorMovedInfo info) => Slide(info.Id, info.NewOrigin);</code></example>
    public readonly struct DecorMovedInfo
    {
        /// <summary>The number of the piece.</summary>
        public readonly int Id;

        /// <summary>The near left cell before.</summary>
        public readonly Cell OldOrigin;

        /// <summary>The near left cell now.</summary>
        public readonly Cell NewOrigin;

        /// <summary>How the piece was turned before.</summary>
        public readonly Facing OldFacing;

        /// <summary>How the piece is turned now.</summary>
        public readonly Facing NewFacing;

        internal DecorMovedInfo(PlacedDecor before, PlacedDecor after)
        {
            Id = after.Id;
            OldOrigin = before.Origin;
            NewOrigin = after.Origin;
            OldFacing = before.Facing;
            NewFacing = after.Facing;
        }
    }

    /// <summary>A piece of decor went from the floor to the tray.</summary>
    /// <example><code>private void OnDecorStowed(DecorStowedInfo info) => Remove(info.Id);</code></example>
    public readonly struct DecorStowedInfo
    {
        /// <summary>The number the piece had.</summary>
        public readonly int Id;

        /// <summary>The item's ID in the catalog.</summary>
        public readonly string DecorId;

        internal DecorStowedInfo(PlacedDecor piece)
        {
            Id = piece.Id;
            DecorId = piece.DecorId;
        }
    }

    /// <summary>The shop got another map. Nothing raises this in the MVP.</summary>
    /// <example><code>private void OnMapChanged(MapChangedInfo info) => RebuildGrid();</code></example>
    public readonly struct MapChangedInfo
    {
        /// <summary>The ID of the new map.</summary>
        public readonly string MapId;

        /// <summary>The pieces that lost their place and went to the tray.</summary>
        public readonly IReadOnlyList<DecorStowedInfo> Stowed;

        /// <summary>Items in the tray now.</summary>
        public readonly int TrayCount;

        /// <summary>Creates the data of the event.</summary>
        public MapChangedInfo(string mapId, IReadOnlyList<DecorStowedInfo> stowed, int trayCount)
        {
            MapId = mapId;
            Stowed = stowed;
            TrayCount = trayCount;
        }
    }
}
