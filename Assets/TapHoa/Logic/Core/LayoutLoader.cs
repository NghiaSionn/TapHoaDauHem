using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Puts a saved layout on a map and repairs what no longer fits. Rules: design/gdd/shop-layout.md, Edge Cases,
    /// loading a save file. Changes nothing outside itself except the report. Use a new one for each load.
    /// </summary>
    internal sealed class LayoutLoader
    {
        // A larger number cannot come from play. It would leave no room to count on.
        private const int MaxId = 1_000_000_000;

        private const int QuarterTurn = 90;
        private const int FullTurn = 360;

        private readonly IItemCatalog _catalog;
        private readonly int _newHearts;
        private readonly LoadReport _report;

        // Rows the map got on the side of the street since the save was made.
        private int _newRows;

        public LayoutLoader(ShopMap map, IItemCatalog catalog, int newHearts, LoadReport report)
        {
            Grid = new LayoutGrid(map);
            _catalog = catalog;
            _newHearts = newHearts;
            _report = report;
        }

        public LayoutGrid Grid { get; }

        /// <summary>By rising number.</summary>
        public List<PlacedDecor> Placed { get; } = new List<PlacedDecor>();

        public List<TrayItem> Tray { get; } = new List<TrayItem>();

        public int NextId { get; private set; } = 1;

        public void Load(LayoutSaveData data)
        {
            PlacedSaveData[] pieces = data.placed ?? Array.Empty<PlacedSaveData>();
            _newRows = data.depth > 0 ? Math.Max(0, Grid.Map.Depth - data.depth) : 0;
            GiveNumbers(pieces, data.next_id);
            Array.Sort(pieces, (a, b) => a.id.CompareTo(b.id));

            // The tray first: pieces that lost their place go behind what was in it.
            foreach (TraySaveData item in data.tray ?? Array.Empty<TraySaveData>())
            {
                int price = RepairPrice(item.paid);
                if (Keep(item.item, price, out _)) Tray.Add(new TrayItem(item.item, price));
            }

            foreach (PlacedSaveData piece in pieces)
            {
                Place(piece);
            }
        }

        // The first piece with a number keeps it. A later one with the same number, or with one that is no number
        // of a piece, gets the next free one.
        private void GiveNumbers(PlacedSaveData[] pieces, int savedNextId)
        {
            NextId = IsNumber(savedNextId) ? savedNextId : 1;
            foreach (PlacedSaveData piece in pieces)
            {
                if (IsNumber(piece.id)) NextId = Math.Max(NextId, piece.id + 1);
            }

            var taken = new HashSet<int>();
            foreach (PlacedSaveData piece in pieces)
            {
                if (!IsNumber(piece.id) || !taken.Add(piece.id)) piece.id = NextId++;
            }
        }

        private void Place(PlacedSaveData piece)
        {
            int price = RepairPrice(piece.paid);
            if (!Keep(piece.item, price, out DecorDef decor)) return;

            var origin = new Cell(piece.x, piece.z + _newRows);
            Facing facing = NearestFacing(piece.dir);
            if (Grid.Check(decor, origin, facing, 0) != LayoutFail.None)
            {
                Tray.Add(new TrayItem(decor.Id, price));
                return;
            }

            Grid.Fill(decor, origin, facing, piece.id);
            int hearts = Math.Min(Math.Max(piece.hearts, 0), _newHearts);
            Placed.Add(new PlacedDecor(piece.id, decor.Id, origin, facing, price, hearts));
        }

        // An item the game no longer has is paid back.
        private bool Keep(string decorId, int price, out DecorDef decor)
        {
            _report.AddLoadedDecorValue(price);
            if (_catalog.TryGetDecor(decorId, out decor))
            {
                _report.AddKeptDecorValue(price);
                return true;
            }

            _report.AddRefund(price);
            return false;
        }

        private static bool IsNumber(int id) => id >= 1 && id <= MaxId;

        // No price in the game is above what a wallet holds.
        private static int RepairPrice(int saved) => Math.Min(Math.Max(saved, 0), Wallet.MaxBalance);

        private static Facing NearestFacing(int degrees)
        {
            int positive = (degrees % FullTurn + FullTurn) % FullTurn;
            return (Facing)((positive + QuarterTurn / 2) / QuarterTurn % (FullTurn / QuarterTurn));
        }
    }
}
