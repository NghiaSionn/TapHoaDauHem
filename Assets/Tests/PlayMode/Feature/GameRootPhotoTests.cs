using System.Collections;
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
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>Shop photo stories 002 and 003: taking a photo and looking at it in the real shop.</summary>
    public class GameRootPhotoTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const int PatienceFrames = 600;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private int _originalFrameRate;

        private string PhotoFolder => Path.Combine(SaveFolder, "photos");

        [SetUp]
        public void SetUp() => _originalFrameRate = Application.targetFrameRate;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
            Application.targetFrameRate = _originalFrameRate;
        }

        [UnityTest]
        public IEnumerator NightStarts_StoresOneWholePhotoAndMovesNoCamera()
        {
            yield return LoadShop();
            Transform eye = Read<CameraView>("_cameraView").transform;
            Vector3 before = eye.position;

            yield return StartNight();

            string file = Directory.GetFiles(PhotoFolder).Single();
            Assert.IsTrue(PhotoFile.TryParse(Path.GetFileName(file), out PhotoFile photo));
            Assert.AreEqual(1, photo.Day);
            var picture = new Texture2D(2, 2);
            Assert.IsTrue(picture.LoadImage(File.ReadAllBytes(file)));
            Assert.AreEqual((1280, 720), (picture.width, picture.height));
            AssertNear(new Color32(0xFF, 0xF4, 0xE0, 255), picture.GetPixel(6, 700));
            Color shop = picture.GetPixel(640, 400);
            Assert.Greater(Mathf.Abs(shop.b - 0.88f), 0.05f, "the shop is not on the paper");
            UnityEngine.Object.Destroy(picture);
            Assert.AreEqual(before, eye.position);
            var view = Read<PhotoCameraView>("_photoCameraView");
            Assert.IsTrue(view.GetComponentsInChildren<Camera>(true).All(camera => !camera.enabled));
            Assert.IsEmpty(view.GetComponentsInChildren<Canvas>(false));
        }

        // What helps to play is not in the photo. The camera of the player sees it.
        [UnityTest]
        public IEnumerator PhotoCamera_DoesNotSeeRingsAndHints()
        {
            yield return LoadShop();
            int photo = Read<PhotoCameraView>("_photoCameraView").GetComponentInChildren<Camera>(true).cullingMask;
            int player = Read<CameraView>("_cameraView").GetComponentInChildren<Camera>(true).cullingMask;
            SpriteRenderer[] hints = Read<RingView[]>("_ringViews")
                .SelectMany(ring => ring.transform.Find("Ring").GetComponentsInChildren<SpriteRenderer>(true))
                .Concat(Read<ShelfView[]>("_shelfViews").Select(shelf => shelf.transform.Find("Icon").GetComponent<SpriteRenderer>()))
                .Append(Read<ShopkeeperView>("_shopkeeperView").transform.Find("No Shelf").GetComponent<SpriteRenderer>())
                .ToArray();

            Assert.Greater(hints.Length, 7);
            foreach (SpriteRenderer hint in hints)
            {
                Assert.AreEqual(0, photo & 1 << hint.gameObject.layer, hint.name);
                Assert.AreNotEqual(0, player & 1 << hint.gameObject.layer, hint.name);
            }
        }

        // AC-PHO-11
        [UnityTest]
        public IEnumerator Older_TwiceOfThree_ShowsTheOldestAndNoOlderButton()
        {
            WritePhotos(3);
            yield return LoadShop();
            var viewer = Read<PhotoViewer>("_photoViewer");
            viewer.OpenNewest();
            yield return null;
            Texture newest = Part<RawImage>("_photoPicture").texture;
            Assert.IsTrue(IsShown("_older"));
            Assert.IsFalse(IsShown("_newer"));
            Assert.IsFalse(IsShown("_share"), "the editor cannot share");
            Assert.IsFalse(Read<FloatingStick>("_stick").IsEnabled);

            for (int i = 0; i < 2; i++)
            {
                Part<Button>("_older").onClick.Invoke();
                yield return null;
            }

            Assert.AreEqual(1, viewer.Current.Day);
            Assert.AreNotSame(newest, Part<RawImage>("_photoPicture").texture);
            Assert.IsFalse(IsShown("_older"));
            Assert.IsTrue(IsShown("_newer"));

            Part<Button>("_back").onClick.Invoke();
            yield return null;
            Assert.IsFalse(viewer.IsOpen);
            Assert.IsFalse(Part<GameObject>("_screen").activeSelf);
            Assert.IsTrue(Read<FloatingStick>("_stick").IsEnabled);
        }

        // AC-PHO-10 and AC-PHO-12
        [UnityTest]
        public IEnumerator PhotoCell_IsTheLastOneAndTheFirstBackGoesToThePanel()
        {
            WritePhotos(1);
            yield return LoadShop();
            var viewer = Read<PhotoViewer>("_photoViewer");
            yield return OpenDecorTab();
            PanelCellView[] cells = Cells();
            PanelCellView photo = cells.Last();
            Assert.AreEqual("Ảnh", photo.Name.text);
            Assert.AreEqual((1280f, 720f), (photo.Icon.sprite.rect.width, photo.Icon.sprite.rect.height));
            Assert.IsFalse(photo.Price.gameObject.activeInHierarchy);

            photo.Tapped();
            yield return null;
            Assert.IsTrue(viewer.IsOpen);

            using (var input = new FakeInput())
            {
                yield return PressBack(input);
                Assert.IsFalse(viewer.IsOpen);
                Assert.IsTrue(Read<ComputerPanel>("_panel").IsOpen);
                yield return PressBack(input);
                Assert.IsFalse(Read<ComputerPanel>("_panel").IsOpen);
            }
        }

        // AC-PHO-10
        [UnityTest]
        public IEnumerator PhotoCell_NoPhoto_IsNotThere()
        {
            yield return LoadShop();
            yield return OpenDecorTab();
            Assert.IsFalse(Cells().Any(cell => cell.Name.text == "Ảnh"));
        }

        [UnityTest]
        public IEnumerator LeftOverFiles_BrokenPhotoIsSkippedAndHalfWrittenOneIsDeleted()
        {
            WritePhotos(2);
            string broken = Path.Combine(PhotoFolder, new PhotoFile(3, 3).Name);
            File.WriteAllBytes(broken, new byte[] { 1, 2, 3 });
            string half = Path.Combine(PhotoFolder, "photo.tmp");
            File.WriteAllBytes(half, new byte[] { 1, 2, 3 });
            yield return LoadShop();
            var viewer = Read<PhotoViewer>("_photoViewer");

            viewer.OpenNewest();
            yield return null;

            Assert.AreEqual(2, viewer.Current.Day);
            Assert.IsTrue(File.Exists(broken));
            Assert.IsFalse(File.Exists(half));
        }

        private void WritePhotos(int count)
        {
            Directory.CreateDirectory(PhotoFolder);
            for (int i = 1; i <= count; i++)
            {
                var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                File.WriteAllBytes(Path.Combine(PhotoFolder, new PhotoFile(i, i).Name), picture.EncodeToJPG());
                UnityEngine.Object.Destroy(picture);
            }
        }

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
        }

        // The clock jumps to the last moment of the afternoon.
        private IEnumerator StartNight()
        {
            var clock = Read<GameClock>("_clock");
            Assert.IsTrue(clock.TryRestore(
                "{\"v\":1,\"game_time\":149.9,\"time_of_day\":149.9,\"day_count\":1}", new LoadReport()));
            var viewer = Read<PhotoViewer>("_photoViewer");
            for (int i = 0; i < PatienceFrames && !viewer.IsThumbShown; i++) yield return null;
            Assert.IsTrue(viewer.IsThumbShown, "no photo came");
            yield return null;
            Assert.IsTrue(IsShown("_thumb"));
        }

        private static IEnumerator OpenDecorTab()
        {
            var keeper = Read<Shopkeeper>("_shopkeeper");
            SpotMarker spot = UnityEngine.Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Exclude)
                .First(marker => marker.Id == "spot_computer");
            typeof(Shopkeeper).GetProperty("Position").SetValue(keeper, spot.Center);
            var panel = Read<ComputerPanel>("_panel");
            for (int i = 0; i < PatienceFrames && panel.State != PanelState.Open; i++) yield return null;
            panel.SelectTab(PanelTab.Decor);
            yield return null;
            yield return null;
        }

        private static PanelCellView[] Cells() => Read<PanelView>("_panelView")
            .GetComponentsInChildren<PanelCellView>(false)
            .OrderByDescending(cell => Mathf.Round(cell.transform.position.y)).ThenBy(cell => cell.transform.position.x)
            .ToArray();

        private static IEnumerator PressBack(FakeInput input)
        {
            input.HoldKeys(Key.Escape);
            yield return null;
            input.HoldKeys();
            yield return null;
        }

        private static void AssertNear(Color32 expected, Color32 actual)
        {
            Assert.AreEqual(expected.r, actual.r, 4);
            Assert.AreEqual(expected.g, actual.g, 4);
            Assert.AreEqual(expected.b, actual.b, 4);
        }

        private static bool IsShown(string field) => Part<Button>(field).gameObject.activeInHierarchy;

        private static T Part<T>(string field) =>
            (T)typeof(PhotoScreenView).GetField(field, Hidden).GetValue(Read<PhotoScreenView>("_photoScreenView"));

        private static T Read<T>(string field) => (T)typeof(GameRoot).GetField(field, Hidden)
            .GetValue(GameObject.Find("GameRoot").GetComponent<GameRoot>());
    }
}
