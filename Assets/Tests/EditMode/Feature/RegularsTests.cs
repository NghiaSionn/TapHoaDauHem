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
    /// <summary>Regular customers stories 001 and 002: who comes, where they stop, what they say, and the save file.</summary>
    public class RegularsTests
    {
        private const string Ba = "reg_co_ba", Tu = "reg_chu_tu", Sau = "reg_ong_sau", Ti = "reg_be_ti";
        private const string Lantern = LayoutRig.Lamp, Stool = LayoutRig.Stool;

        private static readonly string[] Everybody = { Ba, Tu, Sau, Ti };

        private readonly ScriptedRandom _random = new ScriptedRandom();
        private readonly List<string> _said = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _random.Picks.Clear();
            _random.Value = 0.5f;
            _said.Clear();
        }

        // AC-REG-01
        [Test]
        public void Spawn_NewShop_TheThirdIsTheFirstRegular()
        {
            CustomerRig rig = CreateRig();

            string[] guests = Enumerable.Range(0, 3).Select(_ => rig.Spawn(1).GuestId).ToArray();

            CollectionAssert.AreEqual(new[] { null, null, Ba }, guests);
            Assert.AreEqual(4, rig.Regulars.Wait);
            Assert.AreEqual(0.97f, rig.All[2].Height);
        }

        // AC-REG-02
        [Test]
        public void Spawn_WhileARegularIsHere_IsOrdinaryUntilThatOneIsGone()
        {
            CustomerRig rig = CreateRig(stock: 0);
            Restore(rig, wait: 1);
            CustomerInfo first = rig.Spawn(1);
            Assert.IsNotNull(first.GuestId);
            string before = first.GuestId;
            foreach (int _ in Enumerable.Range(0, 4)) Assert.IsNull(rig.Spawn(1).GuestId);
            Assert.AreEqual(0, rig.Regulars.Wait);

            int id = first.Id;
            rig.Until(() => rig.All.All(customer => customer.Id != id));
            CustomerInfo next = rig.Spawn(1);

            Assert.IsNotNull(next.GuestId);
            Assert.AreNotEqual(before, next.GuestId);
        }

        // AC-REG-03
        [Test]
        public void Arrive_EqualVisits_NeverTheSameTwiceAndAllOthersCome()
        {
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 100; seed++)
            {
                CustomerRig rig = CreateRig(guestRandom: new SeededRandom(seed));
                Restore(rig, wait: 1, last: Tu, visits: 2);
                seen.Add(rig.Spawn(1).GuestId);
            }

            CollectionAssert.AreEquivalent(new[] { Ba, Sau, Ti }, seen);
        }

        // AC-REG-04
        [Test]
        public void Spawn_WithAndWithoutRegulars_ComeAtTheSameTimeAndWantTheSame()
        {
            CollectionAssert.AreEqual(ReadArrivals(hasRegulars: false), ReadArrivals(hasRegulars: true));
        }

        // AC-REG-05
        [Test]
        public void Enter_FirstVisit_SaysWhoItIsAndGoesStraightToAShelf()
        {
            CustomerRig rig = CreateRig();
            rig.Layout.Put(Lantern, 5, 5);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 0);
            rig.Spawn(1);

            rig.Until(() => rig.Bubble.IsShown);

            CollectionAssert.AreEqual(new[] { "meet_co_ba.0" }, _said);
            Assert.AreEqual("Cô Ba nè!", rig.Bubble.Text);
            Assert.AreEqual(1, rig.Regulars.VisitsOf(Ba));
            Assert.AreEqual(1, rig.Take("entered").Length);
            rig.Run(0.5);
            Assert.IsTrue(rig.All[0].IsMoving);
        }

        // AC-REG-06
        [Test]
        public void Enter_SecondVisit_StopsAtTheNewPieceAndSpeaksOfIt()
        {
            CustomerRig rig = CreateRig();
            int stool = rig.Layout.Put(Stool, 3, 4);
            while (rig.Layout.Piece(stool).HeartsLeft > 0) rig.Layout.Layout.SpendHeart(stool);
            int lantern = rig.Layout.Put(Lantern, 6, 5);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 1);
            CustomerInfo aunt = rig.Spawn(1);

            rig.Until(() => rig.Bubble.IsShown);

            CollectionAssert.AreEqual(new[] { Lantern + ".0" }, _said);
            Vector2 middle = rig.Layout.Layout.CellCenter(rig.Layout.Piece(lantern).Origin);
            Assert.Less(Vector2.Distance(aunt.Position, middle), 1.5f);
            Vector2 place = aunt.Position;
            double start = rig.Now;
            rig.Until(() => aunt.Position != place);
            Assert.AreEqual(3.0, rig.Now - start, 0.11);
            float towards = FloorMath.ToDegrees(middle - place);
            Assert.AreEqual(0f, MathF.IEEERemainder(aunt.FacingDegrees - towards, 360f), 20f);
        }

        // AC-REG-07
        [Test]
        public void Enter_NothingPlaced_SaysHelloAtTheDoor()
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 5, visitsOfSau: 1);
            CustomerInfo old = rig.Spawn(1);
            Assert.AreEqual(Sau, old.GuestId);

            rig.Until(() => rig.Bubble.IsShown);

            CollectionAssert.AreEqual(new[] { "hello_ong_sau.0" }, _said);
            rig.Run(0.3);
            Assert.IsTrue(old.IsMoving);
        }

        [TestCase(0.49f, Lantern + ".0")]
        [TestCase(0.5f, "hello_co_ba.0")]
        public void Enter_OnlyOldDecor_SpeaksOfItHalfOfTheTime(float random, string said)
        {
            CustomerRig rig = CreateRig();
            int lantern = rig.Layout.Put(Lantern, 6, 5);
            while (rig.Layout.Piece(lantern).HeartsLeft > 0) rig.Layout.Layout.SpendHeart(lantern);
            _random.Value = random;
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 1);
            rig.Spawn(1);

            rig.Until(() => rig.Bubble.IsShown);

            CollectionAssert.AreEqual(new[] { said }, _said);
        }

        // Rule 8: the kind that was talked about least, and of that kind the newest piece.
        [Test]
        public void TryGetStop_ManyPieces_TakesTheNewestOfTheKindSaidLeast()
        {
            CustomerRig rig = CreateRig();
            rig.Layout.Put(Stool, 3, 4);
            int newest = rig.Layout.Put(Stool, 5, 5);
            rig.Layout.Put(Lantern, 6, 5);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 1, topics: "{\"id\":\"" + Lantern + "\",\"said\":1}");
            Assert.AreEqual(Ba, rig.Regulars.Arrive(77).Id);

            Assert.IsTrue(rig.Regulars.TryGetStop(77, out GuestStop stop));

            Assert.AreEqual(newest, stop.PlacedDecorId);
        }

        // AC-REG-08
        [Test]
        public void Decorate_ThePieceIsPutAway_TheBubbleGoesAndTheGuestBuys()
        {
            CustomerRig rig = CreateRig();
            int lantern = rig.Layout.Put(Lantern, 6, 5);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 1);
            CustomerInfo aunt = rig.Spawn(1);
            rig.Until(() => rig.Bubble.IsShown);

            rig.Decorate(() => rig.Layout.Layout.Stow(lantern));

            Assert.IsFalse(rig.Bubble.IsShown);
            rig.Run(0.2);
            Assert.IsTrue(aunt.IsMoving);
            rig.Until(() => aunt.Hand.Count == 1);
        }

        [Test]
        public void Decorate_ThePieceMovesOnTheWay_TheLineIsNeverSaid()
        {
            CustomerRig rig = CreateRig();
            int lantern = rig.Layout.Put(Lantern, 6, 5);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 1);
            CustomerInfo aunt = rig.Spawn(1);
            rig.Until(() => rig.Take("entered").Length == 1);
            rig.Run(0.2);

            rig.Decorate(() => rig.Layout.Layout.Move(lantern, new Cell(3, 4), Facing.Deg0));
            rig.Until(() => aunt.Hand.Count == 1);

            CollectionAssert.DoesNotContain(_said, Lantern + ".0");
        }

        // AC-REG-09
        [Test]
        public void TakeUnit_EvenVisit_SpeaksOfTheGoodsAndSaysNoGoodbye()
        {
            CustomerRig rig = CreateRig(isAtCounter: true, bubbleTime: 0.5f);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 1);
            CustomerInfo aunt = rig.Spawn(1, CustomerRig.Noodle);

            RunUntilGone(rig, aunt);

            CollectionAssert.AreEqual(new[] { "hello_co_ba.0", BoxRig.Noodle + ".0" }, _said);
        }

        // AC-REG-10
        [Test]
        public void Pay_OddVisit_SaysGoodbyeAfterThePaymentAndTakesNoLonger()
        {
            CustomerRig rig = CreateRig(isAtCounter: true, bubbleTime: 0.5f);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 2);
            var paidWith = new List<int>();
            rig.Checkout.Paid += _ => paidWith.Add(_said.Count);

            double regular = TimeAtTheCounter(rig, rig.Spawn(1, CustomerRig.Noodle), out CustomerInfo aunt);
            RunUntilGone(rig, aunt);
            double ordinary = TimeAtTheCounter(rig, rig.Spawn(1, CustomerRig.Noodle), out _);

            CollectionAssert.AreEqual(new[] { "hello_co_ba.0", "bye_co_ba.0" }, _said);
            Assert.AreEqual(1, paidWith[0], "The goodbye comes after the payment");
            Assert.AreEqual(ordinary, regular, 0.001);
        }

        // AC-REG-11
        [Test]
        public void Shrug_Twice_OneLineAtTheFirst()
        {
            CustomerRig rig = CreateRig(stock: 0, bubbleTime: 0.5f);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 2);
            CustomerInfo aunt = rig.Spawn(3, CustomerRig.Noodle, CustomerRig.Noodle);
            int shrugs = 0;
            var saidAt = new List<int>();
            rig.Customers.Shrugged += _ => shrugs++;
            rig.Bubble.Said += said =>
            {
                if (said.Topic == RegularTopics.EmptyShelf) saidAt.Add(shrugs);
            };

            RunUntilGone(rig, aunt);

            Assert.AreEqual(2, shrugs);
            CollectionAssert.AreEqual(new[] { 1 }, saidAt);
        }

        // Rule 14: a line whose moment is over is dropped, not counted, and the turn is still there.
        [Test]
        public void TakeUnit_WhileTheGreetingIsUp_DropsTheLineAndSaysGoodbyeInstead()
        {
            CustomerRig rig = CreateRig(isAtCounter: true, bubbleTime: 7.5f);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 1);
            CustomerInfo aunt = rig.Spawn(1, CustomerRig.Noodle);

            RunUntilGone(rig, aunt);

            CollectionAssert.AreEqual(new[] { "hello_co_ba.0", "bye_co_ba.0" }, _said);
            StringAssert.DoesNotContain(BoxRig.Noodle, rig.Regulars.Capture());
        }

        // AC-REG-12
        [Test]
        public void Hello_FourTimesWithASaveBetween_GoesThroughTheLines()
        {
            CustomerRig rig = CreateRig();
            for (int i = 0; i < 4; i++)
            {
                SayHello(rig, 100 + i);
                if (i != 1) continue;

                string saved = rig.Regulars.Capture();
                rig = CreateRig();
                Assert.IsTrue(rig.Regulars.TryRestore(saved, new LoadReport()));
            }

            CollectionAssert.AreEqual(
                new[] { "hello_co_ba.0", "hello_co_ba.1", "hello_co_ba.2", "hello_co_ba.0" }, _said);
        }

        // AC-REG-13
        [Test]
        public void Load_FileFromBeforeTheRegulars_StartsThemAndKeepsNoCopy()
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 6, last: Tu, visits: 4);
            var save = new SaveRig(rig.Regulars);
            save.Storage.Files[SaveFile.Main] = save.FileText(SaveRig.Money(150));

            save.Start();

            Assert.AreEqual(150, save.Wallet.Balance);
            Assert.IsFalse(save.Storage.Steps.Any(step => step.StartsWith("copy")));
            CollectionAssert.AreEqual(
                new[] { null, null, Ba }, Enumerable.Range(0, 3).Select(_ => rig.Spawn(1).GuestId).ToArray());
        }

        // AC-REG-14
        [Test]
        public void TryRestore_StrangeNumbers_KeepsTheRest()
        {
            CustomerRig rig = CreateRig();
            const string Json = "{\"v\":1,\"wait\":99,\"last\":\"reg_nobody\",\"people\":[{\"id\":\"reg_nobody\",\"visits\":3},"
                + "{\"id\":\"reg_co_ba\",\"visits\":4},{\"id\":\"reg_co_ba\",\"visits\":9}],"
                + "\"topics\":[{\"id\":\"shelf_empty\",\"said\":-2},{\"id\":\"decor_gone\",\"said\":1},"
                + "{\"id\":\"hello_co_ba\",\"said\":2}]}";

            Assert.IsTrue(rig.Regulars.TryRestore(Json, new LoadReport()));

            Assert.AreEqual(6, rig.Regulars.Wait);
            Assert.AreEqual(4, rig.Regulars.VisitsOf(Ba));
            Assert.AreEqual(0, rig.Regulars.VisitsOf("reg_nobody"));
            string saved = rig.Regulars.Capture();
            StringAssert.DoesNotContain("reg_nobody", saved);
            StringAssert.DoesNotContain("decor_gone", saved);
            StringAssert.Contains("{\"id\":\"shelf_empty\",\"said\":0}", saved);
            StringAssert.Contains("{\"id\":\"hello_co_ba\",\"said\":2}", saved);
        }

        [TestCase("")]
        [TestCase("{\"wait\":2}")]
        [TestCase("{\"v\":2,\"wait\":2}")]
        public void TryRestore_BrokenText_ChangesNothing(string json)
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 5, last: Tu, visits: 2);
            string before = rig.Regulars.Capture();

            Assert.IsFalse(rig.Regulars.TryRestore(json, new LoadReport()));

            Assert.AreEqual(before, rig.Regulars.Capture());
        }

        // AC-REG-16
        [Test]
        public void Bubble_DecoratingMeanwhile_HasTheSameTimeLeft()
        {
            CustomerRig rig = CreateRig();
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 1);
            rig.Spawn(1);
            rig.Until(() => rig.Bubble.IsShown);
            rig.Run(1);

            for (int i = 0; i < 5; i++) rig.Decorate(() => { });

            Assert.IsTrue(rig.Bubble.IsShown);
            Assert.AreEqual(2.5, rig.Bubble.EndsAt - rig.Clock.GameTime, 0.001);
            rig.Run(2.5);
            Assert.IsFalse(rig.Bubble.IsShown);
        }

        [Test]
        public void Leave_StillSpeaking_TheBubbleGoesToo()
        {
            CustomerRig rig = CreateRig(isAtCounter: true, bubbleTime: 9f);
            Restore(rig, wait: 1, last: Tu, visits: 5, visitsOfBa: 2);
            CustomerInfo aunt = rig.Spawn(1, CustomerRig.Noodle);

            RunUntilGone(rig, aunt);

            Assert.IsFalse(rig.Bubble.IsShown);
        }

        private CustomerRig CreateRig(
            int stock = 12, IRandom guestRandom = null, bool isAtCounter = false, float bubbleTime = 3.5f,
            CustomerTuning tuning = null, IRandom arrivals = null, bool hasRegulars = true)
        {
            var rig = new CustomerRig(
                stock, isAtCounter: isAtCounter, tuning: tuning, arrivals: arrivals,
                makeRegulars: made => !hasRegulars ? null : new Regulars(
                    Everybody.Select(id => new SpecialGuest(id, 0.97f)).ToList(), CreateLines(), made.Bubble,
                    made.Layout.Layout, LayoutRig.Catalog(), guestRandom ?? _random,
                    new FakeTuned<RegularTuning>(new RegularTuning(4, 6, 3, 3f, 0.5f, bubbleTime)), made.Tuning,
                    made.Layout.Json, made.Log));
            rig.Regulars?.SetNewGame();
            rig.Bubble.Said += said => _said.Add($"{said.Topic}.{said.LineIndex}");
            return rig;
        }

        private static SpeechLines CreateLines()
        {
            var topics = new List<SpeechTopic> { new SpeechTopic(RegularTopics.EmptyShelf, new[] { "Hết rồi hả?", "Sạch ghê." }) };
            foreach (string id in Everybody)
            {
                topics.Add(new SpeechTopic(RegularTopics.Meet(id), new[] { id == Ba ? "Cô Ba nè!" : "Chào nha!" }));
                topics.Add(new SpeechTopic(RegularTopics.Hello(id), new[] { "Ghé chút.", "Tới rồi.", "Đi ngang." }));
                topics.Add(new SpeechTopic(RegularTopics.Bye(id), new[] { "Mai ghé nữa.", "Về nha." }));
            }

            foreach (string id in new[] { Lantern, Stool, BoxRig.Noodle })
            {
                topics.Add(new SpeechTopic(id, new[] { "Đẹp ghê.", "Thích quá.", "Khéo chọn." }));
            }

            return new SpeechLines(topics);
        }

        private static void Restore(
            CustomerRig rig, int wait, string last = "", int visits = 0, int visitsOfBa = -1, int visitsOfSau = -1,
            string topics = "")
        {
            string people = string.Join(",", Everybody.Select(id =>
            {
                int count = id == Ba && visitsOfBa >= 0 ? visitsOfBa : id == Sau && visitsOfSau >= 0 ? visitsOfSau : visits;
                return $"{{\"id\":\"{id}\",\"visits\":{count}}}";
            }));
            string json = $"{{\"v\":1,\"wait\":{wait},\"last\":\"{last}\",\"people\":[{people}],\"topics\":[{topics}]}}";
            Assert.IsTrue(rig.Regulars.TryRestore(json, new LoadReport()));
        }

        private static void RunUntilGone(CustomerRig rig, CustomerInfo customer)
        {
            int id = customer.Id;
            rig.Until(() => rig.All.All(other => other.Id != id));
        }

        private static double TimeAtTheCounter(CustomerRig rig, CustomerInfo customer, out CustomerInfo same)
        {
            same = customer;
            rig.Until(() => rig.Customers.TryGetReady(out _));
            double start = rig.Clock.GameTime;
            rig.Until(() => customer.Act == CustomerAct.Happy);
            return rig.Clock.GameTime - start;
        }

        // Without walking: an older visit of the aunt, by the calls of Customers.
        private static void SayHello(CustomerRig rig, int customerId)
        {
            Restore(rig, 1, Tu, 5, 1, topics: TopicsOf(rig));
            rig.Regulars.Arrive(customerId);
            rig.Regulars.TryGetStop(customerId, out _);
            rig.Regulars.Tick();
            rig.Regulars.Left(customerId);
        }

        private static string TopicsOf(CustomerRig rig)
        {
            string saved = rig.Regulars.Capture();
            int start = saved.IndexOf("\"topics\":[", StringComparison.Ordinal) + 10;
            return saved.Substring(start, saved.LastIndexOf(']') - start);
        }

        private string[] ReadArrivals(bool hasRegulars)
        {
            // Room for everybody, so nobody has to wait for a place.
            var random = new RecordingRandom(new SeededRandom(5));
            CustomerRig rig = CreateRig(
                tuning: CustomerRig.Numbers(gapMin: 9f, gapMax: 14f), arrivals: random,
                guestRandom: new SeededRandom(9), isAtCounter: true, hasRegulars: hasRegulars);
            rig.Layout.Put(Lantern, 6, 5);
            rig.Random.Value = 0.4f;
            var arrivals = new List<string>();
            int last = 0;
            for (int i = 0; i < 20000 && arrivals.Count < 50; i++)
            {
                rig.Tick();
                rig.Restock();
                Assert.Less(rig.All.Count, 8);
                CustomerInfo newest = rig.All.Count == 0 ? null : rig.All[rig.All.Count - 1];
                if (newest == null || newest.Id <= last) continue;

                last = newest.Id;
                arrivals.Add($"{newest.Id} at {rig.Now} from {newest.Position} wants {random.LastPick}");
            }

            Assert.AreEqual(50, arrivals.Count);
            return arrivals.ToArray();
        }

        // The only whole number of an arrival is what the customer wants.
        private sealed class RecordingRandom : IRandom
        {
            private readonly IRandom _inner;

            public RecordingRandom(IRandom inner) => _inner = inner;

            public int LastPick { get; private set; }

            public float Next01() => _inner.Next01();

            public int Range(int minInclusive, int maxExclusive) => LastPick = _inner.Range(minInclusive, maxExclusive);
        }
    }
}
