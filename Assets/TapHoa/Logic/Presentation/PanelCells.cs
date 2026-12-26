using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>Why a tap on a cell bought nothing.</summary>
    public enum PanelRejectReason : byte
    {
        /// <summary>It is no longer sold.</summary>
        Discontinued,

        /// <summary>No place for another box.</summary>
        DoorFull,

        /// <summary>The balance is too low.</summary>
        NotEnoughMoney,

        /// <summary>The player owns the most decor allowed.</summary>
        TooManyOwned,

        /// <summary>The player could not buy goods any more.</summary>
        WouldStrand,

        /// <summary>A bug. The money is back.</summary>
        Failed,

        /// <summary>More packs must be open before the shop can grow.</summary>
        PacksMissing,

        /// <summary>The level of the shop is too low for this pack.</summary>
        LevelTooLow,

        /// <summary>Another shelf would have nothing to sell.</summary>
        NoGoodsLeft,
    }

    /// <summary>One cell of the panel.</summary>
    public readonly struct PanelCellInfo
    {
        /// <summary>The list it is in.</summary>
        public readonly PanelTab Tab;

        /// <summary>The goods or the decor.</summary>
        public readonly string Id;

        internal PanelCellInfo(PanelTab tab, string id)
        {
            Tab = tab;
            Id = id;
        }
    }

    /// <summary>A tap that bought nothing.</summary>
    public readonly struct PanelRejectInfo
    {
        /// <summary>The cell.</summary>
        public readonly PanelCellInfo Cell;

        /// <summary>Why.</summary>
        public readonly PanelRejectReason Reason;

        internal PanelRejectInfo(PanelCellInfo cell, PanelRejectReason reason)
        {
            Cell = cell;
            Reason = reason;
        }
    }

    /// <summary>What a cell of goods shows.</summary>
    public readonly struct GoodCell
    {
        /// <summary>The goods.</summary>
        public readonly GoodDef Good;

        /// <summary>Ok when a tap orders a box.</summary>
        public readonly OrderResult Result;

        /// <summary>False when no shelf sells these goods now. They can still be ordered.</summary>
        public readonly bool HasShelf;

        internal GoodCell(GoodDef good, OrderResult result, bool hasShelf)
        {
            Good = good;
            Result = result;
            HasShelf = hasShelf;
        }
    }

    /// <summary>What a cell of a closed pack shows. It stands after the goods.</summary>
    public readonly struct PackCell
    {
        /// <summary>The pack.</summary>
        public readonly PackDef Pack;

        /// <summary>Whether it can be opened now.</summary>
        public readonly PackResult Result;

        /// <summary>The part of the price that the player has, 0 to 1.</summary>
        public readonly float AffordBar;

        internal PackCell(PackDef pack, PackResult result, float affordBar)
        {
            Pack = pack;
            Result = result;
            AffordBar = affordBar;
        }
    }

    /// <summary>What the cell of the bigger shop shows. It is the last one among the goods.</summary>
    public readonly struct TierCell
    {
        /// <summary>Coins.</summary>
        public readonly int Price;

        /// <summary>Whether it can be bought now.</summary>
        public readonly TierResult Result;

        /// <summary>The part of the price that the player has, 0 to 1.</summary>
        public readonly float AffordBar;

        /// <summary>Packs that are open, but never more than are needed.</summary>
        public readonly int PacksOpen;

        internal TierCell(int price, TierResult result, float affordBar, int packsOpen)
        {
            Price = price;
            Result = result;
            AffordBar = affordBar;
            PacksOpen = packsOpen;
        }
    }

    /// <summary>What a cell of decor shows.</summary>
    public readonly struct DecorCell
    {
        /// <summary>The item.</summary>
        public readonly DecorDef Decor;

        /// <summary>Ok when a tap buys one.</summary>
        public readonly DecorBuyResult Result;

        /// <summary>Pieces the player has, placed and in the tray.</summary>
        public readonly int Owned;

        /// <summary>Part of the price that the player has, 0 to 1.</summary>
        public readonly float AffordBar;

        internal DecorCell(DecorDef decor, DecorBuyResult result, int owned, float affordBar)
        {
            Decor = decor;
            Result = result;
            Owned = owned;
            AffordBar = affordBar;
        }
    }

    /// <summary>The picture of a bought piece on its way to the decorate button.</summary>
    public readonly struct DecorFlight
    {
        /// <summary>Never used twice.</summary>
        public readonly int Number;

        /// <summary>The item.</summary>
        public readonly string DecorId;

        /// <summary>When it started and how long it takes.</summary>
        public readonly TimedMotion Motion;

        internal DecorFlight(int number, string decorId, TimedMotion motion)
        {
            Number = number;
            DecorId = decorId;
            Motion = motion;
        }
    }
}
