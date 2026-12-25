using System.Collections;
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
using TapHoa.Tests.PlayMode.Control;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>The gift machine and the favours in the real shop, with the real buttons.</summary>
    public class GameRootGiftTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const int PatienceFrames = 600;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTearDown]
        public IEnumerator CloseShop()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
        }

        // AC-GIFT-01 and 11.
        [UnityTest]
        public IEnumerator Machine_TurnedOnce_GivesAToyForTheTray()
        {
            yield return LoadShop();
            yield return OpenCard();
            var screen = Read<GiftScreen>("_giftScreen");
            int money = Money().Balance;
            Assert.IsTrue(Part<Canvas>("_canvas").enabled);
            Assert.IsFalse(Part<Button>("_result").gameObject.activeSelf);
            Assert.AreEqual("0/20", Part<TMP_Text>("_found").text);

            Part<Button>("_turn").onClick.Invoke();
            for (int i = 0; i < PatienceFrames && screen.Page != GiftPage.Opened; i++) yield return null;
            yield return null;

            Assert.IsTrue(Part<Button>("_result").gameObject.activeSelf);
            Assert.AreEqual(money, Money().Balance);
            string id = Read<ShopLayout>("_layout").Tray.Single().DecorId;
            Assert.AreEqual(id, screen.Gift.DecorId);
            Assert.IsNotNull(Part<Image>("_toy").sprite);

            Part<Button>("_result").onClick.Invoke();
            yield return null;
            Assert.IsFalse(Part<Button>("_result").gameObject.activeSelf);
            Assert.AreEqual("1/20", Part<TMP_Text>("_found").text);
        }

        // The key does what the button in the corner does.
        [UnityTest]
        public IEnumerator Card_BackKey_ClosesIt()
        {
            using (var input = new FakeInput())
            {
                yield return LoadShop();
                yield return OpenCard();
                input.HoldKeys(Key.Escape);
                yield return null;
                yield return null;

                Assert.IsFalse(Part<Canvas>("_canvas").enabled);
                input.HoldKeys();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Background_WithTheCardOpen_ComesBackToTheShop()
        {
            yield return LoadShop();
            yield return OpenCard();
            Call("EnterBackground");
            Call("LeaveBackground");
            yield return null;

            Assert.IsFalse(Part<Canvas>("_canvas").enabled);
        }

        // AC-ERR-01: the pill comes with the favour, and it is gone while the player decorates.
        [UnityTest]
        public IEnumerator Favour_IsShownUnderTheMoneyButNotWhileDecorating()
        {
            yield return LoadShop();
            GameObject pill = Field<RectTransform>(Read<ErrandView>("_errandView"), "_pill").gameObject;
            Assert.IsFalse(pill.activeSelf);
            yield return AskForAFavour();
            Assert.IsTrue(pill.activeSelf);

            Assert.IsTrue(Read<DecorateMode>("_decorateMode").TryEnter());
            for (int i = 0; i < PatienceFrames && pill.activeSelf; i++) yield return null;
            Assert.IsFalse(pill.activeSelf);
        }

        // AC-BUSY-01: noodles in the morning.
        [UnityTest]
        public IEnumerator Shelf_BusyInTheMorning_HasTheFlame()
        {
            yield return LoadShop();
            yield return null;
            GameObject Flame(string goodId) => Field<GameObject>(
                Object.FindObjectsByType<ShelfView>(FindObjectsInactive.Exclude)
                    .First(view => view.Marker.ShelfId == Read<Shelves>("_shelves").FindShelfOf(goodId).Id), "_busyMark");

            Assert.AreEqual(DayPhase.Morning, Read<GameClock>("_clock").Phase);
            Assert.IsTrue(Flame("good_noodle").activeSelf);
            Assert.IsFalse(Flame("good_soda").activeSelf);
        }

        // ADR-0001.
        [UnityTest]
        public IEnumerator Frame_WithTheCardAndTheFavour_AllocatesNothing()
        {
            yield return LoadShop();
            yield return AskForAFavour();
            yield return OpenCard();
            yield return new WaitForSecondsRealtime(0.4f);
            var card = Read<GiftView>("_giftView");
            var favour = Read<ErrandView>("_errandView");
            TestDelegate frame = () =>
            {
                card.LateTick();
                favour.LateTick();
            };

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            KeepCustomersAway(Root());
        }

        private static IEnumerator OpenCard()
        {
            SpotMarker spot = Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Exclude)
                .First(marker => marker.Kind == SpotKind.GiftMachine);
            typeof(Shopkeeper).GetProperty("Position").SetValue(Read<Shopkeeper>("_shopkeeper"), spot.Center);
            var screen = Read<GiftScreen>("_giftScreen");
            for (int i = 0; i < PatienceFrames && !screen.IsOpen; i++) yield return null;
            Assert.AreEqual(GiftPage.Ready, screen.Page);
            yield return null;
        }

        private static IEnumerator AskForAFavour()
        {
            var errands = Read<Errands>("_errands");
            typeof(Errands).GetField("_nextAt", Hidden).SetValue(errands, 0.0);
            yield return null;
            Assert.AreEqual(ErrandKind.SellGood, errands.Kind);
            yield return new WaitForSecondsRealtime(0.4f);
        }

        private static T Part<T>(string field) => Field<T>(Read<GiftView>("_giftView"), field);

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static Wallet Money() => (Wallet)typeof(GameRoot).GetProperty("Wallet", Hidden).GetValue(Root());

        private static void Call(string method) => typeof(GameRoot).GetMethod(method, Hidden).Invoke(Root(), null);

        private static T Read<T>(string field) => Field<T>(Root(), field);

        private static T Field<T>(object owner, string field) =>
            (T)owner.GetType().GetField(field, Hidden).GetValue(owner);
    }
}
