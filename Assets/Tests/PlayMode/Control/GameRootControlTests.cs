using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;
using NVector2 = System.Numerics.Vector2;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace TapHoa.Tests.PlayMode.Control
{
    /// <summary>Shopkeeper-control story 006: touches and keys walk the shopkeeper in the real shop.</summary>
    public class GameRootControlTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const float WalkSeconds = 0.4f;

        private readonly List<Object> _created = new List<Object>();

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
            foreach (Object created in _created) Object.DestroyImmediate(created);
            _created.Clear();
            if (SceneManager.GetSceneByName(ShopScene).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(ShopScene);
            }

            _input.Dispose();
            Application.targetFrameRate = _originalFrameRate;
        }

        // AC-1

        [UnityTest]
        public IEnumerator Shop_Loaded_StandsBehindTheCounterFacingTheDoor()
        {
            yield return LoadShop();

            Assert.AreEqual(new NVector2(-1.2f, -2.6f), Shopkeeper().Position);
            Assert.AreEqual(67.5f, Shopkeeper().FacingDegrees);
            Assert.IsFalse(Shopkeeper().IsMoving);
            Vector3 model = Object.FindAnyObjectByType<ShopkeeperView>().transform.position;
            Assert.Less(Vector3.Distance(new Vector3(-1.2f, 0f, -2.6f), model), 0.001f);
        }

        [UnityTest]
        public IEnumerator Shop_Loaded_IsSetUpForSeveralFingers()
        {
            yield return LoadShop();

            Assert.IsFalse(EventSystem.current.sendNavigationEvents);
            Assert.AreEqual(
                UIPointerBehavior.AllPointersAsIs,
                EventSystem.current.GetComponent<InputSystemUIInputModule>().pointerBehavior);

            // Only the surface may take touches on its canvas, and it lies under every other canvas.
            var view = Object.FindAnyObjectByType<TouchView>();
            Assert.AreEqual(1, view.GetComponentsInChildren<Graphic>(true).Count(g => g.raycastTarget));
            foreach (GraphicRaycaster other in
                Object.FindObjectsByType<GraphicRaycaster>(FindObjectsInactive.Include))
            {
                if (other.gameObject != view.gameObject) Assert.Greater(other.GetComponent<Canvas>().sortingOrder, 0);
            }
        }

        // AC-2

        [UnityTest]
        public IEnumerator Drag_ToTheRight_WalksToTheRightUntilTheFingerIsUp()
        {
            yield return LoadShop();
            NVector2 start = Shopkeeper().Position;

            yield return Touch(1, TouchPhase.Began, Middle);
            yield return Touch(1, TouchPhase.Moved, Middle + Vector2.right * 200f);
            yield return Wait(WalkSeconds);

            Assert.IsTrue(Shopkeeper().IsMoving);
            Assert.Greater(Shopkeeper().Position.X, start.X + 0.5f);
            Assert.AreEqual(start.Y, Shopkeeper().Position.Y, 0.01f);
            Assert.AreEqual(90f, Shopkeeper().FacingDegrees, 0.1f);

            yield return Touch(1, TouchPhase.Ended, Middle);
            yield return AssertStandsStill();
        }

        [UnityTest]
        public IEnumerator Pause_WhileWalking_StandsStillUntilANewTouch()
        {
            yield return LoadShop();
            yield return StartWalking();

            var surface = Object.FindAnyObjectByType<TouchSurface>();
            surface.SendMessage("OnApplicationPause", true);
            surface.SendMessage("OnApplicationPause", false);
            yield return Touch(1, TouchPhase.Moved, Middle + Vector2.right * 150f);
            yield return AssertStandsStill();

            yield return Touch(1, TouchPhase.Ended, Middle);
            yield return StartWalking();
            Assert.IsTrue(Shopkeeper().IsMoving);
        }

        [UnityTest]
        public IEnumerator Drag_WithTheCameraTurned_WalksWhereTheCameraLooks()
        {
            yield return LoadShop();
            Camera.main.gameObject.AddComponent<CameraTurner>();

            yield return Touch(1, TouchPhase.Began, Middle);
            yield return Touch(1, TouchPhase.Moved, Middle + Vector2.up * 100f);

            yield return WaitForFacing(90f);
        }

        [UnityTest]
        public IEnumerator Background_WhileWalking_LeavesNoSlide()
        {
            yield return LoadShop();
            _input.HoldKeys(Key.D);
            yield return Wait(0.3f);
            Assert.IsTrue(Shopkeeper().IsMoving);

            FindRoot().SendMessage("OnApplicationPause", true);
            Assert.IsFalse(Shopkeeper().IsMoving);
            FindRoot().SendMessage("OnApplicationPause", false);
        }

        [UnityTest]
        public IEnumerator Frame_WhileWalking_AllocatesNothing(
            [Values("Update", "LateUpdate")] string method, [Values] bool withFinger)
        {
            yield return LoadShop();
            if (withFinger) yield return StartWalking();
            else _input.HoldKeys(Key.D);
            yield return Wait(0.3f);
            Assert.IsTrue(Shopkeeper().IsMoving);
            var frame = (System.Action)System.Delegate.CreateDelegate(
                typeof(System.Action), FindRoot(),
                typeof(GameRoot).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));
            frame();

            Assert.That(() => frame(), Is.Not.AllocatingGCMemory());
        }

        // AC-3

        [UnityTest]
        public IEnumerator Decorate_WhileWalking_StandsStillUntilANewTouchAfterwards()
        {
            yield return LoadShop();
            yield return StartWalking();
            var decor = (DecorSession)Read(FindRoot(), "_decorSession");
            Image joystick = Object.FindAnyObjectByType<TouchView>().transform.Find("Base").GetComponent<Image>();
            Assert.IsTrue(joystick.enabled);

            decor.Enter();
            NVector2 place = Shopkeeper().Position;
            yield return Wait(0.2f);
            Assert.AreEqual(place, Shopkeeper().Position);
            Assert.IsFalse(joystick.enabled);

            decor.Exit();
            yield return Touch(1, TouchPhase.Moved, Middle + Vector2.right * 150f);
            yield return AssertStandsStill();
            Assert.AreEqual(place, Shopkeeper().Position);

            yield return Touch(1, TouchPhase.Ended, Middle);
            yield return StartWalking();
            Assert.IsTrue(Shopkeeper().IsMoving);
        }

        // AC-4

        [UnityTest]
        public IEnumerator Keys_InADevelopmentBuild_WalkAtTopSpeed(
            [Values(Key.D, Key.RightArrow, Key.A, Key.LeftArrow)] Key key)
        {
            yield return LoadShop();
            float start = Shopkeeper().Position.X;
            int side = key == Key.D || key == Key.RightArrow ? 1 : -1;

            _input.HoldKeys(key);
            yield return Wait(WalkSeconds);

            Assert.AreEqual(1f, Shopkeeper().SpeedFactor);
            Assert.Greater((Shopkeeper().Position.X - start) * side, 0.5f);

            _input.HoldKeys();
            yield return AssertStandsStill();
        }

        [UnityTest]
        public IEnumerator Keys_TwoAtOnce_WalkDiagonallyAndOppositesCancel()
        {
            yield return LoadShop();
            _input.HoldKeys(Key.S, Key.D);
            yield return WaitForFacing(135f);

            _input.HoldKeys(Key.W, Key.S);
            yield return AssertStandsStill();

            _input.HoldKeys(Key.UpArrow, Key.LeftArrow);
            yield return WaitForFacing(315f);

            _input.HoldKeys(Key.DownArrow);
            yield return WaitForFacing(180f);
        }

        [UnityTest]
        public IEnumerator Keys_WhileAFingerHolds_AreIgnored()
        {
            yield return LoadShop();
            yield return Touch(1, TouchPhase.Began, Middle);

            _input.HoldKeys(Key.D);
            yield return AssertStandsStill();
        }

        [UnityTest]
        public IEnumerator Keys_InAReleaseBuild_DoNothing()
        {
            ReleaseRoot root = CreateReleaseRoot();
            yield return Wait(0.1f);
            NVector2 start = root.State.Position;
            Assert.AreEqual(new NVector2(-1.2f, -2.6f), start);

            // This root can walk: it follows a finger.
            var finger = (FingerCapture)Read(root, "_finger");
            finger.TryPress(1, default);
            finger.Move(1, new NVector2(200f, 0f));
            yield return Wait(0.2f);
            finger.Release(1, default);
            yield return Wait(0.2f);
            Assert.Greater(root.State.Position.X, start.X);
            start = root.State.Position;

            _input.HoldKeys(Key.D);
            yield return Wait(WalkSeconds);

            Assert.IsTrue(Keyboard.current.dKey.isPressed);
            Assert.AreEqual(start, root.State.Position);
        }

        private static Vector2 Middle => new Vector2(Screen.width * 0.3f, Screen.height * 0.4f);

        private IEnumerator StartWalking()
        {
            yield return Touch(1, TouchPhase.Began, Middle);
            yield return Touch(1, TouchPhase.Moved, Middle + Vector2.right * 100f);
            yield return Wait(0.1f);
            Assert.IsTrue(Shopkeeper().IsMoving);
        }

        // Longer than the time to come to a stop, then still for a while.
        private static IEnumerator AssertStandsStill()
        {
            yield return Wait(0.2f);
            NVector2 place = Shopkeeper().Position;
            Assert.IsFalse(Shopkeeper().IsMoving);
            yield return Wait(0.2f);
            Assert.AreEqual(place, Shopkeeper().Position);
        }

        private IEnumerator Touch(int finger, TouchPhase phase, Vector2 pixels)
        {
            _input.Touch(finger, phase, pixels);
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitForFacing(float degrees)
        {
            double end = Time.realtimeSinceStartupAsDouble + 3;
            while (Mathf.Abs(Shopkeeper().FacingDegrees - degrees) > 0.5f)
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, end, $"Faces {Shopkeeper().FacingDegrees}, not {degrees}");
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private static IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
        }

        private static GameRoot FindRoot() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static IShopkeeper Shopkeeper() => (IShopkeeper)Read(FindRoot(), "_shopkeeper");

        private static object Read(GameRoot root, string field) => typeof(GameRoot)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(root);

        private ReleaseRoot CreateReleaseRoot()
        {
            var rootObject = new GameObject("Release Root");
            _created.Add(rootObject);
            rootObject.SetActive(false);
            var root = rootObject.AddComponent<ReleaseRoot>();
            var catalog = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalog);
            RequiredViews.SetField(root, "_cameraView", rootObject.AddComponent<CameraView>());
            RequiredViews.SetField(root, "_tuningAssets", RequiredTuning.Create(_created));
            RequiredViews.SetField(root, "_catalogAsset", catalog);
            RequiredViews.SetField(root, "_mapAssets", RequiredMaps.Create(_created));
            RequiredViews.SetField(root, "_faultView", rootObject.AddComponent<FaultView>());
            RequiredViews.AddTo(root, _created);
            rootObject.SetActive(true);
            return root;
        }

        // The game itself never turns the camera, so this does it after the camera view.
        [DefaultExecutionOrder(200)]
        private sealed class CameraTurner : MonoBehaviour
        {
            private void LateUpdate() => transform.rotation = Quaternion.Euler(50f, 90f, 0f);
        }

        private sealed class ReleaseRoot : GameRoot
        {
            public IShopkeeper State => ShopkeeperState;

            protected override bool IsDevelopmentBuild => false;
        }
    }
}
