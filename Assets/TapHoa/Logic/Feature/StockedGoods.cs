using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Reads boxes from a save file. Goods that the game does not know any more are paid back. Goods without a shelf
    /// stay: a bare shelf can sell them. Rules: ADR-0009, sections 7 to 9.
    /// </summary>
    internal sealed class StockedGoods
    {
        private readonly IItemCatalog _catalog;
        private readonly string _owner;
        private readonly ILog _log;

        public StockedGoods(IItemCatalog catalog, string owner, ILog log)
        {
            _catalog = catalog;
            _owner = owner;
            _log = log;
        }

        /// <summary>Returns the box, or false when it is gone. What it cost is then in the report.</summary>
        public bool TryRead(BoxSaveData saved, LoadReport report, out BoxData box)
        {
            box = default;
            if (saved.count <= 0 || saved.cost < 0)
            {
                _log.Warning($"{_owner}: dropped a box of {saved.good} with count {saved.count} and cost {saved.cost}");
                return false;
            }

            // No price in the game is above what a wallet holds.
            box = new BoxData(saved.good, saved.count, Math.Min(saved.cost, Wallet.MaxBalance), saved.opened);
            if (_catalog.TryGetGood(saved.good, out GoodDef good))
            {
                if (box.Count <= good.UnitsPerBox) return true;

                _log.Warning($"{_owner}: a box of {good.Id} had {box.Count} units, more than fit");
                box = new BoxData(box.GoodId, good.UnitsPerBox, box.UnitCost, box.Opened);
                return true;
            }

            _log.Warning($"{_owner}: paid back a box of {saved.good}, which the game does not know");
            Refund(box, report);
            return false;
        }

        /// <summary>Pays back what a box cost.</summary>
        public static void Refund(BoxData box, LoadReport report) =>
            report.AddRefund((int)Math.Min((long)box.Count * box.UnitCost, int.MaxValue));
    }
}
