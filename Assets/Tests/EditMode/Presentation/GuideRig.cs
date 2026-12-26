using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Feature;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>
    /// The guide with the real door, hands, shelves and wallet of <see cref="BoxRig"/>. Customers, counter, panel, decor
    /// shop and tray are what the test says. The arrow is read as text, such as "Shelf shelf_noodle", or "" for none.
    /// </summary>
    /// <example><code>
    /// var rig = new GuideRig();
    /// rig.Finish(1, 2);
    /// rig.Run(0.05f);
    /// Assert.AreEqual("Computer", rig.Shown);
    /// </code></example>
    internal sealed class GuideRig
        : ICustomerQueue, ICheckout, IDecorShop, IComputerPanel, IDecorateMode, IShopLayoutRead
    {
        public const string CounterSpot = "spot_counter";
        public const string Stool = "decor_stool";
        public const string Lantern = "decor_lantern";

        private readonly HashSet<string> _buyable = new HashSet<string>();

        public GuideRig(int money = 60, bool isNewGame = false, bool isLoaded = true)
        {
            Box = new BoxRig(money, isLoaded, isNewGame: isNewGame);
            ItemCatalog catalog = BoxRig.CreateCatalog(Decor(Lantern, 150), Decor(Stool, 60));
            var work = new GuideWork(
                Box.Ordering, Box.Carry, Box.Shelves, Box.Swap, this, Box.Rings, Box.Shopkeeper, catalog, this, this,
                Box.Clock, BoxRig.BoxSpots, CounterSpot, Tuning);
            Guide = new GuideProgress(
                work, Box.Carry, Box.Ordering, this, this, this, Session, this, Box.Shopkeeper, Box.Clock, Box.Saves,
                Time, Tuning, Box.Json);
            Guide.SetNewGame();
            Guide.StepDone += Done.Add;
        }

        public BoxRig Box { get; }

        public GuideProgress Guide { get; }

        public DecorSession Session { get; } = new DecorSession();

        public FakeRealTime Time { get; } = new FakeRealTime();

        public FakeTuned<GuideTuning> Tuning { get; } =
            new FakeTuned<GuideTuning>(new GuideTuning(3f, 20f, 8f, 0.8f, 32f, 24f, 0.5f));

        /// <summary>The steps for which the event came, in order.</summary>
        public List<int> Done { get; } = new List<int>();

        public string Shown => Guide.TryGetTarget(out GuideTarget target) ? target.ToString() : "";

        // What the test sets.

        public int WaitingCount { get; set; }

        public bool IsServing { get; set; }

        public bool IsHelperServing => false;

        public bool IsOpen { get; set; }

        public PanelTab Tab { get; set; }

        public int TrayCount { get; set; }

        /// <summary>Says which decor can be bought now.</summary>
        public void Allow(params string[] decorIds)
        {
            _buyable.Clear();
            _buyable.UnionWith(decorIds);
        }

        /// <summary>Loads a save in which these steps, and no others, are done.</summary>
        public void Finish(params int[] steps)
        {
            string flags = string.Join(",", Enumerable.Range(1, 7).Select(i => steps.Contains(i) ? "true" : "false"));
            if (!Guide.TryRestore($"{{\"v\":1,\"done\":[{flags}]}}", new LoadReport()))
                throw new InvalidOperationException("The rig could not set this up");
        }

        public void FinishAll() => Finish(1, 2, 3, 4, 5, 6, 7);

        /// <summary>Frames in the order of GameRoot. The time must be a whole number of frames.</summary>
        public void Run(float seconds = BoxRig.Frame)
        {
            for (int i = (int)Math.Round(seconds / BoxRig.Frame); i > 0; i--)
            {
                Box.Tick();
                Time.RealTime += BoxRig.Frame;
                Guide.Tick(BoxRig.Frame);
            }
        }

        public void Pay() => Paid?.Invoke(default);

        public void Buy() => DecorBought?.Invoke(Stool);

        public void Drop(bool fromTray) => DecorDropped?.Invoke((DecorDroppedInfo)Activator.CreateInstance(
            typeof(DecorDroppedInfo), BindingFlags.Instance | BindingFlags.NonPublic, null,
            new object[] { Stool, 1, fromTray }, null));

        public event Action<PaidInfo> Paid;

        public event Action<string> DecorBought;

        public event Action<DecorDroppedInfo> DecorDropped;

        // What the guide reads.

        DecorBuyResult IDecorShop.CanBuy(string decorId) =>
            _buyable.Contains(decorId) ? DecorBuyResult.Ok : DecorBuyResult.NotEnoughMoney;

        IReadOnlyList<TrayItem> IShopLayoutRead.Tray => new TrayItem[TrayCount];

        private static DecorSource Decor(string id, int price)
        {
            DecorSource decor = CatalogSamples.Decor(id);
            decor.BuyPrice = price;
            return decor;
        }

        // Nothing of the guide asks for the rest.

        PanelState IComputerPanel.State => throw new NotSupportedException();

        void IComputerPanel.Close() => throw new NotSupportedException();

        DecorBuyResult IDecorShop.TryBuy(string decorId) => throw new NotSupportedException();

        bool ICustomerQueue.TryGetReady(out ReadyCustomer customer) => throw new NotSupportedException();

        void ICustomerQueue.RemoveFromHand(int customerId, Ticket ticket) => throw new NotSupportedException();

        void ICustomerQueue.CompletePayment(int customerId) => throw new NotSupportedException();

        event Action<ItemScannedInfo> ICheckout.ItemScanned { add { } remove { } }

        bool IDecorateMode.IsActive => Session.IsActive;

        bool IDecorateMode.TryEnter() => throw new NotSupportedException();

        void IDecorateMode.Exit() => throw new NotSupportedException();

        void IDecorateMode.CancelDrag() => throw new NotSupportedException();

        void IDecorateMode.RotateSelected() => throw new NotSupportedException();

        void IDecorateMode.StowSelected() => throw new NotSupportedException();

        DragPreview IDecorateMode.Preview => default;

        int IDecorateMode.SelectedId => 0;

        float IDecorateMode.TrayScroll => 0f;

        event Action<string> IDecorateMode.ItemLifted { add { } remove { } }

        event Action<DropRejectedInfo> IDecorateMode.DropRejected { add { } remove { } }

        event Action<RotateInfo> IDecorateMode.Rotated { add { } remove { } }

        event Action<string> IDecorateMode.DecorPutAway { add { } remove { } }

        event Action<DecorSoldInfo> IDecorateMode.DecorSold { add { } remove { } }

        int IDecorateMode.SellPrice => 0;

        int IShopLayoutRead.Width => throw new NotSupportedException();

        int IShopLayoutRead.Depth => throw new NotSupportedException();

        IReadOnlyList<PlacedDecor> IShopLayoutRead.Placed => throw new NotSupportedException();

        ShopAnchors IShopLayoutRead.Anchors => throw new NotSupportedException();

        event Action<DecorPlacedInfo> IShopLayoutRead.DecorPlaced { add { } remove { } }

        event Action<DecorMovedInfo> IShopLayoutRead.DecorMoved { add { } remove { } }

        event Action<DecorStowedInfo> IShopLayoutRead.DecorStowed { add { } remove { } }

        event Action<int> IShopLayoutRead.TrayChanged { add { } remove { } }

        event Action<MapChangedInfo> IShopLayoutRead.MapChanged { add { } remove { } }

        CellKind IShopLayoutRead.KindAt(Cell cell) => throw new NotSupportedException();

        bool IShopLayoutRead.HasStandingDecor(Cell cell) => throw new NotSupportedException();

        bool IShopLayoutRead.IsOpen(Cell cell) => throw new NotSupportedException();

        int IShopLayoutRead.PlacedIdAt(Cell cell, DecorLayer layer) => throw new NotSupportedException();

        bool IShopLayoutRead.IsValid(string decorId, Cell origin, Facing facing, int ignorePlacedId) =>
            throw new NotSupportedException();

        Cell IShopLayoutRead.WorldToCell(Vector2 floor) => throw new NotSupportedException();

        Vector2 IShopLayoutRead.CellCenter(Cell cell) => throw new NotSupportedException();

        int IShopLayoutRead.OwnedCount(string decorId) => throw new NotSupportedException();
    }
}
