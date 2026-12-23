using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using TapHoa.Tests.PlayMode.Control;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.PlayMode.Cameras
{
    /// <summary>Camera story 003: the camera in the real shop.</summary>
    public class GameRootCameraTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";

        private int _originalFrameRate;
        private FakeInput _input;

        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
            _input = new FakeInput();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);

            _input.Dispose();
            Application.targetFrameRate = _originalFrameRate;
        }

        // AC-1

        [UnityTest]
        public IEnumerator Shop_Loaded_StartsAtItsPlace()
        {
            // The scene is saved with the camera at its place, so put it somewhere else first.
            void MoveAway(Scene scene, LoadSceneMode mode) => Camera.main.transform.position = Vector3.one * 50f;
            SceneManager.sceneLoaded += MoveAway;
            yield return LoadShop();
            SceneManager.sceneLoaded -= MoveAway;

            Transform camera = Camera.main.transform;
            Assert.Less(Vector3.Distance(new Vector3(-1.2f, 6.6f, -8f), camera.position), 0.001f);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(50f, 0f, 0f), camera.rotation), 0.1f);
            float aspect = (float)Screen.width / Screen.height;
            Assert.AreEqual(CameraMath.VerticalFov(60f, aspect), Camera.main.fieldOfView, 0.01f);
        }

        [UnityTest]
        public IEnumerator Walk_ToTheRight_TheCameraComesAlongALittleBehind()
        {
            yield return LoadShop();
            _input.HoldKeys(Key.D);
            yield return new WaitForSecondsRealtime(0.5f);

            float behind = Read<IShopkeeper>("_shopkeeper").Position.X - Camera.main.transform.position.x;
            Assert.That(behind, NUnit.Framework.Is.InRange(0.3f, 1f));

            _input.HoldKeys();
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(
                Read<IShopkeeper>("_shopkeeper").Position.X, Camera.main.transform.position.x, 0.01f);
        }

        // The names over the heads and the arrows of later screens read the camera of this frame.
        [UnityTest]
        public IEnumerator LateUpdate_ACharacterViewFails_TheCameraHasAlreadyMoved()
        {
            yield return LoadShop();
            Read<Shopkeeper>("_shopkeeper").PlaceAt(new NVector2(3.8f, -2.4f), 0f);
            Vector3 before = Camera.main.transform.position;
            Read<ShopkeeperView>("_shopkeeperView").Unbind();
            LogAssert.Expect(LogType.Error, new Regex("LateUpdate"));

            yield return null;
            yield return null;

            Assert.Greater(Camera.main.transform.position.x, before.x);
        }

        // AC-2

        [UnityTest]
        public IEnumerator Decorate_WhileTheClockStands_ArrivesAfterHalfASecond()
        {
            yield return LoadShop();
            Read<GameClock>("_clock").AddPause(PauseReason.Decor);
            GameRoot root = FindRoot();
            var rig = Read<CameraRig>("_cameraRig");
            Read<DecorSession>("_decorSession").Enter();
            double start = root.RealTime;
            double lastOnTheWay = start;
            yield return null;
            while (!rig.IsSettled && root.RealTime - start < 2)
            {
                lastOnTheWay = root.RealTime;
                yield return null;
            }

            // The last frame on the way, and the first one there. A slow frame changes neither.
            Assert.Less(lastOnTheWay - start, 0.7);
            Assert.Greater(root.RealTime - start, 0.45);
            Assert.AreEqual(64f, Camera.main.transform.eulerAngles.x, 0.01f);
            Assert.AreEqual(2f, Camera.main.transform.position.x, 0.001f);

            // The whole map is on the screen, above the tray.
            var view = Read<CameraView>("_cameraView");
            var screen = Read<ScreenMetrics>("_screenMetrics");
            float trayTop = 112f * screen.PixelsPerDp + screen.SafeBottomPixels;
            foreach (float x in new[] { -4f, 8f })
            {
                foreach (float z in new[] { -3.5f, 3.25f })
                {
                    NVector2 corner = view.FloorToScreen(new NVector2(x, z), 0f);
                    Assert.That(corner.X, NUnit.Framework.Is.InRange(0f, (float)Screen.width));
                    Assert.That(corner.Y, NUnit.Framework.Is.InRange(trayTop, (float)Screen.height));
                }
            }

            float nearEdge = view.FloorToScreen(new NVector2(2f, -3.5f), 0f).Y;
            Assert.AreEqual(trayTop + 0.04f * Screen.height, nearEdge, 2f);
        }

        // AC-3

        [UnityTest]
        public IEnumerator FloorPoint_ToTheScreenAndBack_IsTheSame([Values] bool isDecorating)
        {
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            PropertyInfo scale = pipeline.GetType().GetProperty("renderScale");
            object original = scale.GetValue(pipeline);
            scale.SetValue(pipeline, 0.8f);
            try
            {
                yield return LoadShop();
                if (isDecorating) Read<DecorSession>("_decorSession").Enter();
                yield return new WaitForSecondsRealtime(0.8f);
                var view = Read<CameraView>("_cameraView");

                foreach (var point in new[]
                {
                    new NVector2(-4f, -3.5f), new NVector2(8f, -3.5f), new NVector2(-4f, 3.25f),
                    new NVector2(8f, 3.25f), new NVector2(0.5f, 0f),
                })
                {
                    NVector2 pixels = view.FloorToScreen(point, 0f);
                    Assert.IsTrue(view.TryScreenToFloor(pixels, out NVector2 back));
                    Assert.Less(NVector2.Distance(point, back), 0.01f, point.ToString());
                }

                // The middle of the screen is where the camera looks: this ties the points to real pixels.
                Transform camera = view.transform;
                float ahead = camera.position.y / Mathf.Tan(camera.eulerAngles.x * Mathf.Deg2Rad);
                view.TryScreenToFloor(new NVector2(Screen.width / 2f, Screen.height / 2f), out NVector2 middle);
                Assert.AreEqual(camera.position.x, middle.X, 0.01f);
                Assert.AreEqual(camera.position.z + ahead, middle.Y, 0.01f);
                Assert.Greater(view.FloorToScreen(middle, 1f).Y, Screen.height / 2f + 1f);
            }
            finally
            {
                scale.SetValue(pipeline, original);
            }
        }

        [UnityTest]
        public IEnumerator ScreenPoint_OnOrOverTheHorizon_HasNoFloor([Values(0f, -10f)] float pitch)
        {
            yield return LoadShop();
            var view = Read<CameraView>("_cameraView");
            view.transform.rotation = Quaternion.Euler(pitch, 0f, 0f);

            Assert.IsFalse(view.TryScreenToFloor(
                new NVector2(Screen.width / 2f, Screen.height / 2f + 1f), out NVector2 floor));
            Assert.AreEqual(NVector2.Zero, floor);
        }

        // AC-4

        [UnityTest]
        public IEnumerator LateUpdate_WhileTheViewChanges_AllocatesNothing()
        {
            yield return LoadShop();
            yield return new WaitForSecondsRealtime(0.2f);
            var late = (System.Action)System.Delegate.CreateDelegate(
                typeof(System.Action), FindRoot(),
                typeof(GameRoot).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic));
            Read<DecorSession>("_decorSession").Enter();
            late();
            yield return null;
            yield return null;
            Assert.IsFalse(Read<CameraRig>("_cameraRig").IsSettled);

            Assert.That(() => late(), Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Destroy_TheRoot_LetsGoOfTheCameraRig()
        {
            yield return LoadShop();
            var view = Read<CameraView>("_cameraView");
            FieldInfo rig = typeof(CameraView).GetField("_rig", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(rig.GetValue(view));

            Object.Destroy(FindRoot().gameObject);
            yield return null;

            Assert.IsNull(rig.GetValue(view));
        }

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
        }

        private static GameRoot FindRoot() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static T Read<T>(string field) => (T)typeof(GameRoot)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(FindRoot());
    }
}
