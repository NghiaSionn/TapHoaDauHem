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

        private readonly List<string> _events = new List<string>();

        /// <param name="stock">Units of noodles that the player owns, on shelves and in boxes.</param>
        public PanelRig(int money = 60, int stock = 100, bool isLoaded = true)
        {
            Catalog = CreateCatalog();
            Wallet = new Wallet(Log, new FakeTuned<MoneyTuning>(new MoneyTuning(money)), new JsonUtilityJson());
            Wallet.SetNewGame();
            Layout = new ShopLayout(
                new[] { MapSamples.Build(MapSamples.Tier1()) }, Catalog, Shared, new JsonUtilityJson(), Log);
            Layout.SetNewGame();
            Ring.Saves.IsLoaded = isLoaded;
            var recovery = new MoneyRecovery(
                Wallet, Catalog, new IStockSource[] { new FakeStockSource((Noodle, stock)) }, new FakeGiftBoxSink(), Log);
            Shop = new DecorShop(Catalog, Wallet, recovery, Layout, this, Shared, Ring.Saves, Log);
            Panel = new ComputerPanel(
                Ring.Rings, Catalog, this, Shop, Wallet, Layout, Decor, Time, Tuning, Log);

            // The first frame after loading, in which standing in a ring is no visit.
            Ring.Tick();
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
        private static ItemCatalog CreateCatalog()
        {
            var problems = new List<DataProblem>();
            ItemCatalog catalog = CatalogRules.Build(
                new List<GoodSource> { Good(Noodle, 3, 5, 6, 1), Good(Candy, 1, 2, 12, 2) },
                new List<DecorSource>
                {
                    Item(Stool, 60, 1), Item(Lantern, 150, 2), Item(Rug, 70, 3), Item("decor_old", 10, 4, isOld: true),
                },
                problems);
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
