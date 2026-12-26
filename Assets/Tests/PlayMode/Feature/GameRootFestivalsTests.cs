using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>
    /// Festivals and the loudspeaker in the real shop: design/gdd/festivals.md and street-call.md.
    /// </summary>
    public class GameRootFestivalsTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const string Speaker = "decor_speaker";
        private const int StartMoney = 60, Gift = 100;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTearDown]
        public IEnumerator CloseShop()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
        }

        // AC-FES-02
        [UnityTest]
        public IEnumerator Load_FestivalDay_HangsItsDecorationsAndGivesAGift(
            [Values("2027-02-06", "2027-09-15", "2027-05-10")] string day)
        {
            SessionState.SetString(GameRoot.CalendarDayKey, day);

            yield return LoadShop();

            var view = Read<FestivalView>("_festivalView");
            bool isTet = day == "2027-02-06", isMoon = day == "2027-09-15";
            Assert.AreEqual((isTet, isMoon), (IsShown(view, "_tet"), IsShown(view, "_midAutumn")));
            Assert.AreEqual(StartMoney + (isTet || isMoon ? Gift : 0), Money().Balance);
        }

        // AC-CALL-01 and 05
        [UnityTest]
        public IEnumerator Walk_PastTheLoudspeaker_StartsTheCallWithNotesAboveIt()
        {
            yield return LoadShop();
            Vector3 place = Put(Speaker);
            Walk(place + Vector3.right * 5f);
            yield return null;
            var call = Read<StreetCall>("_streetCall");
            Assert.IsFalse(call.IsCalling);

            Walk(place + Vector3.right * 0.9f);
            yield return null;
            yield return null;

            Assert.IsTrue(call.IsCalling);
            foreach (Transform note in Read<CallView>("_callView").transform)
            {
                Assert.IsTrue(note.gameObject.activeInHierarchy);
                Assert.Less(Vector2.Distance(Flat(note.position), Flat(place)), 0.5f);
            }
        }

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            yield return null;
        }

        // On the first free place of the shop.
        private static Vector3 Put(string decorId)
        {
            var layout = Read<ShopLayout>("_layout");
            for (int z = 4; z < layout.Depth; z++)
            {
                for (int x = 4; x < layout.Width; x++)
                {
                    var cell = new Cell(x, z);
                    if (!layout.IsValid(decorId, cell, Facing.Deg0)) continue;

                    Assert.IsTrue(layout.AddToTray(decorId, 0).Ok);
                    layout.PlaceFromTray(layout.Tray.Count - 1, cell, Facing.Deg0);
                    System.Numerics.Vector2 center = layout.CellCenter(cell);
                    return new Vector3(center.X, 0f, center.Y);
                }
            }

            throw new System.InvalidOperationException("No free place for " + decorId);
        }

        private static void Walk(Vector3 place) =>
            typeof(Shopkeeper).GetProperty("Position").SetValue(
                Read<Shopkeeper>("_shopkeeper"), new System.Numerics.Vector2(place.x, place.z));

        private static bool IsShown(FestivalView view, string field) =>
            ((GameObject)typeof(FestivalView).GetField(field, Hidden).GetValue(view)).activeInHierarchy;

        private static Vector2 Flat(Vector3 place) => new Vector2(place.x, place.z);

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static Wallet Money() => (Wallet)typeof(GameRoot).GetProperty("Wallet", Hidden).GetValue(Root());

        private static T Read<T>(string field) =>
            (T)typeof(GameRoot).GetField(field, Hidden).GetValue(Root());
    }
}
