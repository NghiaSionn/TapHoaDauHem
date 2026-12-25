using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>Settings story 001 in the real shop, with the real buttons.</summary>
    public class GameRootSettingsTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const int PatienceFrames = 600;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly string[] Keys =
        {
            Settings.MusicKey, Settings.SoundKey, Settings.CalmKey, Settings.BigKey, Settings.OldMusicKey,
            Settings.OldSoundKey,
        };

        private readonly Dictionary<string, int> _original = new Dictionary<string, int>();

        [SetUp]
        public void ForgetSettings()
        {
            _original.Clear();
            foreach (string key in Keys)
            {
                if (PlayerPrefs.HasKey(key)) _original[key] = PlayerPrefs.GetInt(key);
                PlayerPrefs.DeleteKey(key);
            }
        }

        [UnityTearDown]
        public IEnumerator CloseShop()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
            foreach (string key in Keys) PlayerPrefs.DeleteKey(key);
            foreach (KeyValuePair<string, int> pair in _original) PlayerPrefs.SetInt(pair.Key, pair.Value);
            PlayerPrefs.Save();
        }

        // AC-SET-01: the three ways out.
        [UnityTest]
        public IEnumerator Card_ClosedInAnyWay_TheClockRunsAgain()
        {
            using (var input = new FakeInput())
            {
                yield return LoadShop();
                yield return OpenPanel();
                var clock = Read<GameClock>("_clock");
                Action[] ways = { () => Press("_close"), () => Press("_back"), () => input.HoldKeys(Key.Escape) };
                foreach (Action close in ways)
                {
                    PressGear();
                    yield return null;
                    Assert.IsTrue(Card().enabled);
                    Assert.IsTrue(clock.IsPaused);
                    double before = clock.GameTime;
                    yield return null;
                    Assert.AreEqual(before, clock.GameTime);

                    close();
                    yield return null;
                    input.HoldKeys();
                    yield return null;
                    Assert.IsFalse(Card().enabled);
                    Assert.IsFalse(clock.IsPaused);
                    Assert.IsTrue(Read<ComputerPanel>("_panel").IsOpen);
                }
            }
        }

        [UnityTest]
        public IEnumerator Slider_TouchedOnItsLeft_TurnsTheMusicDown()
        {
            yield return LoadShop();
            yield return OpenPanel();
            PressGear();
            yield return null;
            yield return null;
            var slider = Part<Slider>("_music");
            var corners = new Vector3[4];
            ((RectTransform)slider.transform).GetWorldCorners(corners);
            var place = new Vector2(Mathf.Lerp(corners[0].x, corners[2].x, 0.3f), (corners[0].y + corners[2].y) / 2f);
            Assert.IsTrue(TopAt(place).transform.IsChildOf(slider.transform));

            RaycastResult hit = HitAt(place);
            slider.OnPointerDown(new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left, position = place, pointerPressRaycast = hit,
                pointerCurrentRaycast = hit,
            });

            Assert.That(Read<Settings>("_settings").MusicStep, Is.InRange(2, 3));
            Assert.AreEqual(10, Read<Settings>("_settings").SoundStep);
        }

        // AC-SET-07
        [UnityTest]
        public IEnumerator StartOver_Yes_IsANewShopWithTheSameSettings()
        {
            yield return LoadShop();
            Money().Add(500, MoneyReason.Sale);
            yield return OpenPanel();
            PressGear();
            Press("_calm");
            Read<Settings>("_settings").SetMusic(4);
            Read<SaveService>("_saveService").SaveNowBlocking();
            Assert.IsTrue(File.Exists(Path.Combine(SaveFolder, "shop.json")));
            int builds = 0;
            Set("_buildAgain", (Action)(() => builds++));
            Press("_startOver");
            yield return null;
            Assert.IsTrue(Part<GameObject>("_question").activeInHierarchy);
            Press("_no");
            yield return null;
            Assert.IsFalse(Part<GameObject>("_question").activeInHierarchy);
            Assert.AreEqual(0, builds);

            Press("_startOver");
            Press("_yes");
            Press("_yes");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(1, builds);
            Read<SaveService>("_saveService").SaveNowBlocking();
            Assert.IsFalse(File.Exists(Path.Combine(SaveFolder, "shop.json")));
            Assert.AreEqual(1, Directory.GetFiles(SaveFolder, "shop.*.old.json").Length, "The old shop is kept");

            yield return SceneManager.UnloadSceneAsync(ShopScene);
            yield return LoadShop();

            Assert.AreEqual(LoadOutcome.NewGame, Read<SaveService>("_saveService").Outcome);
            Assert.Less(Money().Balance, 500);
            Assert.AreEqual(4, Read<Settings>("_settings").MusicStep);
            Assert.IsTrue(Read<Settings>("_settings").IsCalm);
            Assert.IsFalse(Card().enabled);
            Assert.IsFalse(Read<GameClock>("_clock").IsPaused);
        }

        // AC-SET-05
        [UnityTest]
        public IEnumerator Calm_ButtonsDoNotGiveWay()
        {
            yield return LoadShop();
            yield return null;
            var squash = Read<HudView>("_hudView").GetComponentInChildren<PressSquash>(true);
            var touch = new PointerEventData(EventSystem.current);
            squash.OnPointerDown(touch);
            Assert.Less(squash.transform.localScale.x, 1f);
            squash.OnPointerUp(touch);

            Read<Settings>("_settings").ToggleCalm();
            squash.OnPointerDown(touch);

            Assert.AreEqual(1f, squash.transform.localScale.x);
        }

        // AC-SET-06: a computer screen has no room, so the row is gone and the card is shorter.
        [UnityTest]
        public IEnumerator Big_WithoutRoom_HasNoRow()
        {
            yield return LoadShop();
            yield return OpenPanel();
            float full = Part<RectTransform>("_card").sizeDelta.y;
            PressGear();
            yield return null;

            Assert.IsFalse(Part<Button>("_big").gameObject.activeSelf);
            Assert.Less(Part<RectTransform>("_card").sizeDelta.y, full);
        }

        // Edge Cases: the card is still there after a phone call.
        [UnityTest]
        public IEnumerator Background_WithTheCardOpen_ComesBackToTheCard()
        {
            yield return LoadShop();
            yield return OpenPanel();
            PressGear();
            Call("EnterBackground");
            Call("LeaveBackground");
            yield return null;

            Assert.IsTrue(Card().enabled);
            Assert.IsTrue(Read<GameClock>("_clock").HasPause(PauseReason.Settings));
            Assert.IsTrue(Read<ComputerPanel>("_panel").IsOpen);
        }

        // ADR-0001.
        [UnityTest]
        public IEnumerator Frame_WithTheCard_AllocatesNothing()
        {
            yield return LoadShop();
            yield return OpenPanel();
            PressGear();
            yield return new WaitForSecondsRealtime(0.4f);
            var view = Read<SettingsView>("_settingsView");
            TestDelegate frame = () => view.LateTick();

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            KeepCustomersAway(Root());
        }

        private static IEnumerator OpenPanel()
        {
            SpotMarker spot = UnityEngine.Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Exclude)
                .First(marker => marker.Id == "spot_computer");
            typeof(Shopkeeper).GetProperty("Position").SetValue(Read<Shopkeeper>("_shopkeeper"), spot.Center);
            var panel = Read<ComputerPanel>("_panel");
            for (int i = 0; i < PatienceFrames && panel.State != PanelState.Open; i++) yield return null;
            Assert.AreEqual(PanelState.Open, panel.State);
        }

        private static RaycastResult HitAt(Vector2 place)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = place }, hits);
            return hits[0];
        }

        private static GameObject TopAt(Vector2 place) => HitAt(place).gameObject;

        private static void PressGear() =>
            Field<Button>(Read<PanelView>("_panelView"), "_gear").onClick.Invoke();

        private static void Press(string field) => Part<Button>(field).onClick.Invoke();

        private static T Part<T>(string field) => Field<T>(Read<SettingsView>("_settingsView"), field);

        private static Canvas Card() => Part<Canvas>("_canvas");

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static Wallet Money() => (Wallet)typeof(GameRoot).GetProperty("Wallet", Hidden).GetValue(Root());

        private static void Call(string method) => typeof(GameRoot).GetMethod(method, Hidden).Invoke(Root(), null);

        private static T Read<T>(string field) => Field<T>(Root(), field);

        private static T Field<T>(object owner, string field) =>
            (T)owner.GetType().GetField(field, Hidden).GetValue(owner);

        private static void Set(string field, object value) =>
            typeof(GameRoot).GetField(field, Hidden).SetValue(Root(), value);
    }
}
