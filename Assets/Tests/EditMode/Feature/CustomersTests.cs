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
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Customers stories 001 to 003: coming, buying, the queue and strolling.</summary>
    public class CustomersTests
    {
        private const float Tolerance = 0.001f;

        // AC-CUS-01 and 02
        [TestCase(0, 0.5f, 7f)]
        [TestCase(0, 0f, 5f)]
        [TestCase(160, 0.5f, 11.9f)]
        [TestCase(160, 0.25f, 10.2f)]
        public void Tick_NextCustomer_ComesAfterTheGap(double timeOfDay, float random, float gap)
        {
            var rig = new CustomerRig(tuning: CustomerRig.Numbers(), timeOfDay: timeOfDay);
            rig.Random.Value = random;
            rig.Until(() => rig.All.Count == 1);
            double first = rig.Clock.GameTime;

            rig.Until(() => rig.All.Count == 2);

            Assert.AreEqual(gap, rig.Clock.GameTime - first, 0.051);
        }

        // AC-CUS-04
        [Test]
        public void Tick_AfterLoading_TheFirstComesAfterFourSeconds()
        {
            var rig = new CustomerRig(tuning: CustomerRig.Numbers());

            rig.Run(3.95);
            Assert.IsEmpty(rig.All);
            rig.Tick();

            Assert.AreEqual(1, rig.All.Count);
            Assert.AreEqual(new Vector2(8f, -0.2f), rig.All[0].Position);
        }

        // AC-CUS-03
        [Test]
        public void Tick_ShopIsFull_WaitsUntilSomeoneLeaves()
        {
            var rig = new CustomerRig(tuning: CustomerRig.Numbers(gapMin: 1f, gapMax: 1f), stock: 0);
            foreach (int _ in Enumerable.Range(0, 40)) rig.Random.Picks.Enqueue(1);
            int most = 0;
            bool isTakenAtOnce = true;
            int left = 0;
            rig.Customers.CustomerLeft += _ => left++;

            for (int i = 0; i < 2000 && left < 5; i++)
            {
                int before = rig.All.Count, leftBefore = left;
                rig.Random.Picks.Clear();
                rig.Tick();
                most = Math.Max(most, rig.All.Count);
                if (before == 8 && left > leftBefore) isTakenAtOnce &= rig.All.Count == 8;
            }

            Assert.AreEqual(8, most);
            Assert.AreEqual(5, left);
            Assert.IsTrue(isTakenAtOnce);
        }

        [Test]
        public void Spawn_RandomPlace_IsBesideTheAlleyPoint([Values(0f, 0.25f, 1f)] float random)
        {
            var rig = new CustomerRig();
            rig.Random.Value = random;

            CustomerInfo customer = rig.Spawn(1);

            Assert.AreEqual(8f, customer.Position.X, Tolerance);
            Assert.AreEqual(Math.Abs(random * 2f - 1f) * 0.3f, Math.Abs(customer.Position.Y + 0.2f), Tolerance);
        }

        // AC-CUS-05
        [Test]
        public void Tick_AtAShelfWithGoods_TakesAUnitAndStands()
        {
            var rig = new CustomerRig();
            CustomerInfo customer = rig.Spawn(2, CustomerRig.Noodle);

            rig.Until(() => customer.Hand.Count == 1);

            Assert.AreEqual(BoxRig.Noodle, customer.Hand[0].GoodId);
            Assert.AreEqual(rig.Clock.GameTime, customer.LastTakenAt);
            Assert.AreEqual((11, 1), (rig.Shelves.All[0].OnShelf, rig.Shelves.All[0].Held));
            Vector2 place = customer.Position;
            Assert.AreEqual(rig.Shelves.All[0].PickSpot, place);
            rig.Run(0.75);
            Assert.AreEqual(place, customer.Position);
            Assert.AreEqual(1, customer.Hand.Count);
            Assert.AreEqual(0f, customer.FacingDegrees, Tolerance);
        }

        // AC-CUS-22: the second unit from the same shelf, or a new choice.
        [TestCase(0.49f, BoxRig.Noodle)]
        [TestCase(0.51f, BoxRig.Snack)]
        public void Tick_NextUnit_StaysWithHalfAChance(float random, string expected)
        {
            var rig = new CustomerRig();
            CustomerInfo customer = rig.Spawn(2, CustomerRig.Noodle);
            rig.Until(() => customer.Hand.Count == 1);
            rig.Random.Value = random;
            if (random > 0.5f) rig.Random.Picks.Enqueue(CustomerRig.Snack);

            rig.Run(0.8);
            Assert.AreEqual(random < 0.5f ? 2 : 1, customer.Hand.Count);
            rig.Until(() => customer.Hand.Count == 2);

            Assert.AreEqual(expected, customer.Hand[1].GoodId);
        }

        // The shelf in front has just run out: that is no shrug, the customer looks somewhere else.
        [Test]
        public void Tick_ShelfRanOut_ChoosesAgainWithoutAShrug()
        {
            var rig = new CustomerRig();
            rig.SetStock(CustomerRig.Noodle, 1);
            rig.Random.Value = 0f;
            CustomerInfo customer = rig.Spawn(2, CustomerRig.Noodle, CustomerRig.Soda);

            rig.Until(() => customer.Hand.Count == 2);

            Assert.AreEqual(BoxRig.Soda, customer.Hand[1].GoodId);
            Assert.IsEmpty(rig.Take("shrugged"));
        }

        // AC-CUS-06: the pick after the shrug counts only the three shelves that are left.
        [Test]
        public void Tick_EmptyShelf_ShrugsAndNeverComesBackToIt()
        {
            var rig = new CustomerRig();
            rig.SetStock(CustomerRig.Noodle, 0);
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle, 0);

            rig.Until(() => customer.Act == CustomerAct.Shrug);
            double from = rig.Clock.GameTime;
            CollectionAssert.AreEqual(new[] { "shrugged 1 shelf_noodle" }, WithoutTime(rig.Take("shrugged")));
            rig.Until(() => customer.Act == CustomerAct.None);
            Assert.AreEqual(0.9, rig.Clock.GameTime - from, 0.051);
            rig.Tick();
            Assert.IsTrue(customer.IsMoving);
            rig.Until(() => customer.Hand.Count == 1);

            Assert.AreEqual(BoxRig.Soda, customer.Hand[0].GoodId);
        }

        // AC-CUS-07
        [Test]
        public void Tick_NothingToBuy_ShrugsTwiceWavesAndLeaves()
        {
            var rig = new CustomerRig(stock: 0);
            CustomerInfo customer = rig.Spawn(3, CustomerRig.Snack, 0);

            rig.Until(() => customer.Act == CustomerAct.Wave);
            double from = rig.Clock.GameTime;
            rig.Until(() => customer.Act == CustomerAct.None);
            Assert.AreEqual(0.7, rig.Clock.GameTime - from, 0.001);
            Assert.AreEqual(0, rig.Customers.WaitingCount);
            rig.Until(() => rig.All.Count == 0);

            CollectionAssert.AreEqual(
                new[] { "entered 1", "shrugged 1 shelf_snack", "shrugged 1 shelf_noodle", "left 1 without goods" },
                WithoutTime(rig.Take()));
            Assert.AreEqual(60, rig.Wallet.Balance);
        }

        // AC-CUS-08
        [Test]
        public void Tick_OneUnitAndTwoShrugs_GoesToTheQueue()
        {
            var rig = new CustomerRig(stock: 0);
            rig.SetStock(CustomerRig.Candy, 1);
            CustomerInfo customer = rig.Spawn(3, CustomerRig.Candy, CustomerRig.Noodle, 0);

            rig.Until(() => rig.Customers.TryGetReady(out _));

            Assert.AreEqual(1, customer.Hand.Count);
            Assert.AreEqual(2, rig.Take("shrugged").Length);
        }

        [Test]
        public void Tick_OnlyShelfIsEmpty_LeavesInsteadOfLookingForever()
        {
            var rig = new CustomerRig(stock: 0);
            CustomerInfo customer = rig.Spawn(1, 0, 0, 0, 0);
            rig.Tuning.Value = CustomerRig.Numbers(maxCustomers: 0, maxShrugs: 9);

            rig.Until(() => customer.Act == CustomerAct.Wave);

            Assert.AreEqual(4, rig.Take("shrugged").Length);
        }

        // AC-CUS-09
        [Test]
        public void Queue_ThreeCustomers_StandOneBehindTheOther()
        {
            var rig = new CustomerRig();
            CustomerInfo[] customers = { rig.SpawnBuyer(), rig.SpawnBuyer(), rig.SpawnBuyer() };

            for (int i = 0; i < 3; i++)
            {
                Assert.Less(Vector2.Distance(CustomerRig.QueueSpot(i), customers[i].Position), Tolerance);
            }

            Assert.AreEqual(3, rig.Customers.WaitingCount);
            Assert.AreEqual(180f, customers[0].FacingDegrees, 0.1f);
            Assert.AreEqual(270f, customers[1].FacingDegrees, 0.1f);
        }

        // AC-CUS-11
        [Test]
        public void Queue_NobodyServes_WaitsForever()
        {
            var rig = new CustomerRig();
            CustomerInfo customer = rig.SpawnBuyer();
            rig.Take();

            rig.Run(600, 0.5f);

            Assert.AreEqual(CustomerRig.QueueSpot(0), customer.Position);
            Assert.AreEqual(1, customer.Hand.Count);
            Assert.IsEmpty(rig.Take());
        }

        // AC-CUS-10 and 23: A and B stroll, and C is done in the same frame as the payment.
        [Test]
        public void Queue_IsFull_StrollersGetTheNextPlacesInTheirOrder()
        {
            var rig = new CustomerRig();
            CustomerInfo[] first = Enumerable.Range(0, 4).Select(_ => rig.SpawnBuyer()).ToArray();
            CustomerInfo a = rig.SpawnBuyer(), b = rig.SpawnBuyer();
            Assert.AreEqual(4, rig.Customers.WaitingCount);
            Assert.AreEqual(CellKind.Floor, rig.Layout.Layout.KindAt(rig.Layout.Layout.WorldToCell(a.Position)));
            CustomerInfo c = rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => c.Hand.Count == 1);
            rig.Run(0.75);

            rig.Customers.CompletePayment(first[0].Id);
            rig.Tick();

            Assert.AreEqual(4, rig.Customers.WaitingCount);
            rig.Run(8);
            Assert.AreEqual(CustomerRig.QueueSpot(3), a.Position);
            Assert.AreNotEqual(CustomerRig.QueueSpot(3), b.Position);

            rig.Customers.CompletePayment(first[1].Id);
            rig.Run(8);
            Assert.AreEqual(CustomerRig.QueueSpot(3), b.Position);
            Assert.AreEqual(CustomerRig.QueueSpot(2), a.Position);
            rig.Customers.CompletePayment(first[2].Id);
            rig.Run(8);
            Assert.AreEqual(CustomerRig.QueueSpot(3), c.Position);
        }

        // AC-CUS-24
        [Test]
        public void Queue_MovesUpWhileOneIsOnTheWay_ChangesTheGoalAtOnce()
        {
            var rig = new CustomerRig();
            CustomerInfo first = rig.SpawnBuyer();
            CustomerInfo late = rig.Spawn(1, CustomerRig.Candy);
            rig.Until(() => late.Hand.Count == 1);
            rig.Run(1.2);
            Assert.IsTrue(late.IsMoving);

            rig.Customers.CompletePayment(first.Id);
            bool wasAtSpot1 = false;
            rig.Until(() =>
            {
                wasAtSpot1 |= late.Position == CustomerRig.QueueSpot(1);
                return rig.Customers.TryGetReady(out _);
            });

            Assert.IsFalse(wasAtSpot1);
            Assert.AreEqual(CustomerRig.QueueSpot(0), late.Position);
        }

        // AC-CUS-28
        [Test]
        public void RemoveFromHand_FirstUnit_GoesIntoTheBagOnly()
        {
            var rig = new CustomerRig();
            rig.Random.Value = 0f;
            CustomerInfo customer = rig.Spawn(3, CustomerRig.Noodle);
            rig.Until(() => rig.Customers.TryGetReady(out _));
            rig.Customers.TryGetReady(out ReadyCustomer ready);
            Ticket[] tickets = ready.Tickets.ToArray();
            Assert.AreEqual(3, tickets.Length);

            rig.Customers.RemoveFromHand(customer.Id, tickets[0]);

            CollectionAssert.AreEqual(tickets.Skip(1), customer.Hand);
            Assert.AreEqual(1, customer.BagCount);
            CollectionAssert.AreEqual(tickets, ready.Tickets);

            rig.Customers.RemoveFromHand(customer.Id, tickets[0]);
            Assert.AreEqual(1, customer.BagCount);
            Assert.AreEqual(1, rig.Log.Errors.Count);
        }

        // AC-CUS-12, the half of the customers.
        [Test]
        public void CompletePayment_FirstCustomer_StepsAsideHappilyAndLeaves()
        {
            var rig = new CustomerRig();
            CustomerInfo first = rig.SpawnBuyer(), second = rig.SpawnBuyer();
            rig.Take();
            double from = rig.Clock.GameTime;

            rig.Customers.CompletePayment(first.Id);

            Assert.AreEqual(1, rig.Customers.WaitingCount);
            Assert.AreEqual(CustomerAct.Happy, first.Act);
            Assert.IsFalse(rig.Customers.TryGetReady(out _));
            rig.Tick();
            Assert.Less(second.Position.X, CustomerRig.QueueSpot(1).X);
            rig.Run(0.6);
            Assert.AreEqual(CustomerAct.Happy, first.Act);
            Assert.AreEqual(CustomerRig.QueueSpot(0).Y + 0.75f, first.Position.Y, Tolerance);
            Assert.IsTrue(rig.Customers.TryGetReady(out ReadyCustomer ready));
            Assert.AreEqual(second.Id, ready.CustomerId);
            rig.Tick();
            Assert.AreEqual(CustomerAct.None, first.Act);
            Assert.AreEqual(0.7, rig.Clock.GameTime - from, Tolerance);

            rig.Until(() => rig.All.Count == 1);
            CollectionAssert.AreEqual(new[] { "left 1 with goods" }, WithoutTime(rig.Take()));
        }

        [Test]
        public void CompletePayment_AnyoneElse_IsLoggedAndChangesNothing()
        {
            var rig = new CustomerRig();
            rig.Customers.CompletePayment(1);
            rig.SpawnBuyer();
            CustomerInfo second = rig.SpawnBuyer();

            rig.Customers.CompletePayment(second.Id);

            Assert.AreEqual(2, rig.Log.Errors.Count);
            Assert.AreEqual(2, rig.Customers.WaitingCount);
        }

        // AC-CUS-18: a whole day with random customers and a cashier who is always quick.
        [Test]
        public void Tick_WholeDay_BringsAboutThirtyCustomers([Values(1, 2, 3, 4, 5)] int seed)
        {
            var rig = new CustomerRig(random: new SeededRandom(seed), tuning: CustomerRig.Numbers());
            int all = 0, atNight = 0, last = 0, most = 0;
            rig.Run(0);
            for (int i = 0; i < 4800; i++)
            {
                rig.Tick();
                rig.Restock();
                if (rig.Customers.TryGetReady(out ReadyCustomer ready)) rig.Customers.CompletePayment(ready.CustomerId);
                most = Math.Max(most, rig.All.Count);
                int newest = rig.All.Count == 0 ? last : Math.Max(last, rig.All[rig.All.Count - 1].Id);
                if (newest == last) continue;

                last = newest;
                all++;
                if (rig.Now >= 150 && rig.Now < 220) atNight++;
            }

            Assert.That(all, Is.InRange(27, 33));
            Assert.GreaterOrEqual(atNight, 3);
            Assert.Less(most, 8);
        }

        // Every choice goes through the random numbers, so one seed gives one story.
        [Test]
        public void Tick_SameSeed_SameEvents()
        {
            string[] Play(int seed)
            {
                var rig = new CustomerRig(
                    random: new SeededRandom(seed), tuning: CustomerRig.Numbers(), stock: 4, isAtCounter: true);
                rig.Run(120);
                return rig.Take();
            }

            CollectionAssert.AreEqual(Play(3), Play(3));
            CollectionAssert.AreNotEqual(Play(3), Play(4));
        }

        // Core rule 3: customers at one shelf do not stand inside of each other.
        [TestCase(0f, 0.25f)]
        [TestCase(1f, 0.25f)]
        [TestCase(0.5f, 0f)]
        public void Tick_AtTheShelf_StandsBesideThePickSpot(float random, float distance)
        {
            var rig = new CustomerRig();
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);
            rig.Random.Value = random;

            rig.Until(() => customer.Hand.Count == 1);

            Vector2 beside = customer.Position - rig.Shelves.All[0].PickSpot;
            Assert.AreEqual(distance, Math.Abs(beside.X), Tolerance);
            Assert.AreEqual(0f, beside.Y, Tolerance);
        }

        // Core rule 6: a stroller looks at the decor, but does not stand in it.
        [Test]
        public void Queue_IsFull_NobodyStrollsIntoStandingDecor([Range(1, 10)] int seed)
        {
            var rig = new CustomerRig(
                random: new SeededRandom(seed), tuning: CustomerRig.Numbers(gapMin: 1f, gapMax: 1f, heartRadius: 1f));
            rig.Layout.Put(LayoutRig.Lamp, 7, 5);

            rig.Run(90);

            Assert.AreEqual(8, rig.All.Count);
            foreach (CustomerInfo customer in rig.All)
            {
                Assert.IsFalse(customer.IsMoving);
                Assert.IsFalse(rig.Layout.Layout.HasStandingDecor(rig.Layout.Layout.WorldToCell(customer.Position)));
            }
        }

        // AC-CUS-21: nobody ever walks through a shelf or outside of the shop.
        [Test]
        public void Tick_AnyWay_StaysOnWalkableCells()
        {
            var rig = new CustomerRig(random: new SeededRandom(9), tuning: CustomerRig.Numbers(), isAtCounter: true);
            ShopLayout layout = rig.Layout.Layout;
            for (int i = 0; i < 4000; i++)
            {
                rig.Tick();
                foreach (CustomerInfo customer in rig.All)
                {
                    // Here the map ends.
                    if (customer.Position.X >= 8f) continue;

                    Assert.IsTrue(
                        layout.KindAt(layout.WorldToCell(customer.Position)).IsWalkable(), customer.Position.ToString());
                }
            }
        }

        // AC-CUS-17 and 27, the half of the rules.
        [TestCase(PauseReason.Decor)]
        [TestCase(PauseReason.Background)]
        public void Tick_ClockStandsStill_NobodyMoves(PauseReason reason)
        {
            var rig = new CustomerRig();
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);
            rig.Run(1);
            Vector2 place = customer.Position;

            rig.Clock.AddPause(reason);
            rig.Run(30);
            Assert.AreEqual(place, customer.Position);

            rig.Clock.RemovePause(reason);
            rig.Tick();
            Assert.AreEqual(1.6f * CustomerRig.Frame, Vector2.Distance(place, customer.Position), Tolerance);
        }

        [Test]
        public void Tick_NotLoaded_DoesNothing()
        {
            var rig = new CustomerRig(tuning: CustomerRig.Numbers(firstSpawn: 0f), isLoaded: false);

            rig.Run(10);

            Assert.IsEmpty(rig.All);
            Assert.AreEqual(0, rig.Customers.WaitingCount);
            Assert.IsFalse(rig.Customers.TryGetReady(out _));
        }

        // A model is used again: nothing of the last customer may be left.
        [Test]
        public void Spawn_AfterOneLeft_StartsClean()
        {
            var rig = new CustomerRig(isAtCounter: true);
            CustomerInfo first = rig.SpawnBuyer();
            rig.Until(() => rig.All.Count == 0);

            CustomerInfo second = rig.Spawn(1, CustomerRig.Soda);

            Assert.AreSame(first, second);
            Assert.AreEqual((2, 0, 0, CustomerAct.None), (second.Id, second.Hand.Count, second.BagCount, second.Act));
            Assert.AreEqual(CustomerInfo.Never, second.LastTakenAt);
            rig.Until(() => rig.Customers.TryGetReady(out _));
            rig.Customers.TryGetReady(out ReadyCustomer ready);
            Assert.AreEqual(BoxRig.Soda, ready.Tickets.Single().GoodId);
        }

        [Test]
        public void Spawn_ManyCustomers_WearEveryShirtAndDifferInHeight()
        {
            var rig = new CustomerRig(random: new SeededRandom(5), tuning: CustomerRig.Numbers(), isAtCounter: true);
            var looks = new Dictionary<int, (int Shirt, float Height)>();
            for (int i = 0; i < 9600; i++)
            {
                rig.Tick();
                foreach (CustomerInfo customer in rig.All)
                {
                    var look = (customer.ShirtIndex, customer.Height);
                    if (looks.TryGetValue(customer.Id, out var before)) Assert.AreEqual(before, look);
                    looks[customer.Id] = look;
                }
            }

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4 }, looks.Values.Select(look => look.Shirt).Distinct());
            Assert.That(looks.Values.Select(look => look.Height), Is.All.InRange(0.9f, 1f));
            Assert.Greater(looks.Values.Select(look => look.Height).Distinct().Count(), 10);
        }

        private static string[] WithoutTime(string[] events) =>
            events.Select(text => text.Substring(0, text.IndexOf(" @", StringComparison.Ordinal))).ToArray();
    }
}
