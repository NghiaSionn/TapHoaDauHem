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
    /// <summary>Shop-tier story 001: the real shop grows and is built again.</summary>
    public class GameRootTierTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const string Plant = "decor_plant_pot";
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        // Longer than the cover takes.
        private const float CoverWait = 1f;

        [UnityTearDown]
        public IEnumerator CloseShop()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
        }

        // AC-TIER-01 to 05
        [UnityTest]
        public IEnumerator Raise_InTheRealShop_BuildsTheBigShopWithEverythingInItsPlace()
        {
            yield return LoadShop();
            AssertShows(isBig: false, shelves: 4);
            Assert.IsFalse(Cover().enabled);
            var layout = Read<ShopLayout>("_layout");
            layout.AddToTray(Plant, 1);
            Assert.IsTrue(layout.PlaceFromTray(0, new Cell(0, 7), Facing.Deg0).Ok);
            int money = GetReady();
            int builds = 0;
            Set("_buildAgain", (Action)(() => builds++));

            var panel = Read<ComputerPanel>("_panel");
            Assert.IsTrue(panel.HasTier);
            Assert.AreEqual(TierResult.Ok, Read<TierShop>("_tierShop").TryRaise());
            yield return new WaitForSecondsRealtime(CoverWait);

            Assert.AreEqual(1, builds);
            Assert.IsTrue(Cover().enabled);
            Assert.AreEqual(money - Read<TierShop>("_tierShop").Price, Money().Balance);
            Assert.AreEqual(4, Read<Shelves>("_shelves").All.Count);

            yield return SceneManager.UnloadSceneAsync(ShopScene);
            yield return LoadShop();

            AssertShows(isBig: true, shelves: 6);
            Assert.IsTrue(Cover().enabled);
            Assert.AreEqual(new Cell(6, 7), Read<ShopLayout>("_layout").Placed.Single().Origin);
            Assert.AreEqual(6, Read<Shelves>("_shelves").All.Select(shelf => shelf.GoodId).Distinct().Count());
            Assert.IsFalse(Read<ComputerPanel>("_panel").HasTier);
            yield return new WaitForSecondsRealtime(CoverWait);
            Assert.IsFalse(Cover().enabled);
        }

        // AC-TIER-06
        [UnityTest]
        public IEnumerator BigShop_EveryShelf_CanBeReachedFromTheDoorAndTheCounter()
        {
            yield return LoadBigShop();
            var layout = Read<ShopLayout>("_layout");
            var ways = Read<IPathfinder>("_pathfinder");
            var path = new List<NVector2>();
            foreach (ShelfInfo shelf in Read<Shelves>("_shelves").All)
            {
                Assert.IsTrue(ways.TryFindPath(layout.Anchors.Door, shelf.PickSpot, path), shelf.Id);
                Assert.IsTrue(ways.TryFindPath(layout.Anchors.CounterSpot, shelf.StockSpot, path), shelf.Id);
            }

            layout.AddToTray(Plant, 1);
            Assert.IsTrue(layout.PlaceFromTray(0, new Cell(3, 4), Facing.Deg0).Ok);
        }

        // The lamps of the shop reach the new room as well.
        [UnityTest]
        public IEnumerator BigShop_AtNight_HasLampsInBothRooms()
        {
            yield return LoadShop();
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_TapHoaLampLength"));
            yield return SceneManager.UnloadSceneAsync(ShopScene);

            yield return LoadBigShop();
            yield return null;

            Assert.Greater(Shader.GetGlobalFloat("_TapHoaLampLength"), 3f);
        }

        private static IEnumerator LoadBigShop()
        {
            yield return LoadShop();
            GetReady();
            Set("_buildAgain", (Action)(() => { }));
            Assert.AreEqual(TierResult.Ok, Read<TierShop>("_tierShop").TryRaise());
            yield return new WaitForSecondsRealtime(CoverWait);
            yield return SceneManager.UnloadSceneAsync(ShopScene);
            yield return LoadShop();
        }

        // Two packs and the money. Returns what is in the wallet.
        private static int GetReady()
        {
            var wallet = Money();
            wallet.Add(5000, MoneyReason.Sale);
            var packs = Read<PackShop>("_packShop");
            Assert.AreEqual(PackResult.Ok, packs.TryOpen("pack_coffee"));
            Assert.AreEqual(PackResult.Ok, packs.TryOpen("pack_tet"));
            return wallet.Balance;
        }

        private static void AssertShows(bool isBig, int shelves)
        {
            var size = Read<ShopSizeView>("_shopSizeView");
            foreach (GameObject part in Read<GameObject[]>(size, "_small")) Assert.AreEqual(!isBig, part.activeSelf, part.name);
            foreach (GameObject part in Read<GameObject[]>(size, "_big")) Assert.AreEqual(isBig, part.activeSelf, part.name);
            Assert.AreEqual(shelves, Read<Shelves>("_shelves").All.Count);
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
