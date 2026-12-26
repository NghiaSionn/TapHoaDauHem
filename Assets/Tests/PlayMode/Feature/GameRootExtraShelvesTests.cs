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
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>The player buys a shelf and puts it in the real shop: design/gdd/extra-shelves.md.</summary>
    public class GameRootExtraShelvesTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const string ShelfDecor = "decor_shelf";
        private const string ShelfId = "shelf_extra_1";
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        // Longer than the cover takes.
        private const float CoverWait = 1f;

        [UnityTearDown]
        public IEnumerator CloseShop()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
        }

        [UnityTest]
        public IEnumerator Exit_ShelfPlaced_BuildsTheShopWithAWorkingShelf()
        {
            yield return LoadShop();
            Assert.IsTrue(Read<ShelfView[]>("_extraShelfViews").All(view => !view.gameObject.activeInHierarchy));
            int builds = 0;
            Set("_buildAgain", (Action)(() => builds++));
            Assert.AreEqual(DecorBuyResult.NoGoodsLeft, Read<IDecorShop>("_decorShop").CanBuy(ShelfDecor));
            Buy();

            var mode = Read<DecorateMode>("_decorateMode");
            Assert.IsTrue(mode.TryEnter());
            var layout = Read<ShopLayout>("_layout");
            Assert.IsTrue(layout.PlaceFromTray(0, FreeCell(layout), Facing.Deg0).Ok);
            yield return null;
            Assert.AreEqual(4, Read<Shelves>("_shelves").All.Count);
            mode.Exit();
            yield return new WaitForSecondsRealtime(CoverWait);
            Assert.AreEqual(1, builds);
            Assert.IsTrue(Cover().enabled);

            yield return Reload();

            Shelves shelves = Read<Shelves>("_shelves");
            Assert.AreEqual(5, shelves.All.Count);
            ShelfInfo shelf = shelves.All[4];
            Assert.AreEqual(ShelfId, shelf.Id);
            Assert.AreEqual(5, shelves.All.Select(one => one.GoodId).Distinct().Count());
            ShelfView view = Read<ShelfView[]>("_extraShelfViews")[0];
            Assert.IsTrue(view.gameObject.activeInHierarchy);
            Assert.That(NVector2.Distance(shelf.PickSpot, view.Marker.Center), Is.LessThan(0.001f));
            Assert.IsFalse(Read<DecorView>("_decorView").ShowsShelves);
            var way = new List<NVector2>();
            Assert.IsTrue(Read<IPathfinder>("_pathfinder").TryFindPath(
                Read<ShopLayout>("_layout").Anchors.Door, shelf.PickSpot, way));

            // The shopkeeper can work there like at every other shelf.
            Assert.IsTrue(shelves.TryStock(ShelfId, shelf.GoodId, 5, out _));
            typeof(Shopkeeper).GetProperty("Position").SetValue(Read<Shopkeeper>("_shopkeeper"), shelf.StockSpot);
            yield return null;
            yield return null;
            CollectionAssert.Contains(Read<InteractionRings>("_rings").InsideSpots, view.Marker.Id);

            // The cover counts a slow frame as a short one, so it may take longer than on a phone.
            float latest = Time.realtimeSinceStartup + 10f;
            while (Cover().enabled && Time.realtimeSinceStartup < latest) yield return null;
            Assert.IsFalse(Cover().enabled);

            // While decorating it is a piece without goods, and nothing is built for a look around.
            Set("_buildAgain", (Action)(() => builds++));
            Read<DecorateMode>("_decorateMode").TryEnter();
            yield return null;
            Assert.IsFalse(view.gameObject.activeInHierarchy);
            Read<DecorateMode>("_decorateMode").Exit();
            yield return new WaitForSecondsRealtime(CoverWait);
            Assert.IsTrue(view.gameObject.activeInHierarchy);
            Assert.AreEqual(1, builds);
        }

        [UnityTest]
        public IEnumerator Raise_WithAShelfOfThePlayer_KeepsItInTheBigShop()
        {
            yield return LoadShop();
            Buy();
            var layout = Read<ShopLayout>("_layout");
            Cell cell = FreeCell(layout);
            Assert.IsTrue(layout.PlaceFromTray(0, cell, Facing.Deg0).Ok);
            Set("_buildAgain", (Action)(() => { }));
            Assert.AreEqual(3, Read<TierShop>("_tierShop").PacksNeeded, "The shelf sells the goods of a pack too");
            Read<PackShop>("_packShop").TryOpen("pack_tet");
            Assert.AreEqual(TierResult.PacksMissing, Read<TierShop>("_tierShop").TryRaise());
            Read<Unlocks>("_unlocks").OpenOwned("pack_ice_cream");
            Assert.AreEqual(TierResult.Ok, Read<TierShop>("_tierShop").TryRaise());
            yield return new WaitForSecondsRealtime(CoverWait);

            yield return Reload();

            Shelves shelves = Read<Shelves>("_shelves");
            Assert.AreEqual(7, shelves.All.Count);
            Assert.AreEqual(ShelfId, shelves.All[6].Id);
            Assert.AreEqual(new Cell(cell.X + 6, cell.Z), Read<ShopLayout>("_layout").Placed.Single().Origin);
            ShelfView view = Read<ShelfView[]>("_extraShelfViews")[0];
            Assert.That(NVector2.Distance(shelves.All[6].PickSpot, view.Marker.Center), Is.LessThan(0.001f));
        }

        // One pack, so there are goods for one more shelf.
        private static void Buy()
        {
            Money().Add(5000, MoneyReason.Sale);
            Assert.AreEqual(PackResult.Ok, Read<PackShop>("_packShop").TryOpen("pack_coffee"));
            Assert.AreEqual(DecorBuyResult.Ok, Read<IDecorShop>("_decorShop").TryBuy(ShelfDecor));
            Assert.AreEqual(DecorBuyResult.NoGoodsLeft, Read<IDecorShop>("_decorShop").CanBuy(ShelfDecor));
        }

        private static Cell FreeCell(ShopLayout layout)
        {
            for (int z = layout.Depth - 1; z >= 0; z--)
            {
                for (int x = 0; x < layout.Width; x++)
                {
                    if (layout.IsValid(ShelfDecor, new Cell(x, z), Facing.Deg0)) return new Cell(x, z);
                }
            }

            throw new InvalidOperationException("No place for a shelf");
        }

        private static IEnumerator Reload()
        {
            yield return SceneManager.UnloadSceneAsync(ShopScene);
            yield return LoadShop();
        }

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            KeepCustomersAway(Root());
        }

        private static Canvas Cover() => Read<Canvas>(Read<CoverView>("_coverView"), "_canvas");

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static Wallet Money() => (Wallet)typeof(GameRoot).GetProperty("Wallet", Hidden).GetValue(Root());

        private static T Read<T>(string field) => Read<T>(Root(), field);

        private static T Read<T>(object owner, string field) =>
            (T)owner.GetType().GetField(field, Hidden).GetValue(owner);

        private static void Set(string field, object value) =>
            typeof(GameRoot).GetField(field, Hidden).SetValue(Root(), value);
    }
}
