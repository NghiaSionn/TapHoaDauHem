using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Checkout stories 001 and 002: scanning, progress, paying and the streak.</summary>
    public class CheckoutTests
    {
        private const float Tolerance = 0.001f;

        // AC-CHK-01, 05 and 20: the rhythm, from the moment the customer stands still.
        [Test]
        public void Tick_TwoCustomers_AreServedInTheRhythmOfTheDesign()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Noodle, CustomerRig.Soda);
            Buy(rig, CustomerRig.Candy, CustomerRig.Snack);
            rig.Take();
            double from = rig.Now;
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick(0f);

            rig.Until(() => rig.Customers.WaitingCount == 0);

            string[] events = rig.Take();
            CollectionAssert.AreEqual(
                new[]
                {
                    $"scanned 1 0 noodle @{At(from + 0.2)}", $"scanned 1 1 soda @{At(from + 0.4)}",
                    $"paid 1 15 added 15 streak 1 @{At(from + 0.55)}",
                },
                events.Take(3));
            StringAssert.StartsWith("paid 2 8 added 8 streak 2 @", events[5]);
            Assert.AreEqual(from + 0.55 + 1.08, rig.Now, 0.051);
            Assert.AreEqual(60 + 15 + 8, rig.Wallet.Balance);
        }

        // AC-CHK-02: each unit is a sale of its own, and the shelves know that they are gone.
        [Test]
        public void Pay_ThreeUnits_AddsThePriceOfEach()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Noodle, CustomerRig.Soda, CustomerRig.Candy);
            var changes = new List<(int, MoneyReason)>();
            rig.Wallet.BalanceChanged += change => changes.Add((change.Delta, change.Reason));

            Serve(rig);

            CollectionAssert.AreEqual(
                new[] { (5, MoneyReason.Sale), (10, MoneyReason.Sale), (2, MoneyReason.Sale) }, changes);
            Assert.AreEqual("paid 1 17 added 17 streak 1", WithoutTime(rig.Take("paid").Single()));
            Assert.IsTrue(rig.Shelves.All.All(shelf => shelf.Held == 0));
            Assert.AreEqual(3, rig.All[0].BagCount);
            Assert.IsEmpty(rig.All[0].Hand);
        }

        // AC-CHK-03, 07, 18 and 19
        [Test]
        public void Tick_ShopkeeperLeaves_ProgressWaits()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Noodle, CustomerRig.Soda, CustomerRig.Candy);
            Assert.IsFalse(rig.Checkout.IsServing);
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick(0f);
            rig.Run(0.3);
            Assert.AreEqual(0.4f, Disc(rig), Tolerance);
            Assert.IsTrue(rig.Checkout.IsServing);
            Assert.AreEqual(1, rig.Take("scanned").Length);

            rig.Shopkeeper.Position = CustomerRig.Away;
            rig.Tick(0f);
            rig.Run(5);
            Assert.AreEqual(0f, Disc(rig));
            Assert.IsFalse(rig.Checkout.IsServing);
            Assert.IsEmpty(rig.Take("scanned"));

            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick();
            Assert.AreEqual(0.4f, Disc(rig), Tolerance);
            rig.Run(0.05);
            Assert.IsEmpty(rig.Take("scanned"));
            rig.Run(0.05);
            StringAssert.StartsWith("scanned 1 1 soda", rig.Take("scanned").Single());
        }

        // AC-CHK-15
        [Test]
        public void Tick_ShopkeeperLeavesBeforeThePayment_WaitsForTheRest()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Noodle, CustomerRig.Soda);
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick(0f);
            rig.Run(0.45);
            Assert.IsTrue(rig.Checkout.IsServing);

            rig.Shopkeeper.Position = CustomerRig.Away;
            rig.Tick(0f);
            rig.Run(3);
            Assert.AreEqual(60, rig.Wallet.Balance);
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick(0f);
            rig.Run(0.05);
            Assert.AreEqual(60, rig.Wallet.Balance);
            rig.Run(0.05);

            Assert.AreEqual(75, rig.Wallet.Balance);
        }

        // AC-CHK-12, the half of the rules.
        [Test]
        public void Tick_DecorateInBetween_GoesOnFromTheSamePoint()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Noodle, CustomerRig.Soda);
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick(0f);
            rig.Run(0.3);
            rig.Take();

            rig.Decorate(() =>
            {
                Assert.IsFalse(rig.Checkout.IsServing);
                Assert.AreEqual(0f, Disc(rig));
            });
            rig.Until(() => rig.Take("scanned").Length > 0);

            Assert.AreEqual(0.3f / 0.55f + 0.1f / 0.55f, Disc(rig), Tolerance);
        }

        // AC-CHK-06 and 16
        [Test]
        public void Tick_CustomerIsStillWalking_NothingIsScanned()
        {
            var rig = new CustomerRig(isAtCounter: true);
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);

            rig.Until(() =>
            {
                Assert.AreEqual(0f, Disc(rig));
                Assert.IsFalse(rig.Checkout.IsServing);
                return rig.Customers.WaitingCount == 1;
            });
            rig.Until(() => rig.Customers.TryGetReady(out _));
            double from = rig.Clock.GameTime;
            Assert.AreEqual(0f, Disc(rig));
            rig.Until(() => customer.BagCount == 1);

            Assert.AreEqual(0.2, rig.Clock.GameTime - from, Tolerance);
        }

        // Core rule 6: the disc is full for one frame.
        [Test]
        public void Pay_Disc_IsFullForOneFrame()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Noodle);
            Serve(rig);

            Assert.AreEqual(1f, Disc(rig));
            Assert.IsFalse(rig.Checkout.IsServing);
            rig.Tick();
            Assert.AreEqual(0f, Disc(rig));
        }

        // One slow frame does all of it, and nothing twice.
        [Test]
        public void Tick_OneLongFrame_ScansEverythingAndPaysOnce()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Noodle, CustomerRig.Soda);
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick(0f);

            rig.Tick(5f);

            Assert.AreEqual(2, rig.Shelves.All.Sum(shelf => 12 - shelf.OnShelf));
            Assert.AreEqual(75, rig.Wallet.Balance);
            Assert.AreEqual(0, rig.Customers.WaitingCount);
        }

        // AC-CHK-08 and 21
        [TestCase(1.2, 2)]
        [TestCase(1.5, 2)]
        [TestCase(1.51, 1)]
        [TestCase(2, 1)]
        public void Pay_TimeSinceTheLast_DecidesTheStreak(double gap, int streak)
        {
            var desk = new Desk();
            Assert.AreEqual(1, desk.Pay());

            Assert.AreEqual(streak, desk.Pay(gap));
            Assert.AreEqual(streak + 1, desk.Pay(1));
            Assert.AreEqual(1, desk.Pay(60));
        }

        // AC-CHK-08, second half: only the game time counts.
        [Test]
        public void Pay_ClockStandsStillInBetween_TheStreakGoesOn()
        {
            var desk = new Desk();
            desk.Pay();
            desk.Rig.Clock.AddPause(PauseReason.Decor);
            desk.Tick(10);
            desk.Rig.Clock.RemovePause(PauseReason.Decor);

            Assert.AreEqual(2, desk.Pay(1.2));
        }

        // AC-CHK-10
        [Test]
        public void Pay_OneUnitIsRefused_PaysTheOther()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Soda, CustomerRig.Noodle);
            rig.Customers.TryGetReady(out ReadyCustomer ready);
            rig.Shelves.MarkSold(ready.Tickets[0]);

            Serve(rig);

            Assert.AreEqual(65, rig.Wallet.Balance);
            Assert.AreEqual("paid 1 5 added 5 streak 1", WithoutTime(rig.Take("paid").Single()));
            Assert.IsNotEmpty(rig.Log.Errors);
        }

        // AC-CHK-11: nothing could be sold, so there is no payment, but the customer goes home.
        [Test]
        public void Pay_EveryUnitIsRefused_CustomerLeavesWithoutAPayment()
        {
            var desk = new Desk();
            Assert.AreEqual(1, desk.Pay());
            int completed = desk.Queue.Completed;
            desk.Shelves.IsRefusing = true;

            desk.Pay(0.5);

            Assert.AreEqual(completed + 1, desk.Queue.Completed);
            Assert.AreEqual(1, desk.Payments);
            Assert.AreEqual(65, desk.Rig.Wallet.Balance);
            desk.Shelves.IsRefusing = false;
            Assert.AreEqual(2, desk.Pay(0.5), "The streak goes on over it");
        }

        // AC-CHK-17
        [Test]
        public void Tick_CustomerDisappears_ProgressIsGone()
        {
            var desk = new Desk();
            desk.Queue.Ready = desk.Customer(1, units: 2);
            desk.Tick(0);
            desk.Tick(0.3);
            Assert.AreEqual(0.3f / 0.55f, Disc(desk.Rig), Tolerance);

            desk.Queue.Ready = null;
            desk.Tick(0.05);
            Assert.AreEqual(0f, Disc(desk.Rig));
            Assert.AreEqual(2, desk.Rig.Shelves.All[0].Held, "Nothing was sold");
            Assert.IsFalse(desk.Checkout.IsServing);

            desk.Queue.Ready = desk.Customer(2);
            desk.Tick(0);
            desk.Tick(0.1);
            Assert.AreEqual(0.1f / 0.35f, Disc(desk.Rig), Tolerance);
            Assert.AreEqual(0, desk.Payments);
            Assert.AreEqual(60, desk.Rig.Wallet.Balance);
        }

        // Edge case: the wallet is full.
        [Test]
        public void Pay_WalletIsFull_StillCountsAsPaid()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Soda);
            rig.Wallet.Add(Wallet.MaxBalance - 60 - 3, MoneyReason.Sale);

            Serve(rig);

            Assert.AreEqual("paid 1 10 added 3 streak 1", WithoutTime(rig.Take("paid").Single()));
        }

        // AC-CHK-13, with the real queue.
        [Test]
        public void Tick_FourCustomers_AreGoneInAboutFourSeconds()
        {
            var rig = new CustomerRig();
            for (int i = 0; i < 4; i++) Buy(rig, CustomerRig.Noodle, CustomerRig.Soda);
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick(0f);
            double from = rig.Now;

            rig.Until(() => rig.Customers.WaitingCount == 0);

            Assert.That(rig.Now - from, Is.InRange(3.5, 4.5));
            CollectionAssert.AreEqual(
                new[] { "streak 1", "streak 2", "streak 3", "streak 4" },
                rig.Take("paid").Select(text => text.Substring(text.IndexOf("streak"), 8)));
        }

        // AC-CUS-16 and AC-CHK-04: a customer is not in the save file, so the units are on the shelf again.
        [Test]
        public void Save_WhileACustomerIsServed_NothingWasPaidAndTheShelvesAreFull()
        {
            var rig = new CustomerRig();
            Buy(rig, CustomerRig.Noodle, CustomerRig.Noodle, CustomerRig.Soda);
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Tick(0f);
            rig.Until(() => rig.Take("scanned 1 2").Length > 0);
            string shelves = rig.Shelves.Capture(), wallet = rig.Wallet.Capture();

            var next = new CustomerRig(stock: 0);
            Assert.IsTrue(next.Shelves.TryRestore(shelves, new LoadReport()));
            Assert.IsTrue(next.Wallet.TryRestore(wallet, new LoadReport()));

            Assert.AreEqual(60, next.Wallet.Balance);
            Assert.IsTrue(next.Shelves.All.All(shelf => shelf.OnShelf == 12 && shelf.Held == 0));
            Assert.IsEmpty(next.All);
        }

        // ADR-0009: every unit is on a shelf, in a hand or sold, and each sold one was paid for.
        [Test]
        public void Tick_HalfAnHourOfSales_NoUnitAndNoMoneyIsLost([Values(1, 2, 3)] int seed)
        {
            var rig = new CustomerRig(
                random: new SeededRandom(seed), tuning: CustomerRig.Numbers(gapMin: 1f, gapMax: 3f));
            var random = new Random(seed);
            int stocked = 48, paid = 0, customers = 0;
            rig.Checkout.Paid += e =>
            {
                paid += e.Added;
                customers++;
            };
            for (int i = 0; i < 18000; i++)
            {
                if (random.Next(40) == 0)
                {
                    rig.Shopkeeper.Position = random.Next(3) == 0 ? CustomerRig.Away : CustomerRig.CounterSpot;
                }

                ShelfInfo shelf = rig.Shelves.All[random.Next(4)];
                if (random.Next(20) == 0 && rig.Shelves.TryStock(shelf.Id, shelf.GoodId, 3, out _)) stocked++;
                rig.Tick(0.1f);
            }

            int here = rig.Shelves.All.Sum(shelf => shelf.OnShelf + shelf.Held);
            Assert.AreEqual(60 + paid, rig.Wallet.Balance);
            Assert.Greater(customers, 200);
            Assert.AreEqual(rig.All.Sum(customer => customer.Hand.Count + customer.BagCount) - PaidUnitsHere(rig),
                rig.Shelves.All.Sum(shelf => shelf.Held));
            int sold = stocked - here;
            Assert.That(paid, Is.InRange(sold * 2, sold * 10));
            Assert.IsEmpty(rig.Log.Errors);
        }

        // Those on their way home keep the bag, but the shelves have forgotten its units.
        private static int PaidUnitsHere(CustomerRig rig) => rig.All
            .Where(customer => customer.Hand.Count == 0).Sum(customer => customer.BagCount)
            - (rig.Customers.TryGetReady(out ReadyCustomer ready)
                ? rig.All.Where(customer => customer.Id == ready.CustomerId && customer.Hand.Count == 0)
                    .Sum(customer => customer.BagCount)
                : 0);

        // AC-CHK-09
        [TestCase(1, 1f)]
        [TestCase(3, 1.2599f)]
        [TestCase(4, 1.4983f)]
        [TestCase(5, 1.6818f)]
        [TestCase(9, 1.6818f)]
        [TestCase(0, 1f)]
        public void OfPayment_AnyStreak_RisesToTheCap(int streak, float expected) =>
            Assert.AreEqual(expected, PentatonicPitch.OfPayment(streak, 4), Tolerance);

        private static CustomerInfo Buy(CustomerRig rig, params int[] shelves)
        {
            rig.Random.Value = 0.5f;
            CustomerInfo customer = rig.Spawn(shelves.Length, shelves);
            rig.Until(() => customer.Hand.Count == shelves.Length);
            rig.Run(6);
            return customer;
        }

        private static void Serve(CustomerRig rig)
        {
            int waiting = rig.Customers.WaitingCount;
            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Until(() => rig.Customers.WaitingCount < waiting);
        }

        private static float Disc(CustomerRig rig)
        {
            // Diameter 2 x radius x 0.92 x progress (interaction-rings.md, fill_disc).
            return rig.Rings.DiscDiameter(CustomerRig.Counter) / (2f * 0.6f * 0.92f);
        }

        private static string At(double time) => FormattableString.Invariant($"{Math.Round(time, 2):0.##}");

        private static string WithoutTime(string text) => text.Substring(0, text.IndexOf(" @", StringComparison.Ordinal));

        /// <summary>The checkout alone, with customers that are there at once.</summary>
        private sealed class Desk
        {
            private int _lastId;
            private int _streak;

            public Desk()
            {
                Rig.Shopkeeper.Position = CustomerRig.CounterSpot;
                Shelves = new RefusingShelves(Rig.Shelves);
                Checkout = new Checkout(
                    Queue, Shelves, Rig.Rings, CustomerRig.Counter, Rig.Catalog, Rig.Wallet, Rig.Clock, Rig.Saves,
                    Rig.CheckoutNumbers, Rig.Log);
                Checkout.Paid += paid =>
                {
                    Payments++;
                    _streak = paid.Streak;
                };
                Tick(0);
            }

            public CustomerRig Rig { get; } = new CustomerRig();

            public RefusingShelves Shelves { get; }

            public FakeQueue Queue { get; } = new FakeQueue();

            public Checkout Checkout { get; }

            public int Payments { get; private set; }

            public ReadyCustomer Customer(int id, int units = 1)
            {
                var tickets = new Ticket[units];
                for (int i = 0; i < units; i++) Rig.Shelves.TryTake("shelf_noodle", out tickets[i]);
                return new ReadyCustomer(id, tickets, Vector2.Zero);
            }

            public void Tick(double seconds)
            {
                Rig.Clock.Tick((float)seconds);
                Rig.Rings.Tick((float)seconds);
                Checkout.Tick();
            }

            /// <summary>One customer pays exactly this long after the last payment. Returns the streak.</summary>
            public int Pay(double secondsAfterTheLast = 10)
            {
                Tick(secondsAfterTheLast - 0.35);
                Queue.Ready = Customer(++_lastId);
                Tick(0);
                Tick(0.35);
                return _streak;
            }
        }

        private sealed class FakeQueue : ICustomerQueue
        {
            public ReadyCustomer? Ready { get; set; }

            public int Completed { get; private set; }

            public int WaitingCount => Ready == null ? 0 : 1;

            public bool TryGetReady(out ReadyCustomer customer)
            {
                customer = Ready ?? default;
                return Ready != null;
            }

            public void RemoveFromHand(int customerId, Ticket ticket) { }

            public void CompletePayment(int customerId)
            {
                Completed++;
                Ready = null;
            }
        }

        private sealed class RefusingShelves : IShelves
        {
            private readonly IShelves _real;

            public RefusingShelves(IShelves real) => _real = real;

            public bool IsRefusing { get; set; }

            public IReadOnlyList<ShelfInfo> All => _real.All;

            public event Action<ShelfGoodChanged> GoodChanged { add { } remove { } }

            public event Action<ShelfStocked> Stocked { add { } remove { } }

            public event Action<ShelfTaken> Taken { add { } remove { } }

            public event Action<ShelfLevelChanged> LevelChanged { add { } remove { } }

            public event Action<string> Filled { add { } remove { } }

            public event Action<ShelfSlotInfo> ItemLanded { add { } remove { } }

            public event Action<string> FullLanded { add { } remove { } }

            public bool TryStock(string shelfId, string goodId, int unitCost, out int slot) =>
                _real.TryStock(shelfId, goodId, unitCost, out slot);

            public bool TrySetGood(string shelfId, string goodId) => _real.TrySetGood(shelfId, goodId);

            public bool TryTake(string shelfId, out Ticket ticket) => _real.TryTake(shelfId, out ticket);

            public bool MarkSold(Ticket ticket) => !IsRefusing && _real.MarkSold(ticket);

            public bool PutBack(Ticket ticket) => _real.PutBack(ticket);
        }
    }
}
