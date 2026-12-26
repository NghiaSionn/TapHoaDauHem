using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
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
    /// <summary>Customers story 004 and checkout story 003: customers, hands, bags and the till in the real shop.</summary>
    /// <remarks>The frames of these tests have a length of their own, so a minute of the shop takes a second.</remarks>
    public class GameRootCustomersTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const float Frame = 0.05f;
        private const float Tolerance = 0.001f;

        private int _originalFrameRate;
        private Action _step;

        [SetUp]
        public void SetUp() => _originalFrameRate = Application.targetFrameRate;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
            Application.targetFrameRate = _originalFrameRate;
        }

        // A sale from the alley to the wallet.
        [UnityTest]
        public IEnumerator Customer_ComesBuysAndPays_AndTheMoneyIsThere()
        {
            yield return LoadShop();
            PutBehindTheCounter();
            int paid = 0;
            int total = 0;
            CheckoutOf().Paid += e =>
            {
                paid++;
                total += e.Added;
            };
            Assert.IsEmpty(Models());

            Until(() => CustomersOf().All.Count == 1);
            CustomerInfo customer = CustomersOf().All[0];
            CustomerModel model = Models().Single();
            Assert.Less(Vector3.Distance(FloorSpace.ToUnity(customer.Position), model.transform.position), Tolerance);
            Assert.AreEqual(customer.Height * model.Size, model.transform.localScale.y, Tolerance);

            Until(() => customer.Hand.Count > 0);
            Run(0.2f);
            Assert.AreEqual(customer.Hand.Count, UnitsIn(model.Hands).Length);
            Assert.IsFalse(model.Bag.activeSelf);

            Until(() => customer.BagCount > 0);
            Assert.IsTrue(model.Bag.activeSelf);
            Assert.AreEqual(1, UnitsIn(Read<CheckoutView>("_checkoutView").transform).Length, "Hops over the scanner");
            Until(() => paid == 1);
            Transform drawer = GameObject.Find("Till Drawer").transform;
            float closed = drawer.localPosition.z;
            Run(0.15f);
            Assert.Less(drawer.localPosition.z, closed - 0.1f, "The till is open");
            Assert.Greater(model.Body.localPosition.y, 0.05f, "Jumps for joy");
            Assert.Greater(model.RightArm.localEulerAngles.x, 270f, "Holds the bag");
            Assert.IsEmpty(UnitsIn(Read<CheckoutView>("_checkoutView").transform));
            Run(0.4f);
            Assert.AreEqual(closed, drawer.localPosition.z, Tolerance);
            Assert.AreEqual(60 + total, Money().Balance);
        }

        [UnityTest]
        public IEnumerator Customer_EmptyShop_ShrugsWavesAndLeaves()
        {
            yield return LoadShop();
            foreach (ShelfInfo shelf in ShelvesOf().All)
            {
                while (ShelvesOf().TryTake(shelf.Id, out Ticket ticket)) ShelvesOf().MarkSold(ticket);
            }

            Until(() => CustomersOf().All.Count == 1);
            CustomerInfo customer = CustomersOf().All[0];
            CustomerModel model = Models().Single();
            float shoulder = model.LeftArm.localPosition.y;
            Until(() => customer.Act == CustomerAct.Shrug);
            Run(0.45f);
            Assert.Greater(model.LeftArm.localPosition.y, shoulder + 0.05f);
            Assert.AreNotEqual(0f, model.Head.localEulerAngles.z);

            Until(() => customer.Act == CustomerAct.Wave);
            Run(0.35f);
            Assert.Greater(model.RightArm.localEulerAngles.z, 100f);
            Assert.AreEqual(0f, model.LeftArm.localEulerAngles.z, 0.1f);
            int id = customer.Id;
            Until(() => CustomersOf().All.All(other => other.Id != id));
            Assert.AreEqual(CustomersOf().All.Count, Models().Length);
        }

        [UnityTest]
        public IEnumerator SetPerson_CountedThrough_ShowsEachKindOnce()
        {
            yield return LoadShop();
            Until(() => CustomersOf().All.Count == 1);
            CustomerModel model = Models().Single();
            Mesh Head() => model.Head.GetComponentsInChildren<MeshFilter>()
                .First(part => part.sharedMesh.name.StartsWith("char_")).sharedMesh;
            var seen = new HashSet<string>();
            for (int number = 0; number < model.PersonCount; number++)
            {
                model.SetPerson(number);
                string open = Head().name;
                seen.Add(open);
                model.SetFace(FaceMood.Blink);
                Assert.AreEqual(open + "_blink", Head().name);
                model.SetFace(FaceMood.Happy);
                Assert.AreEqual(open + "_happy", Head().name);
                Assert.Greater(model.Size, 0.7f);
            }

            Assert.AreEqual(10, seen.Count);
        }

        [UnityTest]
        public IEnumerator Customer_Walks_SwingsTheLegsAgainstEachOther()
        {
            yield return LoadShop();
            Until(() => CustomersOf().All.Count == 1 && CustomersOf().All[0].IsMoving);
            CustomerModel model = Models().Single();
            float widest = 0f;
            Until(() =>
            {
                float left = Mathf.DeltaAngle(0f, model.LeftLeg.localEulerAngles.x);
                float right = Mathf.DeltaAngle(0f, model.RightLeg.localEulerAngles.x);
                Assert.AreEqual(-left, right, 0.05f);
                widest = Mathf.Max(widest, Mathf.Abs(left));
                return CustomersOf().All.Count > 0 && !CustomersOf().All[0].IsMoving;
            });
            Assert.Greater(widest, 10f);
            Run(0.3f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, model.LeftLeg.localEulerAngles.x), 0.05f);
        }

        [UnityTest]
        public IEnumerator Customer_WalksPastNewDecor_ShowsAHeart()
        {
            yield return LoadShop();
            var layout = Read<ShopLayout>("_layout");
            const string Stool = "decor_plastic_stool";
            Until(() => CustomersOf().All.Count == 1 && CustomersOf().All[0].Position.Y > -3.2f);
            for (int x = 4; x < 12; x++)
            {
                Assert.IsTrue(layout.AddToTray(Stool, 0).Ok);
                layout.PlaceFromTray(layout.Tray.Count - 1, new Cell(x, 7), Facing.Deg0);
            }

            Assert.IsNotEmpty(layout.Placed);

            CustomerInfo customer = CustomersOf().All[0];
            Until(() => customer.HeartShownAt > 0);
            Run(0.2f);

            // The next customer may already be on the way, and may have a heart too.
            SpriteRenderer heart = Models()
                .OrderBy(model => Vector2.Distance(
                    new Vector2(model.transform.position.x, model.transform.position.z),
                    new Vector2(customer.Position.X, customer.Position.Y)))
                .First().Heart;
            Assert.IsTrue(heart.gameObject.activeSelf);
            Assert.Greater(heart.transform.position.y, 1.5f);
            Assert.AreEqual(1f, heart.color.a);
            Run(0.5f);
            Assert.Less(heart.color.a, 1f);
            Run(0.2f);
            Assert.IsFalse(heart.gameObject.activeSelf);
        }

        // AC-EAT-06
        [UnityTest]
        public IEnumerator Eat_GuestWithNoodles_SitsOnTheStoolWithABowl()
        {
            yield return LoadShop();
            PutBehindTheCounter();
            var layout = Read<ShopLayout>("_layout");
            const string Stool = "decor_plastic_stool";
            int placed = 0;
            for (int cell = layout.Width * 4; cell < layout.Width * layout.Depth && placed < 3; cell += 2)
            {
                var place = new Cell(cell % layout.Width, cell / layout.Width);
                if (!layout.IsValid(Stool, place, Facing.Deg0)) continue;

                Assert.IsTrue(layout.AddToTray(Stool, 0).Ok);
                Assert.IsTrue(layout.PlaceFromTray(layout.Tray.Count - 1, place, Facing.Deg0).Ok);
                placed++;
            }

            Assert.AreEqual(3, placed);

            CustomerInfo Eater() => CustomersOf().All.FirstOrDefault(guest => guest.Act == CustomerAct.Eat && guest.HasBowl);
            for (int i = 0; i < 20 && Eater() == null; i++)
            {
                Until(() =>
                {
                    Restock();
                    return CustomersOf().All.Any(guest => guest.Act == CustomerAct.Eat);
                });
                if (Eater() == null) Run(4f);
            }

            CustomerInfo customer = Eater();
            Run(1f);
            CustomerModel model = Models().OrderBy(one => Vector2.Distance(
                new Vector2(one.transform.position.x, one.transform.position.z),
                new Vector2(customer.Position.X, customer.Position.Y))).First();
            Assert.IsTrue(model.Bowl.activeInHierarchy);
            Assert.Less(Mathf.DeltaAngle(0f, model.LeftLeg.localEulerAngles.x), -60f);
            Until(() => customer.Act != CustomerAct.Eat);
            Run(0.1f);
            Assert.IsFalse(model.Bowl.activeInHierarchy);
        }

        // AC-BAS-06
        [UnityTest]
        public IEnumerator Basket_GuestTakesOne_TheUnitsStandInIt()
        {
            yield return LoadShop();
            PutBehindTheCounter();
            var layout = Read<ShopLayout>("_layout");
            const string Stack = "decor_basket_stack";
            Assert.IsTrue(layout.AddToTray(Stack, 0).Ok);
            Cell free = Enumerable.Range(layout.Width * 4, layout.Width * (layout.Depth - 4))
                .Select(cell => new Cell(cell % layout.Width, cell / layout.Width))
                .First(cell => layout.IsValid(Stack, cell, Facing.Deg0));
            Assert.IsTrue(layout.PlaceFromTray(layout.Tray.Count - 1, free, Facing.Deg0).Ok);

            CustomerInfo Carrier() => CustomersOf().All.FirstOrDefault(guest => guest.HasBasket && guest.Hand.Count > 1);
            Until(() =>
            {
                Restock();
                return Carrier() != null;
            });

            CustomerInfo customer = Carrier();
            Run(0.05f);
            CustomerModel model = Models().OrderBy(one => Vector2.Distance(
                new Vector2(one.transform.position.x, one.transform.position.z),
                new Vector2(customer.Position.X, customer.Position.Y))).First();
            Assert.IsTrue(model.Basket.activeInHierarchy);
            Bounds inside = model.Basket.GetComponent<MeshFilter>().sharedMesh.bounds;
            foreach (MeshRenderer unit in model.Hands.GetComponentsInChildren<MeshRenderer>())
            {
                if (unit.gameObject == model.Basket) continue;

                Vector3 foot = model.Basket.transform.InverseTransformPoint(unit.transform.position);
                Assert.IsTrue(inside.Contains(foot), $"{unit.name} at {foot}, {inside}");
            }

            Until(() => !customer.HasBasket);
            Run(0.1f);
            Assert.IsFalse(model.Basket.activeInHierarchy);
        }

        // AC-QR-07
        [UnityTest]
        public IEnumerator Sign_NobodyAtTheCounter_AGuestPaysAlone()
        {
            yield return LoadShop();
            var layout = Read<ShopLayout>("_layout");
            const string Sign = "decor_qr_sign";
            Assert.IsTrue(layout.AddToTray(Sign, 0).Ok);
            Cell free = Enumerable.Range(layout.Width * 4, layout.Width * (layout.Depth - 4))
                .Select(cell => new Cell(cell % layout.Width, cell / layout.Width))
                .First(cell => layout.IsValid(Sign, cell, Facing.Deg0));
            Assert.IsTrue(layout.PlaceFromTray(layout.Tray.Count - 1, free, Facing.Deg0).Ok);
            int alone = 0;
            var level = Read<ShopLevel>("_level");
            var before = (level.Level, level.Points);
            Read<Checkout>("_checkout").Paid += paid => alone += paid.IsBySign ? paid.Added : 0;

            Until(() =>
            {
                Restock();
                return alone > 0;
            });
            Assert.AreNotEqual(before, (level.Level, level.Points));
        }

        // AC-CUS-17: the clock stands still, and so does every part of the picture.
        [UnityTest]
        public IEnumerator Pause_NobodyMoves()
        {
            yield return LoadShop();
            Until(() => CustomersOf().All.Count == 2);
            var clock = Read<GameClock>("_clock");
            clock.AddPause(PauseReason.Decor);
            Run(0.1f);
            Vector3[] before = Models().Select(model => model.Body.position).ToArray();

            Run(2f);

            CollectionAssert.AreEqual(before, Models().Select(model => model.Body.position));
            clock.RemovePause(PauseReason.Decor);
            Run(0.5f);
            CollectionAssert.AreNotEqual(before, Models().Select(model => model.Body.position));
        }

        // AC-CHK-12: the scan goes on where it was, and no unit is scanned twice.
        [UnityTest]
        public IEnumerator Pause_InTheMiddleOfAScan_GoesOnAfterwards()
        {
            yield return LoadShop();
            PutBehindTheCounter();
            int scanned = 0, paid = 0, units = 0;
            CheckoutOf().ItemScanned += _ => scanned++;
            CheckoutOf().Paid += _ => paid++;
            Until(() => CheckoutOf().IsServing);
            CustomersOf().TryGetReady(out ReadyCustomer ready);
            units = ready.Tickets.Count;
            Run(0.1f);
            var clock = Read<GameClock>("_clock");

            clock.AddPause(PauseReason.Decor);
            Run(30f);
            Assert.AreEqual((0, 0), (scanned, paid));
            clock.RemovePause(PauseReason.Decor);
            Run(0.05f);
            Assert.AreEqual(0, scanned);
            Until(() => paid == 1);

            Assert.AreEqual(units, scanned);
        }

        // AC-CUS-27
        [UnityTest]
        public IEnumerator AppInTheBackground_CustomerWaitsAndWalksOn()
        {
            yield return LoadShop();
            Until(() => CustomersOf().All.Count == 1);
            Run(0.5f);
            CustomerInfo customer = CustomersOf().All[0];
            NVector2 place = customer.Position;
            double time = Read<GameClock>("_clock").GameTime;

            Root().SendMessage("OnApplicationPause", true);
            Run(30f);
            Assert.AreEqual(place, customer.Position);
            Assert.AreEqual(time, Read<GameClock>("_clock").GameTime);

            Root().SendMessage("OnApplicationPause", false);
            Run(0.2f);
            Assert.AreNotEqual(place, customer.Position);
            Assert.Less(NVector2.Distance(place, customer.Position), 0.5f);
        }

        // Every customer keeps one model, whoever leaves first.
        [UnityTest]
        public IEnumerator Customers_ComeAndGo_EachHasOneModel()
        {
            yield return LoadShop();
            PutBehindTheCounter();
            for (int i = 0; i < 2400; i++)
            {
                _step();
                CustomerModel[] models = Models();
                Assert.AreEqual(CustomersOf().All.Count, models.Length);
                foreach (CustomerInfo customer in CustomersOf().All)
                {
                    Vector3 place = FloorSpace.ToUnity(customer.Position);
                    Assert.IsTrue(models.Any(model => (model.transform.position - place).sqrMagnitude < 1e-6f));
                }

                Restock();
            }

            Assert.Greater(Money().Balance, 100);
        }

        // Art bible, section 5: customers move between the shopkeeper and the couriers, and nothing is allocated.
        [UnityTest]
        public IEnumerator Frame_WithCustomersAndSales_AllocatesNothing()
        {
            yield return LoadShop();
            PutBehindTheCounter();
            int sold = 0;
            CheckoutOf().Paid += _ => sold++;
            var time = Read<RealTimeCounter>("_realTime");
            var display = Read<MoneyDisplay>("_moneyDisplay");
            var speech = Read<SpeechBubble>("_speech");
            var favours = Read<Errands>("_errands");
            Action tick = Method(Root(), "Tick"), views = Method(Root(), "UpdateViews");
            TestDelegate rules = () => tick(), pictures = () => views();

            // Loading takes longer on a busy computer. From the first second of the day, the afternoon (second 80) stays out.
            typeof(GameClock).GetMethod("SetDay", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(Read<GameClock>("_clock"), new object[] { 0d, 1 });

            // Until each thing has happened once: Unity and the lists make their room then.
            for (int i = 0; i < 1100; i++)
            {
                _step();
                Restock();
            }

            // A save makes text and is allowed to allocate. The next one comes later than these 20 seconds.
            Read<SaveService>("_saveService").SaveNowBlocking();

            // A favour that ends saves at once.
            bool isSaving = false;
            favours.Finished += _ => isSaving = true;
            int before = sold;
            for (int i = 0; i < 400; i++)
            {
                Restock();
                time.Advance(Frame);
                int balance = Money().Balance;
                double lastLine = speech.StartedAt;
                var lastFavour = (favours.Kind, favours.Done);
                isSaving = false;
                bool isAllocating = Is.AllocatingGCMemory().ApplyTo(rules).IsSuccess;
                Assert.IsTrue(!isAllocating || isSaving, $"Rules of frame {i}, {sold - before} sold");

                // Only in the editor, TextMeshPro keeps a copy of each new text for the inspector. The number counts up
                // for a while after a sale. GameRootHudTests looks at the pictures of that time.
                bool isCounting = Money().Balance != balance || display.Shown != balance || display.Active.Count > 0;
                bool isNewLine = speech.StartedAt != lastLine || (favours.Kind, favours.Done) != lastFavour;
                if (isCounting || isNewLine) views();
                else Assert.That(pictures, Is.Not.AllocatingGCMemory(), $"Views of frame {i}");
            }

            Assert.Greater(sold, before);
        }

        [UnityTest]
        public IEnumerator Destroy_TheRoot_LetsGoOfTheCustomers()
        {
            yield return LoadShop();
            var owners = new object[] { CustomersOf(), CheckoutOf() };

            Object.DestroyImmediate(Root().gameObject);

            foreach (object owner in owners)
            {
                foreach (EventInfo e in owner.GetType().GetEvents())
                {
                    AssertNoViewListens(owner, e.Name);
                }
            }
        }

        // Never sold out, so that somebody is always at the counter.
        private static void Restock()
        {
            Shelves shelves = ShelvesOf();
            for (int i = 0; i < shelves.All.Count; i++)
            {
                ShelfInfo shelf = shelves.All[i];
                if (shelf.OnShelf < 3) shelves.TryStock(shelf.Id, shelf.GoodId, 1, out _);
            }
        }

        private static void PutBehindTheCounter()
        {
            Vector3 place = GameObject.Find("Counter").transform.position;
            typeof(Shopkeeper).GetProperty("Position")
                .SetValue(Read<Shopkeeper>("_shopkeeper"), new NVector2(place.x, place.z));
        }

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Frame); i > 0; i--) _step();
        }

        // Three minutes of the shop: a wrong rule must not hang the run.
        private void Until(Func<bool> isDone)
        {
            for (int i = 0; i < 3600; i++)
            {
                if (isDone()) return;
                _step();
            }

            Assert.Fail("It never happened");
        }

        private static CustomerModel[] Models() => Read<CustomersView>("_customersView")
            .GetComponentsInChildren<CustomerModel>(false);

        private static Transform[] UnitsIn(Transform parent) => parent.GetComponentsInChildren<Transform>(false)
            .Where(part => part.name == "Goods").ToArray();

        private static Customers CustomersOf() => Read<Customers>("_customers");

        private static Checkout CheckoutOf() => Read<Checkout>("_checkout");

        private static Shelves ShelvesOf() => Read<Shelves>("_shelves");

        private static IWallet Money() => Property<IWallet>("Wallet");

        private IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            GameRoot root = Root();

            // From now on only the test moves the game.
            root.enabled = false;

            // The same customers in every run.
            typeof(Customers).GetField("_random", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(CustomersOf(), new SeededRandom(5));
            var time = Read<RealTimeCounter>("_realTime");
            Action tick = Method(root, "Tick"), views = Method(root, "UpdateViews");
            _step = () =>
            {
                time.Advance(Frame);
                tick();
                views();
            };
        }

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static T Read<T>(string field) => (T)typeof(GameRoot)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static T Property<T>(string name) => (T)typeof(GameRoot)
            .GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static Action Method(GameRoot root, string name) => (Action)Delegate.CreateDelegate(
            typeof(Action), root, typeof(GameRoot).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic));
    }
}
