using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Cameras;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Rings;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>
    /// The door, the hands and the shelves with the real rules, prices and clock of the game, and a shopkeeper that the
    /// test moves. A frame runs the systems in the order of GameRoot. Each event is written down as text.
    /// </summary>
    /// <example><code>
    /// var rig = new BoxRig(money: 60);
    /// rig.Ordering.TryOrder(BoxRig.Noodle);
    /// rig.Run(3.5f);
    /// </code></example>
    internal sealed class BoxRig
    {
        public const string Noodle = "good_noodle";
        public const string Soda = "good_soda";
        public const string Snack = "good_snack";
        public const string Candy = "good_candy";

        /// <summary>In the catalog, but no shelf sells it.</summary>
        public const string Unsold = "good_tea";

        /// <summary>In a pack that is closed at the start, for 150. No shelf sells it.</summary>
        public const string Coffee = "good_coffee";

        public const string CoffeePack = "pack_coffee";

        /// <summary>In the catalog and on a shelf, but not on sale any more.</summary>
        public const string Old = "good_old";

        public const float Frame = 0.05f;
        public const double Start = 1000;

        public static readonly Vector2 Door = new Vector2(3.8f, -2.4f);
        public static readonly Vector2 Away = new Vector2(50f, 50f);
        public static readonly Vector2 CounterSpot = new Vector2(40f, 0f);

        private static readonly string[] SoldGoods = { Noodle, Soda, Snack, Candy, Old };

        private readonly List<string> _events = new List<string>();

        public BoxRig(int money = 60, bool isLoaded = true, double gameTime = Start, bool isNewGame = false,
            IShelfKinds kinds = null)
        {
            Clock = new GameClock(
                new FakeTuned<ClockTuning>(ClockSamples.Tuning(maxDelta: 1000f)), Json, Log);
            Assert(Clock.TryRestore(ClockSamples.Save(0, gameTime: gameTime), new LoadReport()));
            Wallet = new Wallet(Log, new FakeTuned<MoneyTuning>(new MoneyTuning(money)), Json);
            Wallet.SetNewGame();
            Catalog = CreateCatalog();
            Shelves = new Shelves(
                SoldGoods.Select(good => new ShelfDef(ShelfOf(good), good, default, default)).ToList(), Catalog, Clock,
                Saves, new FakeTuned<ShelfTuning>(new ShelfTuning(12, 6, 3, 3)),
                new FakeTuned<SharedTuning>(Layout.LayoutRig.Numbers(flyTime: 0.25f)), Json, Log);
            var spots = new List<SpotDef> { new SpotDef("spot_delivery", SpotKind.Delivery, Door) };
            spots.Add(new SpotDef("spot_counter", SpotKind.Counter, CounterSpot));
            spots.AddRange(SoldGoods.Select(good => new SpotDef(SpotOf(good), SpotKind.Shelf, ShelfSpot(good))));
            Shopkeeper.Position = Away;
            Rings = new InteractionRings(
                spots, Shopkeeper, Clock, Saves, new FakeTuned<InteractionTuning>(RingRig.Numbers()), Log);
            Unlocks = new Unlocks(Catalog, Json, Log);
            Ordering = new Ordering(Catalog, Wallet, Clock, Saves, Unlocks, OrderTuning, Json, Log, kinds);
            var places = new CarryPlaces("spot_delivery", BoxSpots, SoldGoods.ToDictionary(SpotOf, ShelfOf));
            Carry = new CarryStack(
                Ordering, Ordering, Shelves, Rings, Shopkeeper, Clock, Saves, Catalog, places, CarryNumbers, Json, Log);
            Swap = new ShelfSwap(
                Shelves, Carry, Rings, Shopkeeper, Clock, Saves, Catalog, Unlocks, places,
                new FakeTuned<UnlockTuning>(new UnlockTuning(0.8f)));
            Recovery = new MoneyRecovery(Wallet, Catalog, Unlocks, Stock, Ordering, Log);
            Packs = new PackShop(Catalog, Unlocks, Wallet, Recovery, Saves);
            if (isNewGame)
            {
                Shelves.SetNewGame();
                Ordering.SetNewGame();
                Carry.SetNewGame();
            }

            Listen();
            Saves.IsLoaded = isLoaded;

            // The first frame after loading, in which standing in a ring is no visit.
            if (isLoaded) Tick(0f);
        }

        /// <summary>Where the boxes stand: two rows of three, as in the shop.</summary>
        public static Vector2[] BoxSpots { get; } = Enumerable.Range(0, 6)
            .Select(i => Door + new Vector2((i % 3 - 1) * 0.55f, (i / 3 - 0.5f) * 0.6f)).ToArray();

        public JsonUtilityJson Json { get; } = new JsonUtilityJson();

        public FakeLog Log { get; } = new FakeLog();

        public FakeSaveService Saves { get; } = new FakeSaveService();

        public FakeShopkeeper Shopkeeper { get; } = new FakeShopkeeper();

        public FakeTuned<OrderingTuning> OrderTuning { get; } = new FakeTuned<OrderingTuning>(OrderNumbers());

        public FakeTuned<CarryTuning> CarryNumbers { get; } =
            new FakeTuned<CarryTuning>(new CarryTuning(2, 0.45f, 0.15f, 0.15f, 0.3f, 0.55f, 0.36f, 0.04f));

        public GameClock Clock { get; }

        public Wallet Wallet { get; }

        public ItemCatalog Catalog { get; }

        public Shelves Shelves { get; }

        public InteractionRings Rings { get; }

        public Ordering Ordering { get; }

        public CarryStack Carry { get; }

        public Unlocks Unlocks { get; }

        public ShelfSwap Swap { get; }

        public MoneyRecovery Recovery { get; }

        public PackShop Packs { get; }

        public IStockSource[] Stock => new IStockSource[] { Shelves, Ordering, Carry };

        /// <summary>The door as "slot:good count@cost", with "*" when the box was opened.</summary>
        public string DoorText => string.Join(", ", Ordering.DoorBoxes.Select(box => $"{box.Slot}:{Text(box.Box)}"));

        /// <summary>The hands in the same way, the lowest box first.</summary>
        public string HandsText => string.Join(", ", Carry.Boxes.Select(Text));

        public static OrderingTuning OrderNumbers(float deliveryTime = 3.5f, string firstBox = Noodle) =>
            new OrderingTuning(deliveryTime, 6, 1.5f, 1f, 0.15f, 0.3f, 0.3f, 0.3f, 1.2f, firstBox);

        public static string ShelfOf(string goodId) => goodId.Replace("good_", "shelf_");

        public static string SpotOf(string goodId) => goodId.Replace("good_", "spot_shelf_");

        /// <summary>Noodles and soda stand near enough for their areas to overlap.</summary>
        public static Vector2 ShelfSpot(string goodId) => goodId switch
        {
            Noodle => new Vector2(0f, 10f),
            Soda => new Vector2(1.1f, 10f),
            Snack => new Vector2(10f, 10f),
            Candy => new Vector2(20f, 10f),
            _ => new Vector2(30f, 10f),
        };

        public static BoxData Box(string goodId, int count, int cost = 3, bool opened = false) =>
            new BoxData(goodId, count, cost, opened);

        public ShelfInfo Shelf(string goodId = Noodle) => Shelves.All.Single(shelf => shelf.Id == ShelfOf(goodId));

        /// <summary>One frame of the game.</summary>
        public void Tick(float seconds = Frame)
        {
            Clock.Tick(seconds);
            Rings.Tick(seconds);
            Ordering.Tick();
            Shelves.Tick();
            Swap.Tick();
            Carry.Tick();
        }

        /// <summary>Frames of one length until this much time is over. The time must be a whole number of frames.</summary>
        public void Run(float seconds, float frame = Frame)
        {
            for (int i = (int)Math.Round(seconds / frame); i > 0; i--) Tick(frame);
        }

        /// <summary>Puts the shopkeeper somewhere and runs one frame without time.</summary>
        public void GoTo(Vector2 place)
        {
            Shopkeeper.Position = place;
            Tick(0f);
        }

        /// <summary>Goes in front of the shelf of these goods.</summary>
        public void GoToShelf(string goodId) => GoTo(ShelfSpot(goodId));

        /// <summary>Puts boxes in the hands, the lowest first, through the save file.</summary>
        public void Hold(params BoxData[] boxes) => Restore(Carry, CarryJson(boxes));

        /// <summary>Puts a box to each of these door slots, through the save file. No order stays.</summary>
        public void Place(params (int Slot, BoxData Box)[] boxes) => Restore(Ordering, OrdersJson("", DoorJson(boxes)));

        /// <summary>Takes units off a shelf, or adds them, until it has this many.</summary>
        public void SetShelf(string goodId, int count)
        {
            string shelfId = ShelfOf(goodId);
            while (Shelf(goodId).OnShelf < count) Assert(Shelves.TryStock(shelfId, goodId, 3, out _));
            while (Shelf(goodId).OnShelf > count) Assert(Shelves.TryTake(shelfId, out Ticket t) && Shelves.MarkSold(t));
        }

        /// <summary>Closes the game and opens it again, with the shopkeeper in the same place.</summary>
        public BoxRig Reload()
        {
            var next = new BoxRig(isLoaded: false, gameTime: Clock.GameTime);
            Restore(next.Wallet, Wallet.Capture());
            Restore(next.Unlocks, Unlocks.Capture());
            Restore(next.Shelves, Shelves.Capture());
            Restore(next.Ordering, Ordering.Capture());
            Restore(next.Carry, Carry.Capture());
            next.Shopkeeper.Position = Shopkeeper.Position;
            next.Saves.IsLoaded = true;
            return next;
        }

        /// <summary>Loads a section and returns the money that is paid back.</summary>
        public static int Restore(ISaveSection section, string json)
        {
            var report = new LoadReport();
            Assert(section.TryRestore(json, report));
            return report.Refund;
        }

        public static string OrdersJson(string orders, string boxes, int nextOrder = 20) =>
            $"{{\"v\":1,\"next_order\":{nextOrder},\"orders\":[{orders}],\"boxes\":[{boxes}]}}";

        public static string OrderJson(int id, double arriveAt, string goodId = Noodle, int count = 6, int cost = 3) =>
            FormattableString.Invariant($"{{\"id\":{id},{Fields(Box(goodId, count, cost))},\"arrive_at\":{arriveAt}}}");

        public static string DoorJson(params (int Slot, BoxData Box)[] boxes) =>
            string.Join(",", boxes.Select(box => $"{{\"slot\":{box.Slot},{Fields(box.Box)}}}"));

        public static string CarryJson(params BoxData[] boxes) =>
            $"{{\"v\":1,\"boxes\":[{string.Join(",", boxes.Select(box => "{" + Fields(box) + "}"))}]}}";

        /// <summary>The events since the last call.</summary>
        public string[] Take()
        {
            string[] events = _events.ToArray();
            _events.Clear();
            return events;
        }

        /// <summary>The events since the last call that begin with this word.</summary>
        public string[] Take(string word) => Take().Where(text => text.StartsWith(word + " ")).ToArray();

        private static string Text(BoxData box) =>
            $"{box.GoodId.Substring("good_".Length)} {box.Count}@{box.UnitCost}{(box.Opened ? "*" : "")}";

        private static string Fields(BoxData box) =>
            $"\"good\":\"{box.GoodId}\",\"count\":{box.Count},\"cost\":{box.UnitCost}," +
            $"\"opened\":{(box.Opened ? "true" : "false")}";

        public static ItemCatalog CreateCatalog(params DecorSource[] decors) => CreateCatalog(null, decors);

        /// <param name="busyAtDawn">Goods that guests want more in the morning, or null.</param>
        public static ItemCatalog CreateCatalog(string busyAtDawn, DecorSource[] decors)
        {
            GoodSource Good(string id, int buy, int sell, int units, bool isGone = false)
            {
                GoodSource good = CatalogSamples.Good(id);
                (good.BuyPrice, good.SellPrice, good.UnitsPerBox, good.Discontinued) = (buy, sell, units, isGone);
                if (id == busyAtDawn) good.BusyTime = BusyTime.Morning;
                return good;
            }

            GoodSource coffee = Good(Coffee, 4, 6, 6);
            coffee.PackId = CoffeePack;
            return CatalogRules.Build(
                new List<GoodSource>
                {
                    Good(Noodle, 3, 5, 6), Good(Soda, 6, 10, 6), Good(Snack, 4, 6, 6), Good(Candy, 1, 2, 12),
                    Good(Unsold, 5, 6, 6), Good(Old, 2, 4, 6, isGone: true), coffee,
                },
                decors.ToList(),
                new List<PackSource> { new PackSource { Id = CoffeePack, ShortName = "Cà phê", Price = 150 } },
                new List<DataProblem>());
        }

        private void Listen()
        {
            Ordering.OrderPlaced += e => Write($"ordered {e.OrderId} {Short(e.GoodId)} for {At(e.ArriveAt)}");
            Ordering.CourierArriving += e =>
                Write($"courier {At(e.FirstArriveAt)} until {At(e.LeaveAt)} with {e.OrderCount}");
            Ordering.BoxArrived += e => Write($"arrived {e.Slot} {Short(e.GoodId)}");
            Ordering.BoxLanded += e => Write($"landed {e.Slot} {Short(e.GoodId)}");
            Ordering.DoorBoxTaken += slot => Write($"taken {slot}");
            Ordering.DoorBoxReturned += e => Write($"returned {e.Slot} {Short(e.GoodId)}");
            Carry.BoxPickedUp += e => Write($"picked {Short(e.GoodId)} from {e.DoorSlot} hand {e.HandIndex}");
            Carry.ItemFlew += e => Write($"flew {Short(e.GoodId)} to {e.ShelfId} {e.Slot} hand {e.HandIndex}");
            Carry.BoxEmptied += e => Write($"emptied {Short(e.GoodId)} hand {e.HandIndex}");
            Carry.BoxDropped += e => Write($"dropped {Short(e.GoodId)} to {e.Slot} hand {e.HandIndex}");
            Carry.ReturnRejected += goodId => Write($"rejected {Short(goodId)}");
        }

        private void Write(string text) => _events.Add($"{text} @{At(Clock.GameTime)}");

        // Seconds since the start of the test.
        private static string At(double time) => FormattableString.Invariant($"{Math.Round(time - Start, 2):0.##}");

        private static string Short(string goodId) => goodId.Substring("good_".Length);

        private static void Assert(bool isTrue)
        {
            if (!isTrue) throw new InvalidOperationException("The rig could not set this up");
        }
    }
}
