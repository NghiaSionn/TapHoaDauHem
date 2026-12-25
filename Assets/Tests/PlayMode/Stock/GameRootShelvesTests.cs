using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Stock
{
    /// <summary>Shelves story 004: the shelves in the real shop.</summary>
    public class GameRootShelvesTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const string Noodle = "shelf_noodle";
        private const string NoodleGood = "good_noodle";

        private int _originalFrameRate;

        [SetUp]
        public void SetUp() => _originalFrameRate = Application.targetFrameRate;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
            Application.targetFrameRate = _originalFrameRate;
        }

        // AC-1

        [UnityTest]
        public IEnumerator Shop_FirstTime_HasThreeOfEachOnTheShelves()
        {
            yield return LoadShop();
            Shelves shelves = Stock();

            CollectionAssert.AreEqual(
                new[] { "shelf_noodle", "shelf_soda", "shelf_snack", "shelf_candy" }, shelves.All.Select(s => s.Id));
            Assert.IsTrue(shelves.All.All(shelf => shelf.OnShelf == 3));
            foreach (ShelfView view in Views())
            {
                Assert.AreEqual(3, CountShown(view), view.name);
                ShelfInfo info = shelves.All.Single(shelf => shelf.Id == view.Marker.ShelfId);
                Assert.AreEqual(view.Marker.Center, info.StockSpot);
                Assert.AreEqual(view.Marker.PickSpot, info.PickSpot);
            }
        }

        // AC-2

        [UnityTest]
        public IEnumerator Shop_CloseAndReopen_HasTheGoodsBack()
        {
            yield return LoadShop();
            Shelves shelves = Stock();
            Assert.IsTrue(shelves.TryStock(Noodle, NoodleGood, 4, out _));
            Assert.IsTrue(shelves.TryTake(Noodle, out _));
            Assert.IsTrue(shelves.TryTake("shelf_candy", out Ticket sold));
            Assert.IsTrue(shelves.MarkSold(sold));
            typeof(GameRoot).GetMethod("OnApplicationPause", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(Root(), new object[] { true });
            string saved = shelves.Capture();

            yield return SceneManager.UnloadSceneAsync(ShopScene);
            yield return LoadShop();

            Assert.AreEqual(saved, Stock().Capture());
            CollectionAssert.AreEqual(new[] { 4, 3, 3, 2 }, Stock().All.Select(shelf => shelf.OnShelf));
            Assert.IsTrue(Stock().All.All(shelf => shelf.Held == 0));

            // Different numbers, so each model must show its own shelf.
            CollectionAssert.AreEqual(new[] { 4, 3, 3, 2 }, Views().Select(CountShown));
        }

        // AC-3

        [UnityTest]
        public IEnumerator Stock_OneUnit_LandsWithTheGameClock()
        {
            yield return LoadShop();
            int landed = 0;
            Stock().ItemLanded += _ => landed++;
            var clock = Read<GameClock>("_clock");
            clock.AddPause(PauseReason.Decor);
            Stock().TryStock(Noodle, NoodleGood, 3, out _);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(0, landed);
            Assert.AreEqual(3, CountShown(Views()[0]));

            clock.RemovePause(PauseReason.Decor);
            yield return new WaitForSecondsRealtime(0.6f);

            Assert.AreEqual(1, landed);
            Assert.AreEqual(4, CountShown(Views()[0]));
        }

        [UnityTest]
        public IEnumerator Frame_WhileGoodsMove_AllocatesNothing()
        {
            yield return LoadShop();
            GameRoot root = Root();
            Action update = Entry(root, "Update"), late = Entry(root, "LateUpdate");

            // The first picture and the first landing make Unity's own wrappers.
            MoveGoods();
            yield return new WaitForSecondsRealtime(0.5f);
            MoveGoods();
            int landed = 0;
            Stock().ItemLanded += _ => landed++;

            // Calling them again moves the clock on, so the goods leave and land in here.
            Assert.That(() => { for (int i = 0; i < 60; i++) { update(); late(); } }, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(1, landed);
        }

        [UnityTest]
        public IEnumerator Destroy_TheRoot_LetsGoOfTheShelves()
        {
            yield return LoadShop();
            Shelves shelves = Stock();
            ShelfView view = Views()[0];

            Object.DestroyImmediate(Root().gameObject);

            foreach (string name in new[] { "Stocked", "ItemLanded", "Taken", "FullLanded" })
            {
                // The rules may go on listening: they end together with the shelves.
                var all = (Delegate)typeof(Shelves).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(shelves);
                Assert.IsFalse(
                    all?.GetInvocationList().Any(each => each.Method.DeclaringType.Assembly == typeof(ShelfView).Assembly)
                        ?? false, name);
            }

            Assert.IsTrue(view != null);
        }

        private static void MoveGoods()
        {
            Stock().TryTake("shelf_soda", out _);
            Stock().TryStock(Noodle, NoodleGood, 3, out _);
        }

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            KeepCustomersAway(Root());
        }

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static Shelves Stock() => Read<Shelves>("_shelves");

        // Without the shelves that only the big shop has.
        private static ShelfView[] Views() =>
            Read<ShelfView[]>("_shelfViews").Where(view => !view.Marker.IsInBigShopOnly).ToArray();

        private static T Read<T>(string field) => (T)typeof(GameRoot)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static Action Entry(GameRoot root, string method) => (Action)Delegate.CreateDelegate(
            typeof(Action), root, typeof(GameRoot).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));

        private static int CountShown(ShelfView view) => view.GetComponentsInChildren<Transform>(false)
            .Count(part => part.name.StartsWith("Item ") && part.name != "Item Template");
    }
}
