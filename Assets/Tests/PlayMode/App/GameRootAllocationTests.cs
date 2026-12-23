using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>ADR-0001, Validation Criteria: an empty frame of GameRoot creates no garbage.</summary>
    public class GameRootAllocationTests
    {
        private const string ShopScene = "Shop";
        private const int WarmUpFrames = 10;

        private int _originalFrameRate;
        private GameObject _rootObject;
        private TuningAsset _tuningAsset;
        private TuningAsset _moneyAsset;
        private ItemCatalogAsset _catalogAsset;

        // GameRoot sets the frame rate of the whole app.
        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.DestroyImmediate(_rootObject);
            Object.DestroyImmediate(_tuningAsset);
            Object.DestroyImmediate(_moneyAsset);
            Object.DestroyImmediate(_catalogAsset);

            if (SceneManager.GetSceneByName(ShopScene).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(ShopScene);
            }

            Application.targetFrameRate = _originalFrameRate;
        }

        // Calls the method itself: the editor creates garbage of its own in a whole frame.
        [UnityTest]
        public IEnumerator EntryPoint_AfterWarmUp_AllocatesNothing([Values("Update", "LateUpdate")] string method)
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            var root = GameObject.Find("GameRoot").GetComponent<GameRoot>();

            yield return AssertAllocatesNothing(root, method);
        }

        [UnityTest]
        public IEnumerator Update_WithUnchangedTuningAsset_AllocatesNothing()
        {
            _tuningAsset = ScriptableObject.CreateInstance<FirstTuningAsset>();
            _moneyAsset = ScriptableObject.CreateInstance<MoneyTuningAsset>();
            _rootObject = new GameObject("GameRoot");
            _rootObject.SetActive(false);
            var root = _rootObject.AddComponent<GameRoot>();
            SetField(root, "_camera", _rootObject.AddComponent<Camera>());
            SetField(root, "_tuningAssets", new[] { _tuningAsset, _moneyAsset });
            _catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            SetField(root, "_catalogAsset", _catalogAsset);
            _rootObject.SetActive(true);

            yield return AssertAllocatesNothing(root, "Update");
        }

        private static void SetField(GameRoot root, string name, object value) =>
            typeof(GameRoot).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, value);

        private static IEnumerator AssertAllocatesNothing(GameRoot root, string method)
        {
            var entryPoint = (Action)Delegate.CreateDelegate(
                typeof(Action),
                root,
                typeof(GameRoot).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));
            for (int i = 0; i < WarmUpFrames; i++)
            {
                yield return null;
            }

            // A root that is not ready skips its work, and then this test would prove nothing.
            bool isRunning = false;
            root.Run(() => isRunning = true);
            Assert.IsTrue(isRunning);

            Assert.That(() => entryPoint(), Is.Not.AllocatingGCMemory());
        }
    }
}
