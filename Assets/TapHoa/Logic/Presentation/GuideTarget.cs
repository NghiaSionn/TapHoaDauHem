using System;
using TapHoa.Logic.Feature;

namespace TapHoa.Logic.Presentation
{
    /// <summary>What the guide arrow can point at.</summary>
    public enum GuideTargetKind : byte
    {
        /// <summary>A box at the door. <see cref="GuideTarget.Slot"/> says which.</summary>
        DoorBox,

        /// <summary>A shelf. <see cref="GuideTarget.Id"/> says which.</summary>
        Shelf,

        /// <summary>The counter.</summary>
        Counter,

        /// <summary>The computer.</summary>
        Computer,

        /// <summary>A tab of the computer panel. <see cref="GuideTarget.Tab"/> says which.</summary>
        PanelTab,

        /// <summary>A cell of the goods in the computer panel.</summary>
        GoodCell,

        /// <summary>A cell of the decor in the computer panel.</summary>
        DecorCell,

        /// <summary>The button that starts decorating.</summary>
        DecorateButton,

        /// <summary>The first cell of the tray.</summary>
        FirstTrayCell,
    }

    /// <summary>
    /// What the guide arrow points at, without saying where that is. Rules: ADR-0012, section 5.
    /// </summary>
    /// <example><code>if (target.Kind == GuideTargetKind.Shelf) PointAt(target.Id);</code></example>
    public readonly struct GuideTarget : IEquatable<GuideTarget>
    {
        /// <summary>The kind of thing.</summary>
        public readonly GuideTargetKind Kind;

        /// <summary>The shelf or the item. Null for the other kinds.</summary>
        public readonly string Id;

        /// <summary>The place of a box at the door. 0 for the other kinds.</summary>
        public readonly int Slot;

        /// <summary>The tab. Goods for the other kinds.</summary>
        public readonly PanelTab Tab;

        internal GuideTarget(
            GuideTargetKind kind, string id = null, int slot = 0, PanelTab tab = PanelTab.Goods)
        {
            Kind = kind;
            Id = id;
            Slot = slot;
            Tab = tab;
        }

        /// <summary>True for what stands in the shop, false for a part of a screen.</summary>
        public bool IsInShop => Kind <= GuideTargetKind.Computer;

        /// <summary>True for what the computer panel draws the arrow for.</summary>
        public bool IsInPanel => Kind == GuideTargetKind.PanelTab || Kind == GuideTargetKind.GoodCell
            || Kind == GuideTargetKind.DecorCell;

        /// <inheritdoc/>
        public bool Equals(GuideTarget other) =>
            Kind == other.Kind && Id == other.Id && Slot == other.Slot && Tab == other.Tab;

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is GuideTarget other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Kind, Id, Slot, Tab);

        /// <summary>For logs and tests, such as "Shelf shelf_noodle".</summary>
        public override string ToString() => Kind switch
        {
            GuideTargetKind.DoorBox => $"{Kind} {Slot}",
            GuideTargetKind.PanelTab => $"{Kind} {Tab}",
            _ => Id == null ? Kind.ToString() : $"{Kind} {Id}",
        };
    }
}
