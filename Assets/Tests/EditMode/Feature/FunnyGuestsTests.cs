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
using TapHoa.Tests.EditMode.Save;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Funny customers story 001: who comes, when the trick is, what they say, and the save file.</summary>
    public class FunnyGuestsTests
    {
        private const string Chicken = "fun_chicken", Lion = "fun_lion", Aunt = "reg_co_ba";

        private static readonly string[] Everybody =
        {
            Chicken, "fun_stilts", "fun_balloons", "fun_pillow", "fun_wardrobe", "fun_umbrella", "fun_bush", Lion,
        };

        private readonly ScriptedRandom _random = new ScriptedRandom();
        private readonly List<string> _said = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _random.Picks.Clear();
            _random.Value = 0.5f;
            _said.Clear();
        }

        // AC-FUN-01
        [Test]
        public void Spawn_NewShop_TheFifteenthIsTheManWithTheHen()
        {
            CustomerRig rig = CreateRig();

            string[] guests = Enumerable.Range(0, 15).Select(_ => rig.Spawn(1).GuestId).ToArray();

            Assert.IsTrue(guests.Take(14).All(id => id == null));
            Assert.AreEqual(Chicken, guests[14]);
            Assert.That(rig.Funny.Wait, Is.InRange(24, 34));
            Assert.AreEqual(0.4f, rig.All[14].Above);
            Assert.AreEqual(0f, rig.All[13].Above);
        }

        // AC-FUN-02
        [Test]
        public void Spawn_BothKindsAreDue_TheFunnyOneGoesFirst()
        {
            CustomerRig rig = CreateRig(hasRegulars: true, isAtCounter: true);
            Restore(rig, wait: 1);
            Assert.IsTrue(rig.Regulars.TryRestore("{\"v\":1,\"wait\":1}", new LoadReport()));

            CustomerInfo funny = rig.Spawn(1);
            CustomerInfo next = rig.Spawn(1);

            Assert.AreEqual(Chicken, funny.GuestId);
            Assert.IsNull(next.GuestId);
            RunUntilGone(rig, funny);
            Assert.AreEqual(Aunt, rig.Spawn(1).GuestId);
        }

        // AC-FUN-02, the other way around: a regular who is still here keeps the turn waiting.
        [Test]
        public void Spawn_ARegularIsHere_TheFunnyOneWaits()
        {
            CustomerRig rig = CreateRig(hasRegulars: true, isAtCounter: true);
            Restore(rig, wait: 2);
            Assert.IsTrue(rig.Regulars.TryRestore("{\"v\":1,\"wait\":1}", new LoadReport()));

            CustomerInfo aunt = rig.Spawn(1);
            Assert.AreEqual(Aunt, aunt.GuestId);
            Assert.IsNull(rig.Spawn(1).GuestId);
            Assert.AreEqual(0, rig.Funny.Wait);

            RunUntilGone(rig, aunt);
            Assert.AreEqual(Chicken, rig.Spawn(1).GuestId);
        }

        // AC-FUN-03
        [Test]
        public void Arrive_EightTimes_ShowsAllEight()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                CustomerRig rig = CreateRig(guestRandom: new SeededRandom(seed));
                var seen = new HashSet<string>();
                for (int id = 1; seen.Count < 8; id++)
                {
                    SpecialGuest guest = rig.Guests.Arrive(id);
                    if (guest == null) continue;

                    rig.Guests.TryGetStop(id, out _);
                    rig.Guests.Left(id);
                    Assert.IsTrue(seen.Add(guest.Id), $"{guest.Id} came twice with seed {seed}");
                }
            }
        }

        // AC-FUN-04
        [Test]
        public void Enter_FirstVisit_DoesTheTrickInTheDoorAndGoesToAShelf()
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 1);
            var shown = new List<int>();
            rig.Funny.TrickShown += shown.Add;
            CustomerInfo guest = rig.Spawn(1);

            rig.Until(() => rig.Bubble.IsShown);

            Vector2 door = rig.Layout.Layout.Anchors.Door;
            Assert.AreEqual(1.5f, Vector2.Distance(door, guest.Position), 0.01f);
            Assert.IsTrue(rig.Layout.Layout.KindAt(rig.Layout.Layout.WorldToCell(guest.Position)).IsWalkable());
            CollectionAssert.AreEqual(new[] { "fun_chicken.0" }, _said);
            CollectionAssert.AreEqual(new[] { guest.Id }, shown);
            Assert.AreEqual(guest.Id, rig.Funny.CustomerId);
            Assert.AreEqual(Trick.Look, rig.Funny.Trick);
            double start = rig.Funny.StartedAt;
            Vector2 stage = guest.Position;
            rig.Until(() => guest.Position != stage);
            Assert.AreEqual(2.5, rig.Clock.GameTime - start, 0.11);
            Assert.AreEqual(0f, MathF.IEEERemainder(guest.FacingDegrees - 180f, 360f), 60f, "Towards the camera");
            rig.Until(() => guest.Hand.Count == 1);
            Assert.AreEqual(1, shown.Count);
        }

        // AC-FUN-05
        [Test]
        public void Pay_FunnyAndOrdinary_TakesTheSameTimeAndMoney()
        {
            CustomerRig rig = CreateRig(isAtCounter: true);
            Restore(rig, wait: 1);

            (double funnySeconds, int funnyMoney) = Sell(rig);
            (double seconds, int money) = Sell(rig);

            Assert.AreEqual(1, rig.Funny.VisitsOf(Chicken));
            Assert.AreEqual(seconds, funnySeconds, 0.001);
            Assert.AreEqual(money, funnyMoney);
        }

        // AC-FUN-06
        [Test]
        public void Wait_AtTheCounter_TheTrickIsThereAtOneSevenAndThirteen()
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 1);
            rig.Spawn(1, CustomerRig.Noodle);
            var shown = new List<int>();
            rig.Until(() => rig.Customers.TryGetReady(out _));
            rig.Funny.TrickShown += shown.Add;
            double start = rig.Now, last = rig.Funny.StartedAt;
            var tricks = new List<double>();

            while (rig.Now < start + 14)
            {
                rig.Tick();
                Assert.IsTrue(rig.Customers.TryGetReady(out _));
                if (rig.Funny.StartedAt == last) continue;

                last = rig.Funny.StartedAt;
                tricks.Add(Math.Round(rig.Now - start));
            }

            CollectionAssert.AreEqual(new[] { 1d, 7d, 13d }, tricks);
            CollectionAssert.IsEmpty(shown, "Without a sound");
            CollectionAssert.AreEqual(new[] { "fun_chicken.0", "fun_chicken.1" }, _said);
        }

        [Test]
        public void Pay_InTheMiddleOfATrick_BreaksItOff()
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 1);
            CustomerInfo guest = rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => rig.Customers.TryGetReady(out _));
            double start = rig.Now;
            rig.Until(() => rig.Now >= start + 1.2);
            double trick = rig.Funny.StartedAt;

            rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            rig.Until(() => guest.Act == CustomerAct.Happy);

            Assert.Less(rig.Funny.StoppedAt, trick + 2.5);
            RunUntilGone(rig, guest);
            Assert.AreEqual(trick, rig.Funny.StartedAt, "No trick after paying");
            CollectionAssert.AreEqual(new[] { "fun_chicken.0", "fun_chicken.1", "fun_chicken.2" }, _said);
            Assert.AreEqual(0, rig.Funny.CustomerId);
        }

        // AC-FUN-08
        [Test]
        public void Enter_ThreeVisits_SaysTheLinesOfTheOddTheEvenAndTheOdd()
        {
            for (int visits = 0; visits < 3; visits++)
            {
                CustomerRig rig = CreateRig(isAtCounter: true);
                Restore(rig, wait: 1, last: Lion, visits: 9, visitsOfChicken: visits);
                RunUntilGone(rig, rig.Spawn(1, CustomerRig.Noodle));
            }

            CollectionAssert.AreEqual(
                new[] { "fun_chicken.0", "fun_chicken.3", "fun_chicken.0" },
                _said.Where(line => line.EndsWith(".0") || line.EndsWith(".3")));
        }

        // AC-FUN-09
        [Test]
        public void Enter_EveryShelfIsEmpty_OnlySaysHello()
        {
            CustomerRig rig = CreateRig(stock: 0, isAtCounter: true);
            Restore(rig, wait: 1);
            int money = rig.Wallet.Balance;

            RunUntilGone(rig, rig.Spawn(3));

            CollectionAssert.AreEqual(new[] { "fun_chicken.0" }, _said);
            Assert.AreEqual(money, rig.Wallet.Balance);
            Assert.AreEqual(1, rig.Funny.VisitsOf(Chicken));
        }

        // Entering and leaving decorate mode sends everybody on their way again.
        [Test]
        public void Decorate_GuestIsFirstInTheQueue_WaitingIsNotStartedAgain()
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 1);
            rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => rig.Customers.TryGetReady(out _));
            rig.Run(4);

            rig.Decorate(() => { });
            rig.Run(4);

            Assert.AreEqual(1, _said.Count(line => line == "fun_chicken.1"));
        }

        // AC-FUN-10
        [Test]
        public void Capture_ThenRestore_KeepsEverything()
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 9, last: "fun_bush", visits: 0, visitsOfChicken: 2);
            string saved = rig.Funny.Capture();
            CustomerRig other = CreateRig();

            Assert.IsTrue(other.Funny.TryRestore(saved, new LoadReport()));

            Assert.AreEqual(9, other.Funny.Wait);
            Assert.AreEqual(2, other.Funny.VisitsOf(Chicken));
            Assert.AreEqual(saved, other.Funny.Capture());
            StringAssert.Contains("\"last\":\"fun_bush\"", saved);
        }

        // AC-FUN-11
        [Test]
        public void Load_FileFromBeforeTheFunnyGuests_StartsThemAndKeepsNoCopy()
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 6);
            var save = new SaveRig(rig.Funny);
            save.Storage.Files[SaveFile.Main] = save.FileText(SaveRig.Money(150));

            save.Start();

            Assert.AreEqual(150, save.Wallet.Balance);
            Assert.IsFalse(save.Storage.Steps.Any(step => step.StartsWith("copy")));
            Assert.AreEqual(15, rig.Funny.Wait);
        }

        [Test]
        public void TryRestore_StrangeNumbers_KeepsTheRest()
        {
            CustomerRig rig = CreateRig();
            const string Json = "{\"v\":1,\"wait\":-4,\"last\":\"fun_nobody\",\"people\":[{\"id\":\"fun_nobody\",\"visits\":3},"
                + "{\"id\":\"fun_lion\",\"visits\":-1},{\"id\":\"fun_chicken\",\"visits\":4},{\"id\":\"fun_chicken\",\"visits\":9}]}";

            Assert.IsTrue(rig.Funny.TryRestore(Json, new LoadReport()));

            Assert.AreEqual(0, rig.Funny.Wait);
            Assert.AreEqual(4, rig.Funny.VisitsOf(Chicken));
            Assert.AreEqual(0, rig.Funny.VisitsOf(Lion));
            StringAssert.DoesNotContain("fun_nobody", rig.Funny.Capture());
            Assert.IsTrue(rig.Funny.TryRestore("{\"v\":1,\"wait\":99}", new LoadReport()));
            Assert.AreEqual(34, rig.Funny.Wait);
        }

        [TestCase("")]
        [TestCase("{\"wait\":2}")]
        [TestCase("{\"v\":2,\"wait\":2}")]
        public void TryRestore_BrokenText_ChangesNothing(string json)
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 5, last: Lion, visits: 2);
            string before = rig.Funny.Capture();

            Assert.IsFalse(rig.Funny.TryRestore(json, new LoadReport()));

            Assert.AreEqual(before, rig.Funny.Capture());
        }

        private CustomerRig CreateRig(
            int stock = 12, IRandom guestRandom = null, bool isAtCounter = false, bool hasRegulars = false)
        {
            var speech = new FakeTuned<RegularTuning>(new RegularTuning(4, 6, 3, 3f, 0.5f, 1f));
            var rig = new CustomerRig(
                stock, isAtCounter: isAtCounter,
                makeRegulars: made => !hasRegulars ? null : new Regulars(
                    new[] { new SpecialGuest(Aunt, 1f), new SpecialGuest("reg_b", 1f) },
                    new SpeechLines(Array.Empty<SpeechTopic>()), made.Bubble, made.Layout.Layout, LayoutRig.Catalog(),
                    _random, speech, made.Tuning, made.Layout.Json, made.Log),
                makeFunny: made => new FunnyGuests(
                    Everybody.Select((id, i) => new FunnyGuest(
                        new SpecialGuest(id, 1f, 0.4f), (Trick)i,
                        Enumerable.Range(0, FunnyGuest.LineCount).Select(line => $"{id} {line}").ToArray())).ToList(),
                    made.Bubble, made.Layout.Layout, made.Clock, guestRandom ?? _random,
                    new FakeTuned<FunnyTuning>(new FunnyTuning(24, 34, 15, 2.5f, 6f, 1.5f)), speech, made.Layout.Json,
                    made.Log));
            rig.Regulars?.SetNewGame();
            rig.Funny.SetNewGame();
            rig.Bubble.Said += said => _said.Add($"{said.Topic}.{said.LineIndex}");
            return rig;
        }

        private static void Restore(
            CustomerRig rig, int wait, string last = "", int visits = 0, int visitsOfChicken = 0)
        {
            string people = string.Join(",", Everybody.Where(id => visits > 0 || id == Chicken && visitsOfChicken > 0)
                .Select(id => $"{{\"id\":\"{id}\",\"visits\":{(id == Chicken ? visitsOfChicken : visits)}}}"));
            string json = $"{{\"v\":1,\"wait\":{wait},\"last\":\"{last}\",\"people\":[{people}]}}";
            Assert.IsTrue(rig.Funny.TryRestore(json, new LoadReport()));
        }

        private static void RunUntilGone(CustomerRig rig, CustomerInfo customer)
        {
            int id = customer.Id;
            rig.Until(() => rig.All.All(other => other.Id != id));
        }

        // One customer with one packet of noodles: seconds from ready to paid, and the money.
        private static (double Seconds, int Money) Sell(CustomerRig rig)
        {
            int before = rig.Wallet.Balance;
            CustomerInfo customer = rig.Spawn(1, CustomerRig.Noodle);
            rig.Until(() => rig.Customers.TryGetReady(out _));
            double start = rig.Clock.GameTime;
            rig.Until(() => customer.Act == CustomerAct.Happy);
            double seconds = rig.Clock.GameTime - start;
            RunUntilGone(rig, customer);
            return (seconds, rig.Wallet.Balance - before);
        }
    }
}
