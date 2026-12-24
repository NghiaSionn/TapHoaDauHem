using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Save
{
    /// <summary>
    /// Save-load story 005: the shop scene after an unexpected error. An error that no test expects fails that
    /// test. The scene reloads for real, so it takes the place of the test runner's own scene.
    /// </summary>
    public class GameRootFaultTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const string FaultText = "broken on purpose";
        private const float MaxWaitSeconds = 5f;

        private int _originalFrameRate;
        private string _originalTimes;

        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
            _originalTimes = PlayerPrefs.GetString(PlayerPrefsReloadTimes.PrefsKey, "");
            PlayerPrefs.DeleteKey(PlayerPrefsReloadTimes.PrefsKey);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // Unity cannot unload the last scene.
            SceneManager.CreateScene("After " + Guid.NewGuid().ToString("N"));
            yield return SceneManager.UnloadSceneAsync(ShopScene);

            PlayerPrefs.SetString(PlayerPrefsReloadTimes.PrefsKey, _originalTimes);
            PlayerPrefs.Save();
            Application.targetFrameRate = _originalFrameRate;
        }

        // Story 005, AC-2

        [UnityTest]
        public IEnumerator Fault_ThreeTimes_ReloadsTheLastSaveTwiceThenShowsTheMessage()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene);
            GameRoot root = FindRoot();
            root.Run(() => WalletOf(root).TrySpend(10, MoneyReason.Restock));
            yield return WaitUntil(() => File.Exists(Path.Combine(SaveFolder, "shop.json")));

            for (int i = 0; i < 2; i++)
            {
                GameRoot old = FindRoot();
                old.Run(() => WalletOf(old).Add(5, MoneyReason.Sale));
                SetField(old, "_reloadsAfterFault", true);
                Break(old);
                yield return WaitUntil(() => old == null);

                Assert.AreEqual(50, WalletOf(FindRoot()).Balance);
                Assert.IsNull(FindPill());
                Assert.AreEqual(1, Object.FindObjectsByType<GameRoot>(FindObjectsInactive.Include).Length);
            }

            root = FindRoot();
            SetField(root, "_reloadsAfterFault", true);
            Break(root);
            yield return null;
            yield return null;

            Assert.IsTrue(root != null);
            Assert.IsNotNull(FindPill());
        }

        // Story 005, AC-3

        [UnityTest]
        public IEnumerator Fault_InTheEditor_StopsWithTheMessage_AndATapReloads()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene);
            GameRoot root = FindRoot();
            Break(root);
            yield return null;
            yield return null;
            Assert.IsTrue(root != null);

            Tap(FindPill());
            yield return WaitUntil(() => root == null);

            bool isRunning = false;
            FindRoot().Run(() => isRunning = true);
            Assert.IsTrue(isRunning);
            Assert.IsNull(FindPill());
        }

        [UnityTest]
        public IEnumerator Fault_WhileAWriteHangs_ShowsTheMessage_AndATapWaitsForTheWrite()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene);
            GameRoot root = FindRoot();
            SetField(root, "_reloadsAfterFault", true);
            var storage = new HungStorage();
            SetField(root, "_storage", storage);
            Break(root);
            yield return null;
            yield return null;

            Tap(FindPill());
            yield return null;
            yield return null;
            Assert.IsTrue(root != null);

            storage.IsWriting = false;
            Tap(FindPill());
            yield return WaitUntil(() => root == null);
        }

        [UnityTest]
        public IEnumerator Fault_WhilePuttingTheGameTogether_ShowsTheMessageAtOnce()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene);
            FaultView view = Object.FindObjectsByType<FaultView>(FindObjectsInactive.Include).Single();
            var rootObject = new GameObject("Broken Root");
            rootObject.SetActive(false);
            var root = rootObject.AddComponent<GameRoot>();
            SetField(root, "_faultView", view);
            LogAssert.Expect(LogType.Error, new Regex("GameRoot fields not set: _cameraView"));
            rootObject.SetActive(true);
            SetField(root, "_reloadsAfterFault", true);
            yield return null;

            Assert.IsNotNull(FindPill());
            Assert.AreEqual("", PlayerPrefs.GetString(PlayerPrefsReloadTimes.PrefsKey, ""));
        }

        // Story 005, AC-4

        [UnityTest]
        public IEnumerator Message_IsAPillInTheMiddle_ThatCanBeReadAndTapped()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene);
            Break(FindRoot());
            yield return null;
            yield return null;

            Image pill = FindPill();
            var text = pill.GetComponentInChildren<TMP_Text>();
            Assert.AreEqual("Ui, tiệm vấp hoài! Chạm để mở lại", text.text);
            Assert.IsTrue(text.font.HasCharacters(text.text, out uint[] missing, true, true), $"{missing?.Length}");
            var cream = new Color32(0xFF, 0xF4, 0xE0, 0xFF);
            var ink = new Color32(0x2E, 0x2A, 0x36, 0xFF);
            Assert.AreEqual(Color.white, pill.color, "The picture has its own colours");
            AssertClose(cream, PixelOf(pill.sprite, 0.5f));
            AssertClose(ink, PixelOf(pill.sprite, 1f / pill.rectTransform.rect.height));
            Assert.AreEqual(ink, (Color32)text.color);

            Canvas canvas = pill.canvas;
            Assert.AreEqual(90, canvas.sortingOrder);
            Assert.GreaterOrEqual(pill.rectTransform.rect.height, 48f);
            Assert.Greater(pill.rectTransform.rect.width, text.preferredWidth);
            var metrics = UnityEngine.Object.FindAnyObjectByType<ScreenMetrics>();
            Assert.AreEqual(metrics.PixelsPerDp, canvas.scaleFactor, 0.001f);
            var middle = new Vector2(Screen.width / 2f, Screen.height / 2f);
            Assert.Less(Vector2.Distance(middle, pill.rectTransform.position), 1f);

            // A finger in the middle reaches it before anything else.
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = middle }, hits);
            Assert.IsNotEmpty(hits);
            Assert.AreEqual(pill.gameObject, hits[0].gameObject);

            // Longer than the six seconds of a notice.
            GameRoot root = FindRoot();
            yield return new WaitForSecondsRealtime(7f);
            Assert.IsTrue(root != null);
            Assert.AreEqual(pill, FindPill());
        }

        // A screen that is not measured still gets a message that can be read.
        [UnityTest]
        public IEnumerator Message_WithoutScreenMetrics_TakesTheHeightOfTheScreen()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene);
            var view = new GameObject("Fault View").AddComponent<FaultView>();
            view.Show(() => { });
            yield return null;
            Assert.AreEqual(Screen.height / 360f, view.GetComponentInChildren<Canvas>().scaleFactor, 0.001f);
            UnityEngine.Object.Destroy(view.gameObject);
        }

        private static void AssertClose(Color32 expected, Color32 actual)
        {
            for (int i = 0; i < 4; i++) Assert.AreEqual(expected[i], actual[i], 2, $"{expected} and {actual}");
        }

        // The texture cannot be read, so the graphics card copies it first. Halfway across, at a share of the height.
        private static Color32 PixelOf(Sprite sprite, float height)
        {
            Texture2D source = sprite.texture;
            RenderTexture copy = RenderTexture.GetTemporary(
                source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, copy);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = copy;
            var readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(copy);
            Color32 pixel = readable.GetPixel(source.width / 2, Mathf.FloorToInt(height * source.height));
            UnityEngine.Object.Destroy(readable);
            return pixel;
        }

        private static IEnumerator WaitUntil(Func<bool> isDone)
        {
            float end = Time.realtimeSinceStartup + MaxWaitSeconds;
            while (!isDone() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.IsTrue(isDone());
        }

        private static void Break(GameRoot root)
        {
            LogAssert.Expect(LogType.Error, new Regex(FaultText));
            root.Run(() => throw new InvalidOperationException(FaultText));
        }

        private static void Tap(Image pill) => ExecuteEvents.Execute(
            pill.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);

        private static GameRoot FindRoot() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static Image FindPill()
        {
            GameObject pill = GameObject.Find("Fault/Pill");
            return pill == null ? null : pill.GetComponent<Image>();
        }

        private static void SetField(GameRoot root, string name, object value) => typeof(GameRoot)
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, value);

        private static IWallet WalletOf(GameRoot root) => (IWallet)typeof(GameRoot)
            .GetProperty("Wallet", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(root);
    }
}
