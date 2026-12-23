using System.Collections.Generic;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The units of one shelf in groups with the same cost, the oldest first. Rules: design/gdd/shelves.md, core rule 3.
    /// </summary>
    internal sealed class ShelfLots
    {
        private readonly List<Lot> _lots = new List<Lot>();

        public int Count => _lots.Count;

        public Lot this[int index] => _lots[index];

        public void Clear() => _lots.Clear();

        public void CopyFrom(ShelfLots other)
        {
            _lots.Clear();
            _lots.AddRange(other._lots);
        }

        /// <summary>New units join the newest group when they cost the same.</summary>
        public void AddNewest(int units, int unitCost)
        {
            int last = _lots.Count - 1;
            if (last >= 0 && _lots[last].UnitCost == unitCost)
            {
                _lots[last] = new Lot(_lots[last].Units + units, unitCost);
                return;
            }

            _lots.Add(new Lot(units, unitCost));
        }

        /// <summary>Takes one unit and returns its cost. There must be one.</summary>
        public int TakeOldest()
        {
            Lot oldest = _lots[0];
            if (oldest.Units == 1) _lots.RemoveAt(0);
            else _lots[0] = new Lot(oldest.Units - 1, oldest.UnitCost);
            return oldest.UnitCost;
        }

        /// <summary>One unit goes into the oldest group with its cost, or in front of all, to be sold first.</summary>
        public void PutBack(int unitCost)
        {
            for (int i = 0; i < _lots.Count; i++)
            {
                if (_lots[i].UnitCost != unitCost) continue;

                _lots[i] = new Lot(_lots[i].Units + 1, unitCost);
                return;
            }

            _lots.Insert(0, new Lot(1, unitCost));
        }

        internal readonly struct Lot
        {
            public readonly int Units;
            public readonly int UnitCost;

            public Lot(int units, int unitCost)
            {
                Units = units;
                UnitCost = unitCost;
            }
        }
    }
}
