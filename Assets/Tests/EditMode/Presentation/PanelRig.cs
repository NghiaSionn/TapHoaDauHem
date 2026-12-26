using System;
using System.Collections.Generic;
using System.Linq;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;
using TapHoa.Tests.EditMode.Rings;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>
    /// The computer panel and the decor shop with the prices of the MVP, the real wallet, tray and rings, and a door that
    /// the test fills. Each event is written down as text.
    /// </summary>
    /// <example><code>
    /// var rig = new PanelRig(money: 200);
    /// rig.Open();
    /// rig.Tap(PanelTab.Decor, PanelRig.Stool);
    /// </code></example>
    internal sealed class PanelRig : IOrdering, IDecorTrayInbox
    {
        public const string Noodle = "good_noodle";
        public const string Candy = "good_candy";
        public const string Stool = "decor_plastic_stool";
        public const string Lantern = "decor_lantern";
        public const string Rug = "decor_rug";
        public const string Coffee = "good_coffee";
        public const string Table = "decor_table";
        public const string CoffeePack = "pack_coffee";
        public const string TetPack = "pack_tet";

        private readonly List<string> _events = new List<string>();

        /// <summary>What the player chose for the interface. It moves at first.</summary>
        public FakeComfort Comfort { get; } = new FakeComfort();

        /// <param name="stock">Units of noodles that the player owns, on shelves and in boxes.</param>
        /// <param name="hasPacks">Whether the catalog has two closed packs, for 150 and 400, and four open goods.</param>
        public PanelRig(int money = 60, int stock = 100, bool isLoaded = true, bool hasPacks = false)
        {
            Catalog = CreateCatalog(hasPacks);
            Unlocks = new Unlocks(Catalog, new JsonUtilityJson(), Log);
            Shelves = new Shelves(
                new[] { new ShelfDef("shelf_noodle", Noodle, default, default) }, Catalog, new FakeGameClock(), Ring.Saves,
                new FakeTuned<ShelfTuning>(new ShelfTuning(12, 6, 3, 3)), Shared, new JsonUtilityJson(), Log);
            Wallet = new Wallet(Log, new FakeTuned<MoneyTuning>(new MoneyTuning(money)), new JsonUtilityJson());
            Wallet.SetNewGame();
            Layout = new ShopLayout(
                new[] { MapSamples.Build(MapSamples.Tier1()), MapSamples.Build(MapSamples.Tier2()) }, Catalog, Shared, new JsonUtilityJson(), Log);
            Layout.SetNewGame();
            Ring.Saves.IsLoaded = isLoaded;
            var recovery = new MoneyRecovery(
                Wallet, Catalog, Unlocks, new IStockSource[] { new FakeStockSource((Noodle, stock)) },
                new FakeGiftBoxSink(), Log);
            Packs = new PackShop(Catalog, Unlocks, Wallet, recovery, Ring.Saves);
            Shop = new DecorShop(Catalog, Unlocks, Wallet, recovery, Layout, this, Shared, Ring.Saves, Log);
            Tiers = new TierShop(
                new ShopSize(Wallet, Layout, Unlocks, 4, 6, TierNumbers), Layout, Unlocks, Wallet, recovery, Ring.Saves,
                Time, TierNumbers);
            Panel = new ComputerPanel(
                Ring.Rings, Unlocks, this, Shelves, Shop, Packs, Tiers, Wallet, Layout, Decor, Time, Tuning, Log, Comfort);

            // The first frame after loading, in which standing in a ring is no visit.
            Ring.Tick();
            Unlocks.PackOpened += id => Write($"unlocked {id}, balance {Wallet.Balance}");
            Shop.DecorBought += id => Write($"bought {id}, balance {Wallet.Balance}, tray {Layout.Tray.Count}");
            Panel.Opened += tab => Write($"opened {tab}");
            Panel.Closed += tab => Write($"closed {tab}");
            Panel.TabChanged += tab => Write($"tab {tab}");
            Panel.CellPressed += cell => Write($"pressed {cell.Id}");
            Panel.Rejected += e => Write($"rejected {e.Cell.Id} {e.Reason}");
            Panel.DecorReachedButton += id => Write($"reached {id}");
        }

        public RingRig Ring { get; } = new RingRig();

        public FakeLog Log { get; } = new FakeLog();

        public FakeRealTime Time { get; } = new FakeRealTime();

        public DecorSession Decor { get; } = new DecorSession();

        public FakeTuned<SharedTuning> Shared { get; } = new FakeTuned<SharedTuning>(LayoutRig.Numbers());

        public FakeTuned<PanelTuning> Tuning { get; } = new FakeTuned<PanelTuning>(Numbers());

        public ItemCatalog Catalog { get; }

        public Unlocks Unlocks { get; }

        public Shelves Shelves { get; }

        public PackShop Packs { get; }

        public TierShop Tiers { get; }

        public FakeTuned<TierTuning> TierNumbers { get; } = new FakeTuned<TierTuning>(new TierTuning(600, 2, 1.25f, 0.6f));

        public Wallet Wallet { get; }

        public ShopLayout Layout { get; }

        public DecorShop Shop { get; }

        public ComputerPanel Panel { get; }

        /// <summary>What <see cref="TryOrder"/> answers. Null for the real reasons.</summary>
        public OrderResult? OrderAnswer { get; set; }

        /// <summary>True for a tray that takes nothing.</summary>
        public bool IsTrayBroken { get; set; }

        public int UsedDoorSlots { get; set; } = 1;

        public int MaxDoorBoxes => 6;

        public static PanelTuning Numbers(float openTime = 0.2f, float closeTime = 0.15f) =>
            new PanelTuning(0.6f, 104f, 112f, 0.4f, openTime, closeTime, 0.45f, 0.25f, 0.45f, 0.4f);

        /// <summary>The shopkeeper walks to the computer and waits until the panel is open.</summary>
        public void Open()
        {
            Walk(toComputer: true);
            Tick(0.3);
        }

        /// <summary>The shopkeeper goes to the computer and stands still there, or goes away.</summary>
        public void Walk(bool toComputer) => Ring.Stand(RingRig.Computer, toComputer ? 0f : 5f, frames: 10);

        public void Tick(double seconds = 1.0 / 30)
        {
            Time.RealTime += seconds;
            Panel.Tick();
        }

        /// <summary>A finger down and up on one cell.</summary>
        public void Tap(PanelTab tab, string id)
        {
            Panel.Press(tab, id);
            Panel.Tap(tab, id);
        }

        /// <summary>Everything that happened since the last call.</summary>
        public string TakeEvents()
        {
            string all = string.Join(", ", _events);
            _events.Clear();
            return all;
        }

        public DecorCell DecorCell(string id) =>
            Enumerable.Range(0, Panel.DecorCount).Select(Panel.GetDecor).Single(cell => cell.Decor.Id == id);

        public LayoutResult AddToTray(string decorId, int pricePaid) =>
            Layout.AddToTray(IsTrayBroken ? "decor_unknown" : decorId, pricePaid);

        // The door.

        public OrderResult CanOrder(string goodId)
        {
            if (OrderAnswer != null) return OrderAnswer.Value;
            if (UsedDoorSlots >= MaxDoorBoxes) return OrderResult.DoorFull;

            Catalog.TryGetGood(goodId, out GoodDef good);
            return Wallet.Balance < good.BoxCost ? OrderResult.NotEnoughMoney : OrderResult.Ok;
        }

        public int BoxCostOf(string goodId) => Catalog.TryGetGood(goodId, out GoodDef good) ? good.BoxCost : 0;

        public OrderResult TryOrder(string goodId)
        {
            OrderResult result = CanOrder(goodId);
            if (result != OrderResult.Ok) return result;

            Catalog.TryGetGood(goodId, out GoodDef good);
            Wallet.TrySpend(good.BoxCost, MoneyReason.Restock);
            UsedDoorSlots++;
            Write($"ordered {goodId}");
            return result;
        }

        IReadOnlyList<DoorBox> IOrdering.DoorBoxes => throw new NotSupportedException();

        IReadOnlyList<IncomingBox> IOrdering.Incoming => throw new NotSupportedException();

        bool IOrdering.TryTakeBox(int slot, out BoxData box) => throw new NotSupportedException();

        bool IOrdering.TryReturnBox(BoxData box, out int slot) => throw new NotSupportedException();

        event Action<OrderPlacedInfo> IOrdering.OrderPlaced { add { } remove { } }

        event Action<DeliveryTrip> IOrdering.CourierArriving { add { } remove { } }

        event Action<DoorBoxInfo> IOrdering.BoxArrived { add { } remove { } }

        event Action<DoorBoxInfo> IOrdering.BoxLanded { add { } remove { } }

        event Action<int> IOrdering.DoorBoxTaken { add { } remove { } }

        event Action<DoorBoxInfo> IOrdering.DoorBoxReturned { add { } remove { } }

        // The cheapest box is candy: 12.
        private static ItemCatalog CreateCatalog(bool hasPacks)
        {
            var problems = new List<DataProblem>();
            var goods = new List<GoodSource> { Good(Noodle, 3, 5, 6, 1), Good(Candy, 1, 2, 12, 2) };
            var decors = new List<DecorSource>
            {
                Item(Stool, 60, 1), Item(Lantern, 150, 2), Item(Rug, 70, 3), Item("decor_old", 10, 4, isOld: true),
            };
            var packs = new List<PackSource>();
            if (hasPacks)
            {
                goods.Add(Good("good_soda", 6, 10, 6, 3));
                goods.Add(Good("good_snack", 4, 6, 6, 4));
                goods.Add(Good(Coffee, 4, 6, 6, 5));
                goods.Add(Good("good_seed", 5, 7, 6, 6));
                decors.Add(Item(Table, 130, 5));
                goods[4].PackId = decors[4].PackId = CoffeePack;
                goods[5].PackId = TetPack;
                packs.Add(new PackSource { Id = CoffeePack, ShortName = "Cà phê", Price = 150, SortOrder = 1 });
                packs.Add(new PackSource { Id = TetPack, ShortName = "Tết", Price = 400, SortOrder = 2 });
            }

            ItemCatalog catalog = CatalogRules.Build(goods, decors, packs, problems);
            if (problems.Any(p => p.Severity == Severity.Error)) throw new InvalidOperationException(problems[0].Message);

            return catalog;
        }

        private static GoodSource Good(string id, int buy, int sell, int units, int order)
        {
            GoodSource good = CatalogSamples.Good(id);
            (good.BuyPrice, good.SellPrice, good.UnitsPerBox, good.SortOrder) = (buy, sell, units, order);
            return good;
        }

        private static DecorSource Item(string id, int price, int order, bool isOld = false)
        {
            DecorSource decor = CatalogSamples.Decor(id);
            (decor.BuyPrice, decor.SortOrder, decor.Discontinued) = (price, order, isOld);
            return decor;
        }

        private void Write(string text) => _events.Add(text);
    }
}
