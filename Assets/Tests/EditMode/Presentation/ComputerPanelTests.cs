using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Rings;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>computer-panel stories 001 and 002: buying decor, opening, cells, taps, flights and the places.</summary>
    public class ComputerPanelTests
    {
        private const string Noodle = PanelRig.Noodle;
        private const string Stool = PanelRig.Stool;

        // The shop

        [Test]
        public void TryBuy_WithEnough_TakesTheMoneyAndFillsTheTray()
        {
            var rig = new PanelRig(money: 60);

            Assert.AreEqual(DecorBuyResult.Ok, rig.Shop.TryBuy(Stool));

            Assert.AreEqual("bought decor_plastic_stool, balance 0, tray 1", rig.TakeEvents());
            Assert.AreEqual(60, rig.Layout.Tray.Single().PricePaid);
            Assert.AreEqual(60, rig.Wallet.DecorSpent);
        }

        // The cheapest box is candy for 12.
        [TestCase(70, 0, PanelRig.Rug, DecorBuyResult.WouldStrand)]
        [TestCase(82, 0, PanelRig.Rug, DecorBuyResult.Ok)]
        [TestCase(81, 0, PanelRig.Rug, DecorBuyResult.WouldStrand)]
        [TestCase(70, 3, PanelRig.Rug, DecorBuyResult.Ok)]
        [TestCase(50, 0, PanelRig.Rug, DecorBuyResult.NotEnoughMoney)]
        [TestCase(500, 0, "decor_old", DecorBuyResult.Discontinued)]
        [TestCase(500, 0, "decor_nothing", DecorBuyResult.Discontinued)]
        public void CanBuy_EachReason_IsTheFirstThatIsTrue(int money, int stock, string id, DecorBuyResult expected)
        {
            var rig = new PanelRig(money, stock);

            Assert.AreEqual(expected, rig.Shop.CanBuy(id));
            Assert.AreEqual(expected, rig.Shop.TryBuy(id));
            Assert.AreEqual(expected == DecorBuyResult.Ok ? 1 : 0, rig.Layout.Tray.Count);
            Assert.AreEqual(expected == DecorBuyResult.Ok ? money - 70 : money, rig.Wallet.Balance);
        }

        [Test]
        public void CanBuy_WhileLoading_IsNotLoaded() =>
            Assert.AreEqual(DecorBuyResult.NotLoaded, new PanelRig(500, isLoaded: false).Shop.CanBuy(Stool));

        // Placed pieces count too. Too many comes before too little money.
        [Test]
        public void CanBuy_WithTheMostOwned_IsTooMany()
        {
            var rig = new PanelRig(money: 1);
            for (int i = 0; i < 150; i++) Assert.IsTrue(rig.Layout.AddToTray(Stool, 60).Ok);
            Assert.IsTrue(rig.Layout.PlaceFromTray(0, new Cell(2, 4), Facing.Deg0).Ok);

            Assert.AreEqual(DecorBuyResult.TooManyOwned, rig.Shop.CanBuy(Stool));
            rig.Shared.Value = Layout.LayoutRig.Numbers(maxOwnedDecor: 151);
            Assert.AreEqual(DecorBuyResult.NotEnoughMoney, rig.Shop.CanBuy(Stool));
        }

        [Test]
        public void TryBuy_TrayRefuses_GivesTheMoneyBack()
        {
            var rig = new PanelRig(money: 200) { IsTrayBroken = true };
            rig.Open();
            rig.TakeEvents();

            rig.Tap(PanelTab.Decor, Stool);

            Assert.AreEqual("pressed decor_plastic_stool, rejected decor_plastic_stool Failed", rig.TakeEvents());
            Assert.AreEqual(200, rig.Wallet.Balance);
            Assert.AreEqual(0, rig.Wallet.DecorSpent);
            Assert.IsTrue(rig.Log.Errors.Any(e => e.StartsWith("DecorShop")));
            Assert.IsEmpty(rig.Panel.Flights);
        }

        // Opening and closing

        [Test]
        public void Activated_AtTheComputer_OpensTheGoods()
        {
            var rig = new PanelRig();
            Assert.AreEqual(PanelState.Closed, rig.Panel.State);

            rig.Walk(toComputer: true);
            Assert.AreEqual("opened Goods", rig.TakeEvents());
            Assert.AreEqual(PanelState.Opening, rig.Panel.State);
            Assert.IsTrue(rig.Panel.IsOpen);
            Assert.AreEqual(0f, rig.Panel.OpenAmount);
            rig.Tick(0.1);
            Assert.AreEqual(0.5f, rig.Panel.OpenAmount, 0.001f);
            Assert.AreEqual(PanelState.Opening, rig.Panel.State);
            rig.Tick(0.11);
            Assert.AreEqual(PanelState.Open, rig.Panel.State);
        }

        [Test]
        public void Activated_AtAnotherSpot_OpensNothing()
        {
            var rig = new PanelRig();
            rig.Ring.Stand(RingRig.Counter, 0f, frames: 10);
            rig.Ring.Stand(RingRig.Delivery, 0f, frames: 10);

            Assert.AreEqual("", rig.TakeEvents());
        }

        [Test]
        public void Exited_FromTheComputer_Closes()
        {
            var rig = new PanelRig();
            rig.Open();
            rig.TakeEvents();

            rig.Walk(toComputer: false);
            Assert.AreEqual("closed Goods", rig.TakeEvents());
            Assert.AreEqual(PanelState.Closing, rig.Panel.State);
            Assert.IsFalse(rig.Panel.IsOpen);
            rig.Tick(0.16);
            Assert.AreEqual(PanelState.Closed, rig.Panel.State);
            Assert.AreEqual(0f, rig.Panel.OpenAmount);
        }

        [Test]
        public void Close_WhileStandingThere_StaysClosedUntilTheNextVisit()
        {
            var rig = new PanelRig();
            rig.Open();
            rig.Panel.Close();
            rig.Panel.Close();
            Assert.AreEqual("opened Goods, closed Goods", rig.TakeEvents());

            rig.Ring.Tick(100);
            rig.Ring.LockAndUnlock();
            rig.Tick(5);
            Assert.AreEqual("", rig.TakeEvents());

            rig.Walk(toComputer: false);
            rig.Walk(toComputer: true);
            Assert.AreEqual("opened Goods", rig.TakeEvents());
        }

        // Half closed, it goes up from there in half the time.
        [Test]
        public void Activated_WhileClosing_GoesUpFromThere()
        {
            var rig = new PanelRig();
            rig.Open();
            rig.Walk(toComputer: false);
            rig.Tick(0.075);
            Assert.AreEqual(0.5f, rig.Panel.OpenAmount, 0.001f);

            rig.Walk(toComputer: true);
            Assert.AreEqual(0.5f, rig.Panel.OpenAmount, 0.001f);
            rig.Tick(0.05);
            Assert.AreEqual(0.75f, rig.Panel.OpenAmount, 0.001f);
            rig.Tick(0.051);
            Assert.AreEqual(PanelState.Open, rig.Panel.State);
        }

        [Test]
        public void SelectTab_IsKeptForTheNextVisit()
        {
            var rig = new PanelRig();
            rig.Panel.SelectTab(PanelTab.Decor);
            Assert.AreEqual(PanelTab.Goods, rig.Panel.Tab);

            rig.Open();
            rig.Panel.SelectTab(PanelTab.Goods);
            rig.Panel.SelectTab(PanelTab.Decor);
            rig.Walk(toComputer: false);
            rig.Tick(0.2);
            rig.Walk(toComputer: true);

            Assert.AreEqual("opened Goods, tab Decor, closed Decor, opened Decor", rig.TakeEvents());
        }

        // Cells

        [Test]
        public void GetDecor_EachCell_ShowsWhatTheShopSays()
        {
            var rig = new PanelRig(money: 50, stock: 0);
            Assert.AreEqual(3, rig.Panel.DecorCount);
            DecorCell stool = rig.DecorCell(Stool);
            Assert.AreEqual(DecorBuyResult.NotEnoughMoney, stool.Result);
            Assert.AreEqual(50f / 60f, stool.AffordBar, 0.0001f);
            Assert.AreEqual(DecorBuyResult.NotEnoughMoney, rig.DecorCell(PanelRig.Rug).Result);

            rig = new PanelRig(money: 70, stock: 0);
            Assert.AreEqual(DecorBuyResult.WouldStrand, rig.DecorCell(PanelRig.Rug).Result);
            Assert.AreEqual(1f, rig.DecorCell(PanelRig.Rug).AffordBar);
            Assert.AreEqual(1f, rig.DecorCell(Stool).AffordBar);
        }

        [Test]
        public void GetDecor_Owned_CountsPlacedAndTray()
        {
            var rig = new PanelRig();
            rig.Layout.AddToTray(Stool, 60);
            rig.Layout.AddToTray(Stool, 60);
            rig.Layout.PlaceFromTray(0, new Cell(2, 4), Facing.Deg0);

            Assert.AreEqual(2, rig.DecorCell(Stool).Owned);
            Assert.AreEqual(0, rig.DecorCell(PanelRig.Lantern).Owned);
        }

        [Test]
        public void GetGood_FullDoor_CannotBeOrdered()
        {
            var rig = new PanelRig { UsedDoorSlots = 6 };

            Assert.AreEqual(2, rig.Panel.GoodCount);
            Assert.IsTrue(Enumerable.Range(0, 2).All(i => rig.Panel.GetGood(i).Result == OrderResult.DoorFull));
            Assert.AreEqual(6, rig.Panel.UsedDoorSlots);
            Assert.AreEqual(6, rig.Panel.MaxDoorSlots);
            rig.UsedDoorSlots = 5;
            Assert.AreEqual(5, rig.Panel.UsedDoorSlots);
            Assert.AreEqual(Noodle, rig.Panel.GetGood(0).Good.Id);
            Assert.AreEqual(OrderResult.Ok, rig.Panel.GetGood(0).Result);
        }

        // Taps

        [Test]
        public void Tap_ABrightCell_OrdersOnce()
        {
            var rig = new PanelRig(money: 60);
            rig.Open();
            rig.TakeEvents();
            rig.Panel.Press(PanelTab.Goods, Noodle);
            Assert.AreEqual("pressed good_noodle", rig.TakeEvents());
            rig.Panel.Tap(PanelTab.Goods, Noodle);
            rig.Panel.Tap(PanelTab.Goods, Noodle);

            Assert.AreEqual("ordered good_noodle", rig.TakeEvents());
            Assert.AreEqual(2, rig.Panel.UsedDoorSlots);
        }

        [Test]
        public void Tap_ADimCell_SaysWhyWhenTheFingerGoesUp()
        {
            var rig = new PanelRig(money: 10) { UsedDoorSlots = 6 };
            rig.Open();
            rig.TakeEvents();
            rig.Panel.Press(PanelTab.Goods, Noodle);
            Assert.AreEqual("", rig.TakeEvents());
            rig.Panel.Tap(PanelTab.Goods, Noodle);
            Assert.AreEqual("rejected good_noodle DoorFull", rig.TakeEvents());
            Assert.AreEqual(rig.Time.RealTime, rig.Panel.CounterBouncedAt);

            rig.UsedDoorSlots = 0;
            rig.Tick(1);
            rig.Tap(PanelTab.Goods, Noodle);
            Assert.AreEqual("rejected good_noodle NotEnoughMoney", rig.TakeEvents());
            Assert.AreEqual(rig.Time.RealTime - 1, rig.Panel.CounterBouncedAt, 0.001);
            rig.Tap(PanelTab.Decor, Stool);
            Assert.AreEqual("rejected decor_plastic_stool NotEnoughMoney", rig.TakeEvents());
        }

        [TestCase(OrderResult.Discontinued, PanelRejectReason.Discontinued)]
        [TestCase(OrderResult.NotLoaded, PanelRejectReason.Failed)]
        public void Tap_OtherAnswersOfTheDoor_BecomeReasons(OrderResult answer, PanelRejectReason reason)
        {
            var rig = new PanelRig { OrderAnswer = answer };
            rig.Open();
            rig.TakeEvents();
            rig.Tap(PanelTab.Goods, Noodle);

            Assert.AreEqual("rejected good_noodle " + reason, rig.TakeEvents());
            Assert.AreEqual(reason == PanelRejectReason.Failed ? 1 : 0, rig.Log.Errors.Count);
        }

        [TestCase(70, 0, PanelRig.Rug, 150, PanelRejectReason.WouldStrand)]
        [TestCase(500, 0, PanelRig.Rug, 0, PanelRejectReason.TooManyOwned)]
        [TestCase(500, 0, "decor_old", 150, PanelRejectReason.Discontinued)]
        public void Tap_OtherAnswersOfTheShop_BecomeReasons(
            int money, int stock, string id, int most, PanelRejectReason reason)
        {
            var rig = new PanelRig(money, stock);
            rig.Shared.Value = Layout.LayoutRig.Numbers(maxOwnedDecor: most);
            rig.Open();
            rig.TakeEvents();
            rig.Tap(PanelTab.Decor, id);

            Assert.AreEqual($"rejected {id} {reason}", rig.TakeEvents());
            Assert.AreEqual(money, rig.Wallet.Balance);
        }

        [Test]
        public void Tap_WhilePanelIsNotOpen_BuysNothing()
        {
            var rig = new PanelRig(money: 500);
            rig.Tap(PanelTab.Goods, Noodle);
            rig.Walk(toComputer: true);
            rig.TakeEvents();
            rig.Panel.Press(PanelTab.Goods, Noodle);
            rig.Tick(0.3);
            rig.Panel.Tap(PanelTab.Goods, Noodle);
            Assert.AreEqual("", rig.TakeEvents(), "The finger came down while it was opening");

            rig.Panel.Press(PanelTab.Decor, Stool);
            rig.Panel.Close();
            rig.TakeEvents();
            rig.Panel.Tap(PanelTab.Decor, Stool);
            rig.Tap(PanelTab.Decor, Stool);
            rig.Tap(PanelTab.Goods, Noodle);
            Assert.AreEqual("", rig.TakeEvents());
            Assert.AreEqual(500, rig.Wallet.Balance);
        }

        [Test]
        public void Tap_ANotPressedCell_BuysNothing()
        {
            var rig = new PanelRig(money: 500);
            rig.Open();
            rig.Panel.Press(PanelTab.Decor, Stool);
            rig.TakeEvents();
            rig.Panel.Tap(PanelTab.Decor, PanelRig.Rug);
            rig.Panel.Tap(PanelTab.Decor, Stool);
            rig.Panel.Press(PanelTab.Decor, Stool);
            rig.TakeEvents();
            rig.Panel.Tap(PanelTab.Goods, Stool);
            rig.Panel.Press(PanelTab.Decor, Stool);
            rig.Panel.SelectTab(PanelTab.Decor);
            rig.TakeEvents();
            rig.Panel.Tap(PanelTab.Decor, Stool);

            Assert.AreEqual("", rig.TakeEvents());
        }

        // AC-PNL-09. The other cells stay awake.
        [Test]
        public void Tap_TheSameDecorTooSoon_BuysOnce()
        {
            var rig = new PanelRig(money: 200);
            rig.Open();
            rig.Tap(PanelTab.Decor, Stool);
            rig.Tick(0.2);
            rig.TakeEvents();
            rig.Tap(PanelTab.Decor, Stool);
            Assert.AreEqual("", rig.TakeEvents());
            rig.Panel.Press(PanelTab.Decor, Stool);
            rig.Tick(0.21);
            rig.TakeEvents();
            rig.Panel.Tap(PanelTab.Decor, Stool);
            Assert.AreEqual("", rig.TakeEvents(), "The finger came down too soon");

            rig.Tap(PanelTab.Decor, Stool);
            Assert.AreEqual(
                "pressed decor_plastic_stool, bought decor_plastic_stool, balance 80, tray 2", rig.TakeEvents());
            rig.Tap(PanelTab.Decor, PanelRig.Rug);
            Assert.AreEqual("pressed decor_rug, bought decor_rug, balance 10, tray 3", rig.TakeEvents());
        }

        // Flights

        [Test]
        public void Flights_EachReachesTheButtonOnce()
        {
            var rig = new PanelRig(money: 500);
            rig.Open();
            rig.Tap(PanelTab.Decor, Stool);
            rig.Tick(0.2);
            rig.Tap(PanelTab.Decor, PanelRig.Rug);
            CollectionAssert.AreEqual(new[] { Stool, PanelRig.Rug }, rig.Panel.Flights.Select(f => f.DecorId));
            Assert.AreNotEqual(rig.Panel.Flights[0].Number, rig.Panel.Flights[1].Number);
            rig.TakeEvents();

            // The way goes on when the panel closes.
            rig.Panel.Close();
            rig.TakeEvents();
            rig.Tick(0.26);
            Assert.AreEqual("reached decor_plastic_stool", rig.TakeEvents());
            rig.Tick(1);
            rig.Tick(1);
            Assert.AreEqual("reached decor_rug", rig.TakeEvents());
            Assert.IsEmpty(rig.Panel.Flights);
        }

        [Test]
        public void Flights_WhenDecoratingStarts_AreGoneWithoutArriving()
        {
            var rig = new PanelRig(money: 500);
            rig.Open();
            rig.Tap(PanelTab.Decor, Stool);
            rig.Tick(0.44);
            rig.TakeEvents();
            rig.Decor.Enter();
            rig.Tick(0.02);
            rig.Decor.Exit();
            rig.Tick(1);

            Assert.AreEqual("", rig.TakeEvents());
            Assert.AreEqual(1, rig.Layout.Tray.Count);
        }

        // The places: design/gdd/computer-panel.md, panel_layout

        // 640 x 360 dp: 384 wide, 3 columns, 352 / 3 cells of 104 with 8 between them, and nothing to scroll.
        [TestCase(640f, 360f, 4, true, 384f, 3, 256f, 272f)]
        [TestCase(640f, 360f, 5, false, 384f, 3, 256f, 304f)]
        [TestCase(1024f, 768f, 5, false, 614.4f, 5, 136f, 712f)]
        [TestCase(200f, 360f, 2, false, 120f, 1, 256f, 304f)]
        [TestCase(640f, 360f, 7, false, 384f, 3, 376f, 304f)]
        [TestCase(640f, 360f, 0, false, 384f, 3, 0f, 304f)]
        public void Compute_EachScreen_GivesTheColumns(
            float width, float height, int cells, bool hasCounter, float panelWidth, int columns, float content,
            float view)
        {
            PanelGrid grid = PanelLayout.Compute(new Vector2(width, height), cells, hasCounter, PanelRig.Numbers());

            Assert.AreEqual(panelWidth, grid.Width, 0.01f);
            Assert.AreEqual(columns, grid.Columns);
            Assert.AreEqual(content, grid.ContentHeight, 0.01f);
            Assert.AreEqual(view, grid.ViewHeight, 0.01f);
            Assert.AreEqual(hasCounter ? 88f : 56f, grid.Top);
        }

        [Test]
        public void CellAt_SecondRow_IsCenteredAndUnderTheFirst()
        {
            PanelGrid grid = PanelLayout.Compute(new Vector2(640f, 360f), 5, false, PanelRig.Numbers());

            ScreenRect first = grid.CellAt(0);
            ScreenRect last = grid.CellAt(2);
            Assert.AreEqual(new Vector2(28f, 12f), first.Min);
            Assert.AreEqual(new Vector2(132f, 124f), first.Max);
            Assert.AreEqual(384f - 28f, last.Max.X, 0.001f);
            Assert.AreEqual(new Vector2(140f, 132f), grid.CellAt(4).Min);
        }

        // Packs: design/gdd/unlocks.md

        // AC-PNL-27, with the smaller catalog of the rig.
        [Test]
        public void Tap_PackCell_TurnsItIntoItsGoodsAndMarksTheDecorTab()
        {
            var rig = new PanelRig(money: 200, hasPacks: true);
            rig.Open();
            int goods = rig.Panel.GoodCount;
            int decors = rig.Panel.DecorCount;
            Assert.AreEqual(2, rig.Panel.PackCount);
            Assert.AreEqual(PackResult.Ok, rig.Panel.GetPack(0).Result);
            Assert.AreEqual(1f, rig.Panel.GetPack(0).AffordBar);
            Assert.AreEqual(PackResult.NotEnoughMoney, rig.Panel.GetPack(1).Result);
            Assert.AreEqual(0.5f, rig.Panel.GetPack(1).AffordBar);
            Assert.IsFalse(rig.Panel.HasNewDecor);
            rig.TakeEvents();

            rig.Tap(PanelTab.Goods, PanelRig.CoffeePack);

            Assert.AreEqual("pressed pack_coffee, unlocked pack_coffee, balance 50", rig.TakeEvents());
            Assert.AreEqual(1, rig.Panel.PackCount);
            Assert.AreEqual(goods + 1, rig.Panel.GoodCount);
            Assert.AreEqual(PanelRig.Coffee, rig.Panel.GetGood(goods).Good.Id);
            Assert.IsFalse(rig.Panel.GetGood(goods).HasShelf);
            Assert.IsTrue(rig.Panel.GetGood(0).HasShelf);
            Assert.AreEqual(decors + 1, rig.Panel.DecorCount);
            Assert.IsTrue(rig.Panel.HasNewDecor);
            rig.Panel.SelectTab(PanelTab.Decor);
            Assert.IsFalse(rig.Panel.HasNewDecor);
        }

        // AC-UNL-20: the second tap hits the new goods, or the pack that moved up.
        [TestCase(PanelRig.Coffee)]
        [TestCase(PanelRig.CoffeePack)]
        [TestCase(PanelRig.TetPack)]
        public void Tap_TwiceOnAPack_OpensItAndBuysNothingElse(string second)
        {
            var rig = new PanelRig(money: 1000, hasPacks: true);
            rig.Open();
            rig.TakeEvents();
            rig.Tap(PanelTab.Goods, PanelRig.CoffeePack);
            rig.Tick(0.3);

            rig.Tap(PanelTab.Goods, second);

            Assert.AreEqual("pressed pack_coffee, unlocked pack_coffee, balance 850", rig.TakeEvents());
            rig.Tick(0.2);
            rig.Tap(PanelTab.Goods, PanelRig.Coffee);
            Assert.AreEqual("pressed good_coffee, ordered good_coffee", rig.TakeEvents());
        }

        [TestCase(149, 100, "NotEnoughMoney")]
        [TestCase(150, 0, "WouldStrand")]
        public void Tap_PackThatCannotBeOpened_SaysWhyAndTakesNothing(int money, int stock, string reason)
        {
            var rig = new PanelRig(money, stock, hasPacks: true);
            rig.Open();
            rig.TakeEvents();

            rig.Tap(PanelTab.Goods, PanelRig.CoffeePack);

            Assert.AreEqual("rejected pack_coffee " + reason, rig.TakeEvents());
            Assert.AreEqual(money, rig.Wallet.Balance);
        }
    }
}
