using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Stock
{
    /// <summary>
    /// Shelves with real JSON and the four goods of the MVP. It writes down each event with what the shelf holds at
    /// that moment. Time stands still until the test moves it.
    /// </summary>
    /// <example><code>
    /// var rig = new ShelfRig();
    /// rig.Stock(5);
    /// rig.Wait(0.25);
    /// </code></example>
    internal sealed class ShelfRig
    {
        public const string Noodle = "shelf_noodle";
        public const string Soda = "shelf_soda";
        public const string NoodleGood = "good_noodle";
        public const string SodaGood = "good_soda";

        public static readonly string[] Names = { "noodle", "soda", "snack", "candy" };

        private static readonly int[] BuyPrices = { 3, 6, 4, 1 };

        public ShelfRig(bool isNewGame = false, bool isLoaded = true, string withoutGood = null, string withoutShelf = null)
        {
            var problems = new List<DataProblem>();
            ItemCatalog catalog = CatalogRules.Build(
                Names.Select((name, i) => Good(name, BuyPrices[i])).Where(good => good.Id != withoutGood).ToList(),
                new List<DecorSource>(), problems);
            Shelves = new Shelves(
                Names.Where(name => name != withoutShelf).Select((name, i) => new ShelfDef(
                    "shelf_" + name, "good_" + name, new Vector2(i, 1f), new Vector2(i, 2f))).ToList(),
                catalog, Clock, Saves, Tuning, Shared, Json, Log);
            Listen();
            if (isNewGame) Shelves.SetNewGame();
            Saves.IsLoaded = isLoaded;
        }

        public FakeLog Log { get; } = new FakeLog();

        public JsonUtilityJson Json { get; } = new JsonUtilityJson();

        public FakeGameClock Clock { get; } = new FakeGameClock();

        public FakeSaveService Saves { get; } = new FakeSaveService();

        public FakeTuned<ShelfTuning> Tuning { get; } = new FakeTuned<ShelfTuning>(new ShelfTuning(12, 6, 3, 3));

        public FakeTuned<SharedTuning> Shared { get; } =
            new FakeTuned<SharedTuning>(Layout.LayoutRig.Numbers(flyTime: 0.25f));

        public Shelves Shelves { get; }

        /// <summary>Each event as text, oldest first.</summary>
        public List<string> Events { get; } = new List<string>();

        public ShelfInfo Info(string shelfId = Noodle) => Shelves.All.Single(shelf => shelf.Id == shelfId);

        /// <summary>Adds units to the noodle shelf, one after the other, and forgets the events.</summary>
        public void Stock(int units, int cost = 3)
        {
            for (int i = 0; i < units; i++)
            {
                if (!Shelves.TryStock(Noodle, NoodleGood, cost, out _)) throw new InvalidOperationException("Refused");
            }

            Events.Clear();
        }

        /// <summary>Stocks and lets everything land.</summary>
        public void StockLanded(int units, int cost = 3)
        {
            Stock(units, cost);
            Wait(1);
            Events.Clear();
        }

        public Ticket Take(string shelfId = Noodle)
        {
            if (!Shelves.TryTake(shelfId, out Ticket ticket)) throw new InvalidOperationException("Empty");
            return ticket;
        }

        /// <summary>One frame, this much later.</summary>
        public void Wait(double seconds)
        {
            Clock.GameTime += seconds;
            Shelves.Tick();
        }

        /// <summary>The lots of a shelf in the save file, as "units x cost", oldest first.</summary>
        public string Lots(string shelfId = Noodle)
        {
            MatchCollection lots = Regex.Matches(
                Shelves.Capture(), $"\"shelf\":\"{shelfId}\",\"good\":\"[a-z_]+\",\"count\":(\\d+),\"cost\":(\\d+)");
            return string.Join(", ", lots.Cast<Match>().Select(lot => $"{lot.Groups[1]}x{lot.Groups[2]}"));
        }

        /// <summary>Everything a shelf shows.</summary>
        public string State(string shelfId = Noodle)
        {
            ShelfInfo info = Info(shelfId);
            return $"on:{info.OnShelf} held:{info.Held} free:{info.FreeSpace} {info.Level}";
        }

        private static GoodSource Good(string name, int buyPrice)
        {
            GoodSource good = CatalogSamples.Good("good_" + name);
            good.BuyPrice = buyPrice;
            good.SellPrice = buyPrice + 2;
            return good;
        }

        private void Listen()
        {
            Shelves.Stocked += e => Events.Add($"stocked {e.Slot} {State(e.ShelfId)}");
            Shelves.Taken += e => Events.Add($"taken {e.Slot} flying:{e.WasFlying} {State(e.ShelfId)}");
            Shelves.LevelChanged += e => Events.Add($"level {e.Level} {State(e.ShelfId)}");
            Shelves.Filled += id => Events.Add($"filled {State(id)}");
            Shelves.ItemLanded += e => Events.Add($"landed {e.ShelfId} {e.Slot}");
            Shelves.FullLanded += id => Events.Add($"full {id}");
        }
    }
}
