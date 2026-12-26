using System.Collections;
using System.Linq;
using System.Reflection;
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

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>A cup in the real shop: design/gdd/trophies.md.</summary>
    public class GameRootTrophiesTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTearDown]
        public IEnumerator CloseShop()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
        }

        [UnityTest]
        public IEnumerator Sold_EnoughOfOneGood_PutsACupOnItsShelfAndPays()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            var trophies = Read<Trophies>("_trophies");
            string goodId = Read<Shelves>("_shelves").All[0].GoodId;
            Transform cup = CupOf(0);
            Assert.IsFalse(cup.gameObject.activeInHierarchy);
            int before = Money().Balance;

            while (trophies.CupOf(goodId) == Cup.None) trophies.Add(goodId);
            yield return null;
            yield return null;

            Assert.IsTrue(cup.gameObject.activeInHierarchy);
            Assert.IsFalse(CupOf(1).gameObject.activeInHierarchy);
            Assert.Greater(Money().Balance, before);
        }

        private static Transform CupOf(int shelf) =>
            Read<ShelfView[]>("_shelfViews")[shelf].GetComponentsInChildren<MeshFilter>(true)
                .Single(filter => filter.name == "Cup").transform;

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static Wallet Money() => (Wallet)typeof(GameRoot).GetProperty("Wallet", Hidden).GetValue(Root());

        private static T Read<T>(string field) =>
            (T)typeof(GameRoot).GetField(field, Hidden).GetValue(Root());
    }
}
