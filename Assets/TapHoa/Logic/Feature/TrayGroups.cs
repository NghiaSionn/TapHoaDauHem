using System.Collections.Generic;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Feature
{
    /// <summary>One slot of the tray: every piece of one item.</summary>
    public readonly struct TrayGroup
    {
        /// <summary>The item.</summary>
        public readonly string DecorId;

        /// <summary>Pieces of it, at least 1.</summary>
        public readonly int Count;

        internal TrayGroup(string decorId, int count)
        {
            DecorId = decorId;
            Count = count;
        }
    }

    /// <summary>Puts the pieces of the tray together by item. Rules: design/gdd/decorate-mode.md, core rule 3.</summary>
    public static class TrayGroups
    {
        /// <summary>Empties the list and adds a slot for each item, in the order that the first of each came.</summary>
        /// <example><code>TrayGroups.Build(layout.Tray, _slots);</code></example>
        public static void Build(IReadOnlyList<TrayItem> tray, List<TrayGroup> into)
        {
            into.Clear();
            for (int i = 0; i < tray.Count; i++)
            {
                int slot = Find(into, tray[i].DecorId);
                if (slot < 0) into.Add(new TrayGroup(tray[i].DecorId, 1));
                else into[slot] = new TrayGroup(tray[i].DecorId, into[slot].Count + 1);
            }
        }

        /// <summary>Returns the place of an item's slot, -1 when it has none.</summary>
        public static int Find(List<TrayGroup> slots, string decorId)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].DecorId == decorId) return i;
            }

            return -1;
        }
    }
}
