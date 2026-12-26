using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using NVector2 = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>Ordering story 004 and carry-stock story 005: boxes and couriers in the real shop.</summary>
    public class GameRootBoxesTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const string Noodle = "good_noodle";
        private const float Tolerance = 0.001f;

        private int _originalFrameRate;

        // Seconds. The game runs at 30 frames a second.
        private const float ShortestFrame = 0.025f;

        [SetUp]
        public void SetUp() => _originalFrameRate = Application.targetFrameRate;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
            Application.targetFrameRate = _originalFrameRate;
        }

        [UnityTest]
        public IEnumerator Shop_FirstTime_HasABoxOfNoodlesAtTheDoor()
        {
            yield return LoadShop();

            Assert.AreEqual(1, Door().DoorBoxes.Count);
            Assert.AreEqual(1, DoorModels().Length);
            Assert.AreEqual(BoxSpot(0), DoorModels()[0].transform.position);
            Assert.IsEmpty(LooseModels());
            Assert.IsEmpty(Couriers());
        }

        // The whole way of a box: ordered, brought, carried, and on the shelf.
        [UnityTest]
        public IEnumerator Order_ThenCarry_EndsOnTheShelf()
        {
            yield return LoadShop();
            Assert.AreEqual(OrderResult.Ok, Door().TryOrder(Noodle));
            Assert.AreEqual(42, Money().Balance);

            yield return Until(() => Couriers().Length == 1);
            float far = Couriers()[0].position.x;
            yield return Until(() => Door().DoorBoxes.Count == 2);
            Assert.Less(Couriers()[0].position.x, far);
            Assert.AreEqual(2, DoorModels().Length);
            yield return Until(() => Couriers().Length == 0);
            Assert.AreEqual(BoxSpot(1), DoorModels()[1].transform.position);

            // Between the two, where both are in reach.
            Put((BoxSpot(0) + BoxSpot(1)) / 2f);
            yield return Until(() => Hands().Boxes.Count == 2);
            yield return null;
            Assert.IsEmpty(DoorModels());

            // The hands are at the lower end of the arms, and must reach the box in front, not behind.
            foreach (string side in new[] { "Left Arm", "Right Arm" })
            {
                Transform arm = GameObject.Find("Shop/Shopkeeper/Body/" + side).transform;
                Assert.Greater((arm.localRotation * Vector3.down).z, 0.9f, side);
            }

            Assert.AreEqual(2, LooseModels().Length);

            // Nine are there already, so the shelf takes nine of the twelve.
            for (int i = 0; i < 6; i++) Read<Shelves>("_shelves").TryStock(ShelfOf().Id, Noodle, 3, out _);
            Assert.AreEqual(9, ShelfOf().OnShelf);
            Put(ShelfSpot());
            yield return Until(() => Hands().Boxes.Count < 2 && ShelfOf().FreeSpace == 0);

            yield return new WaitForSecondsRealtime(0.7f);
            Assert.AreEqual(3, Hands().Boxes.Single().Count);
            Assert.IsTrue(Hands().Boxes[0].Opened);
            Assert.AreEqual(1, LooseModels().Length);
            Assert.AreEqual(18, ShownOnTheShelf());
        }

        // AC-ORD-11: the second courier comes while the first one is still leaving.
        [UnityTest]
        public IEnumerator Order_TwoSecondsApart_TwoCouriersAtOnce()
        {
            yield return LoadShop();
            Door().TryOrder("good_candy");
            yield return new WaitForSecondsRealtime(2f);
            Door().TryOrder("good_candy");

            yield return Until(() => Couriers().Length == 2);
            Assert.Greater(Vector3.Distance(Couriers()[0].position, Couriers()[1].position), 0.5f);
        }

        // AC-CAR-18
        [UnityTest]
        public IEnumerator Walk_WithTwoBoxes_IsAsFastAsWithNone()
        {
            yield return LoadShop();
            float empty = WalkedDistance();
            yield return HoldTwo();

            Assert.AreEqual(empty, WalkedDistance(), 0.001f);
            Assert.Greater(empty, 1f);
        }

        // AC-CAR-20
        [UnityTest]
        public IEnumerator Hands_TwoFullBoxes_AreAsHighAsTheDesignSays()
        {
            yield return LoadShop();
            yield return HoldTwo();

            // The upper box stands on the lower one, and its upper edge is at 1.35 m.
            BoxModel[] boxes = LooseModels();
            Assert.AreEqual(0.55f, boxes[0].transform.position.y, 0.02f);
            Assert.AreEqual(0.95f, boxes[1].transform.position.y, 0.02f);
            Assert.AreEqual(1.35f, boxes[1].transform.position.y + Lid(boxes[1]).localPosition.y, 0.02f);
        }

        // AC-CAR-25 and 32
        [UnityTest]
        public IEnumerator Fly_ClockStopsOnTheWay_UnitWaitsAndEndsInItsPlace()
        {
            yield return LoadShop();
            ShelfView view = View();
            Put(BoxSpot(0));
            yield return Until(() => Hands().Boxes.Count == 1);
            Put(ShelfSpot());
            yield return Until(() => ShelfOf().OnShelf == 4);
            Transform unit = Unit(view, 3);
            yield return null;
            Assert.IsTrue(unit.gameObject.activeSelf);
            Assert.Greater(Vector3.Distance(view.SlotPosition(3), unit.position), 0.05f);

            Read<GameClock>("_clock").AddPause(PauseReason.Decor);
            yield return null;
            Vector3 waiting = unit.position;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(waiting, unit.position);
            Assert.AreEqual(4, ShelfOf().OnShelf);

            Read<GameClock>("_clock").RemovePause(PauseReason.Decor);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.Less(Vector3.Distance(view.SlotPosition(3), unit.position), Tolerance);
        }

        [UnityTest]
        public IEnumerator Shop_CloseAndReopen_HasTheBoxesBack()
        {
            yield return LoadShop();
            Assert.AreEqual(OrderResult.Ok, Door().TryOrder("good_candy"));
            Put(BoxSpot(0));
            yield return Until(() => Hands().Boxes.Count == 1);
            typeof(GameRoot).GetMethod("OnApplicationPause", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(Root(), new object[] { true });
            string hands = Read<CarryStack>("_carry").Capture(), door = Read<Ordering>("_ordering").Capture();

            yield return SceneManager.UnloadSceneAsync(ShopScene);
            yield return LoadShop();

            Assert.AreEqual(hands, Read<CarryStack>("_carry").Capture());
            Assert.AreEqual(ToMicroseconds(door), ToMicroseconds(Read<Ordering>("_ordering").Capture()));
            Assert.AreEqual(1, LooseModels().Length);
            yield return Until(() => Door().DoorBoxes.Count == 1);
        }

        // The last digit of a time may change in the text of a file.
        private static string ToMicroseconds(string json) => Regex.Replace(json, @"(\.\d{6})\d+", "$1");

        // No money and no goods: the shop opens with a free box.
        [UnityTest]
        public IEnumerator Shop_NothingLeft_GetsAFreeBox()
        {
            yield return LoadShop();
            var wallet = Money();
            wallet.TrySpend(wallet.Balance, MoneyReason.Restock);
            var shelves = Read<Shelves>("_shelves");
            foreach (ShelfInfo shelf in shelves.All)
            {
                while (shelves.TryTake(shelf.Id, out Ticket ticket)) shelves.MarkSold(ticket);
            }

            Door().TryTakeBox(0, out _);
            Read<SaveService>("_saveService").SaveNowBlocking();
            yield return SceneManager.UnloadSceneAsync(ShopScene);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("giving a box of good_candy"));
            yield return LoadShop();

            BoxData gift = Door().DoorBoxes.Single().Box;
            Assert.AreEqual(("good_candy", 12, 0), (gift.GoodId, gift.Count, gift.UnitCost));
        }

        [UnityTest]
        public IEnumerator Frame_WhileBoxesMove_AllocatesNothing()
        {
            yield return LoadShop();
            GameRoot root = Root();
            Action update = Entry(root, "Update"), late = Entry(root, "LateUpdate");
            int landed = 0, flew = 0, picked = 0;
            Door().BoxLanded += _ => landed++;
            Hands().ItemFlew += _ => flew++;
            Hands().BoxPickedUp += _ => picked++;

            // Once through everything first: Unity makes its own wrappers.
            Money().Add(200, MoneyReason.Sale);
            Door().TryOrder("good_soda");
            Put(BoxSpot(0));
            yield return Until(() => Hands().Boxes.Count == 2);
            Put(ShelfSpot());
            yield return Until(() => Hands().Boxes.Count == 1);
            Put(Read<ShelfView[]>("_shelfViews")[1].transform.position);
            yield return Until(() => Hands().Boxes.Count == 0 && Couriers().Length == 0);
            Door().TryOrder("good_soda");
            Door().TryOrder(Noodle);
            yield return Until(() => Couriers().Length == 1);
            landed = flew = picked = 0;
            Put((BoxSpot(0) + BoxSpot(1)) / 2f);

            // Every call below counts the length of this one frame. After a slow frame Unity may make a very short one,
            // and then all the calls together are not long enough for a box to land.
            yield return Until(() => Time.unscaledDeltaTime > ShortestFrame);

            // Calling them again moves the clock on, so the box falls and is picked up in here.
            TestDelegate frame = () => { update(); late(); };
            for (int i = 0; i < 400 && picked < 2; i++)
            {
                Assert.That(frame, Is.Not.AllocatingGCMemory(), $"Frame {i}, {landed} landed, {picked} picked up");
            }

            Assert.AreEqual((2, 2), (landed, picked));

            Put(ShelfSpot());
            yield return null;
            for (int i = 0; i < 60; i++)
            {
                Assert.That(frame, Is.Not.AllocatingGCMemory(), $"Frame {i} at the shelf, {flew} flew");
            }

            Assert.Greater(flew, 0);
        }

        [UnityTest]
        public IEnumerator Destroy_TheRoot_LetsGoOfTheBoxes()
        {
            yield return LoadShop();
            var ordering = Read<Ordering>("_ordering");
            var carry = Read<CarryStack>("_carry");
            BoxModel box = DoorModels()[0];

            Object.DestroyImmediate(Root().gameObject);

            foreach (object owner in new object[] { ordering, carry })
            {
                foreach (EventInfo e in owner.GetType().GetEvents())
                {
                    AssertNoViewListens(owner, e.Name);
                }
            }

            Assert.IsTrue(box != null);
        }

        // Half a second to the left through the empty middle of the shop, with the rules only.
        private static float WalkedDistance()
        {
            var shopkeeper = Read<Shopkeeper>("_shopkeeper");
            FieldInfo stick = typeof(Shopkeeper).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                .Single(field => field.FieldType == typeof(IStickInput));
            object real = stick.GetValue(shopkeeper);
            Put(new Vector3(3f, 0f, -0.8f));
            stick.SetValue(shopkeeper, new HeldStick());
            NVector2 from = shopkeeper.Position;
            for (int i = 0; i < 15; i++) shopkeeper.Tick(1f / 30f);
            stick.SetValue(shopkeeper, real);
            float distance = NVector2.Distance(from, shopkeeper.Position);

            // Standing again, so the second walk starts like the first.
            for (int i = 0; i < 15; i++) shopkeeper.Tick(1f / 30f);
            return distance;
        }

        private static IEnumerator HoldTwo()
        {
            Door().TryOrder("good_candy");
            Put(BoxSpot(0));
            yield return Until(() => Hands().Boxes.Count == 2);

            // By the clock of the game, like the boxes: a slow frame of the computer must not end the wait early.
            double end = Read<GameClock>("_clock").GameTime + 0.4;
            yield return Until(() => Read<GameClock>("_clock").GameTime >= end);
            yield return null;
        }

        // With an end: a wrong rule must not hang the run.
        private static IEnumerator Until(Func<bool> isDone)
        {
            double end = UnityEngine.Time.realtimeSinceStartupAsDouble + 8;
            while (!isDone())
            {
                Assert.Less(UnityEngine.Time.realtimeSinceStartupAsDouble, end, "It never happened");
                yield return null;
            }
        }

        private static void Put(Vector3 place) => typeof(Shopkeeper).GetProperty("Position")
            .SetValue(Read<Shopkeeper>("_shopkeeper"), new NVector2(place.x, place.z));

        private static Vector3 BoxSpot(int slot) => GameObject.Find("Box Spot " + slot).transform.position;

        private static Vector3 ShelfSpot() => View().transform.position;

        private static ShelfView View() => Read<ShelfView[]>("_shelfViews")[0];

        private static ShelfInfo ShelfOf() => Read<Shelves>("_shelves").All[0];

        private static Transform Lid(BoxModel box) => box.transform.Find("Lid");

        private static Transform Unit(ShelfView view, int slot) => view.GetComponentsInChildren<Transform>(true)
            .Single(part => part.name == "Item " + slot);

        private static int ShownOnTheShelf() => View().GetComponentsInChildren<Transform>(false)
            .Count(part => part.name.StartsWith("Item ") && part.name != "Item Template");

        private static BoxModel[] DoorModels() => Models("Door Box ");

        private static BoxModel[] LooseModels() =>
            Models("Loose Box ").OrderBy(box => box.transform.position.y).ToArray();

        private static BoxModel[] Models(string prefix) => Read<BoxesView>("_boxesView")
            .GetComponentsInChildren<BoxModel>(false).Where(box => box.name.StartsWith(prefix)).ToArray();

        private static Transform[] Couriers() => Read<CourierView>("_courierView").transform.Cast<Transform>()
            .Where(part => part.name.StartsWith("Courier ") && part.gameObject.activeSelf).ToArray();

        private static IWallet Money() => (IWallet)typeof(GameRoot)
            .GetProperty("Wallet", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static IOrdering Door() => Read<Ordering>("_ordering");

        private static ICarryStack Hands() => Read<CarryStack>("_carry");

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;

            KeepCustomersAway(Root());
        }

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static T Read<T>(string field) => (T)typeof(GameRoot)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static Action Entry(GameRoot root, string method) => (Action)Delegate.CreateDelegate(
            typeof(Action), root, typeof(GameRoot).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));

        private sealed class HeldStick : IStickInput
        {
            public bool IsHeld => true;

            public NVector2 Direction => new NVector2(-1f, 0f);

            public float Tilt => 1f;
        }
    }
}
