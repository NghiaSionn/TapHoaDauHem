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
using TapHoa.Tests.EditMode.Layout;
using TapHoa.Tests.EditMode.Rings;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>
    /// The real shop with its map, paths, shelves, prices, clock and checkout. The test says when a customer comes and
    /// what that customer wants. A frame runs the systems in the order of GameRoot. Each event is written down as text.
    /// </summary>
    /// <example><code>
    /// var rig = new CustomerRig();
    /// CustomerInfo guest = rig.Spawn(wants: 2, CustomerRig.Noodle);
    /// rig.Until(() => rig.Customers.TryGetReady(out _));
    /// </code></example>
    internal sealed class CustomerRig
    {
        /// <summary>Places in the list of shelves.</summary>
        public const int Noodle = 0, Soda = 1, Snack = 2, Candy = 3;

        public const float Frame = 0.05f;
        public const double Start = 1000;
        public const string Counter = "spot_counter";

        public static readonly Vector2 CounterSpot = new Vector2(-1.2f, -2.6f);
        public static readonly Vector2 Away = new Vector2(3f, -1f);

        private static readonly string[] Goods = { BoxRig.Noodle, BoxRig.Soda, BoxRig.Snack, BoxRig.Candy };

        private static readonly Vector2[] PickSpots =
        {
            new Vector2(-2.9f, 2.1f), new Vector2(-1.2f, 2.1f), new Vector2(0.4f, 2.1f), new Vector2(2.4f, 1.4f),
        };

        private readonly List<string> _events = new List<string>();

        /// <param name="stock">Units on each shelf.</param>
        /// <param name="random">Null for <see cref="Random"/>, which the test writes.</param>
        /// <param name="wanted">Null for goods that nobody wants more than others.</param>
        /// <param name="makeCharm">Null for guests who leave no tip.</param>
        /// <param name="kinds">Null for shelves of wood.</param>
        /// <param name="tuning">Null for a shop where nobody comes until <see cref="Spawn"/>.</param>
        public CustomerRig(
            int stock = 12, IRandom random = null, CustomerTuning tuning = null, double timeOfDay = 0,
            ShopMapSource map = null, bool isLoaded = true, bool isAtCounter = false, IRandom arrivals = null,
            Func<CustomerRig, Regulars> makeRegulars = null, Func<CustomerRig, FunnyGuests> makeFunny = null,
            IShopSize size = null, IItemCatalog wanted = null, Func<CustomerRig, ShopCharm> makeCharm = null,
            IShelfKinds kinds = null)
        {
            Tuning = new FakeTuned<CustomerTuning>(tuning ?? Numbers(maxCustomers: 0, firstSpawn: 0f, gapMin: 0f, gapMax: 0f));
            Layout = new LayoutRig(map);
            Clock = new GameClock(new FakeTuned<ClockTuning>(ClockSamples.Tuning(maxDelta: 1000f)), Layout.Json, Log);
            Clock.TryRestore(ClockSamples.Save(timeOfDay, gameTime: Start), new LoadReport());
            Wallet = new Wallet(Log, new FakeTuned<MoneyTuning>(new MoneyTuning(60)), Layout.Json);
            Wallet.SetNewGame();
            Saves.IsLoaded = true;
            Catalog = BoxRig.CreateCatalog();
            Shelves = new Shelves(
                Goods.Select((good, i) => new ShelfDef(BoxRig.ShelfOf(good), good, PickSpots[i], PickSpots[i])).ToList(),
                Catalog, Clock, Saves, new FakeTuned<ShelfTuning>(new ShelfTuning(12, 6, 3, 3)), Layout.Tuning,
                Layout.Json, Log);
            for (int i = 0; i < Goods.Length; i++) SetStock(i, stock);
            Saves.IsLoaded = isLoaded;

            Shopkeeper.Position = isAtCounter ? CounterSpot : Away;
            Rings = new InteractionRings(
                new List<SpotDef> { new SpotDef(Counter, SpotKind.Counter, CounterSpot) }, Shopkeeper, Clock, Saves,
                new FakeTuned<InteractionTuning>(RingRig.Numbers()), Log);
            Bubble = new SpeechBubble(Clock);
            Regulars = makeRegulars?.Invoke(this);
            Funny = makeFunny?.Invoke(this);
            Guests = new SpecialGuests(new IGuestKind[] { Funny, Regulars }.Where(kind => kind != null).ToArray());
            Customers = new Customers(
                Shelves, Layout.Layout, Layout.Layout, new GridPathfinder(Layout.Layout, Layout.Tuning, Log), Decor,
                wanted ?? LayoutRig.Catalog(), Clock, Saves, random ?? Random, arrivals ?? random ?? Random, 7,
                Guests, Tuning, Log,
                size, kinds);
            Checkout = new Checkout(
                Customers, Shelves, Rings, Counter, Catalog, Wallet, Clock, Saves, CheckoutNumbers, Log,
                makeCharm?.Invoke(this), kinds);

            Customers.CustomerEntered += id => Write($"entered {id}");
            Customers.Shrugged += e => Write($"shrugged {e.CustomerId} {e.ShelfId}");
            Customers.HeartShown += e => Write($"heart {e.CustomerId} for {e.PlacedDecorId}");
            Customers.CustomerLeft += e => Write($"left {e.CustomerId} {(e.Bought ? "with" : "without")} goods");
            Checkout.ItemScanned += e => Write($"scanned {e.CustomerId} {e.Index} {e.GoodId.Substring(5)}");
            Checkout.Paid += e => Write($"paid {e.CustomerId} {e.Total} added {e.Added} streak {e.Streak}");
            if (isLoaded) Tick(0f);
        }

        public LayoutRig Layout { get; }

        public FakeLog Log { get; } = new FakeLog();

        public FakeSaveService Saves { get; } = new FakeSaveService();

        public FakeShopkeeper Shopkeeper { get; } = new FakeShopkeeper();

        public DecorSession Decor { get; } = new DecorSession();

        public ScriptedRandom Random { get; } = new ScriptedRandom();

        public FakeTuned<CustomerTuning> Tuning { get; }

        public FakeTuned<CheckoutTuning> CheckoutNumbers { get; } =
            new FakeTuned<CheckoutTuning>(new CheckoutTuning(0.2f, 0.15f, 1.5f, 4));

        public ItemCatalog Catalog { get; }

        public GameClock Clock { get; }

        public Wallet Wallet { get; }

        public Shelves Shelves { get; }

        public InteractionRings Rings { get; }

        public Customers Customers { get; }

        public Checkout Checkout { get; }

        public SpeechBubble Bubble { get; }

        /// <summary>Null for a shop with ordinary customers only.</summary>
        public Regulars Regulars { get; }

        /// <summary>Null for a shop without funny guests.</summary>
        public FunnyGuests Funny { get; }

        public SpecialGuests Guests { get; }

        public IReadOnlyList<CustomerInfo> All => Customers.All;

        public static CustomerTuning Numbers(
            float gapMin = 5f, float gapMax = 9f, int maxCustomers = 8, float firstSpawn = 4f, int heartsPerVisit = 1,
            float heartRadius = 1.5f, float nightFactor = 1.7f, float walkSpeed = 1.6f, int maxWants = 3,
            float stayChance = 0.5f, int maxShrugs = 2) =>
            new CustomerTuning(
                gapMin, gapMax, nightFactor, maxCustomers, firstSpawn, maxWants, stayChance, 0.8f, 0.9f, maxShrugs,
                walkSpeed, heartRadius, 0.6f, heartsPerVisit, 0.7f, 0.7f, 0.75f, 0.3f, 0.25f, 2f, 360f);

        /// <summary>One frame of the game.</summary>
        public void Tick(float seconds = Frame)
        {
            Clock.Tick(seconds);
            Rings.Tick(seconds);
            Shelves.Tick();
            Customers.Tick();
            Checkout.Tick();
            Regulars?.Tick();
            Funny?.Tick();
        }

        /// <summary>Frames of one length until this much time is over.</summary>
        public void Run(double seconds, float frame = Frame)
        {
            for (int i = (int)Math.Round(seconds / frame); i > 0; i--) Tick(frame);
        }

        /// <summary>Runs frames until something is true. Fails when it does not happen in two minutes.</summary>
        public void Until(Func<bool> isDone)
        {
            for (int i = 0; i < 2400; i++)
            {
                if (isDone()) return;
                Tick();
            }

            throw new InvalidOperationException("It never happened. " + string.Join(", ", _events));
        }

        /// <summary>One customer comes now. The picks are the shelves, counted without those found empty.</summary>
        public CustomerInfo Spawn(int wants, params int[] picks)
        {
            Random.Picks.Enqueue(wants);
            foreach (int pick in picks) Random.Picks.Enqueue(pick);
            Tuning.Value = Numbers(maxCustomers: All.Count + 1, firstSpawn: 0f, gapMin: 0f, gapMax: 0f);
            Tick(0f);
            Tuning.Value = Numbers(maxCustomers: 0, firstSpawn: 0f, gapMin: 0f, gapMax: 0f);
            return All[All.Count - 1];
        }

        /// <summary>A customer who bought one unit and stands in the queue, or strolls when it is full.</summary>
        public CustomerInfo SpawnBuyer(int shelf = Noodle)
        {
            CustomerInfo customer = Spawn(1, shelf);
            Until(() => customer.Hand.Count == 1);
            Run(12);
            return customer;
        }

        public void SetStock(int shelf, int count)
        {
            ShelfInfo info = Shelves.All[shelf];
            while (info.OnShelf < count && Shelves.TryStock(info.Id, info.GoodId, 3, out _)) { }
            while (info.OnShelf > count && Shelves.TryTake(info.Id, out Ticket ticket)) Shelves.MarkSold(ticket);
            if (info.OnShelf != count) throw new InvalidOperationException($"{info.Id} has {info.OnShelf}, not {count}");
        }

        /// <summary>One more unit on each shelf that has room: units in hands keep their room.</summary>
        public void Restock()
        {
            foreach (ShelfInfo shelf in Shelves.All) Shelves.TryStock(shelf.Id, shelf.GoodId, 3, out _);
        }

        /// <summary>The player opens and closes decorating as DecorateMode will do it.</summary>
        public void Decorate(Action change)
        {
            Clock.AddPause(PauseReason.Decor);
            Decor.Enter();
            Run(1);
            change();
            Run(1);
            Clock.RemovePause(PauseReason.Decor);
            Decor.Exit();
        }

        public static Vector2 QueueSpot(int place) => new Vector2(-1.2f + 0.85f * place, -0.6f);

        /// <summary>The events since the last call. A word keeps only those that begin with it.</summary>
        public string[] Take(string word = "")
        {
            string[] events = _events.Where(text => text.StartsWith(word)).ToArray();
            _events.Clear();
            return events;
        }

        public double Now => Math.Round(Clock.GameTime - Start, 3);

        private void Write(string text) =>
            _events.Add(FormattableString.Invariant($"{text} @{Math.Round(Clock.GameTime - Start, 2):0.##}"));
    }
}
