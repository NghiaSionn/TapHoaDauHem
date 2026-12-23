using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TapHoa.Tests.PlayMode.View
{
    /// <summary>AC-3 of app-shell story 010: the self-check screen of development builds.</summary>
    public class SelfCheckScreenTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";

        private int _originalFrameRate;
        private GameObject _parent;
        private ScreenMetrics _screen;
        private readonly List<Object> _created = new List<Object>();

        // GameRoot sets the frame rate of the whole app.
        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
            _parent = new GameObject("Parent");
            RequiredViews.CreateTouch(_created, out _screen);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.DestroyImmediate(_parent);
            foreach (Object created in _created) Object.DestroyImmediate(created);
            _created.Clear();

            if (SceneManager.GetSceneByName(ShopScene).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(ShopScene);
            }

            Application.targetFrameRate = _originalFrameRate;
        }

        [Test]
        public void Create_InDevelopmentBuild_ShowsOneLineForEachCheck()
        {
            SelfCheck check = CreateCheck();

            SelfCheckView.Create(_parent.transform, true, check, _screen);

            SelfCheckView screen = _parent.GetComponentsInChildren<SelfCheckView>().Single();
            CollectionAssert.AreEqual(check.Run().Select(r => r.Name + ": OK"), ReadLines(screen));
        }

        [Test]
        public void Create_InReleaseBuild_CreatesNothing()
        {
            SelfCheckView.Create(_parent.transform, false, CreateCheck(), _screen);

            Assert.AreEqual(0, _parent.transform.childCount);
        }

        [Test]
        public void Create_WithFailedCheck_SaysFailOnThatLineOnly()
        {
            SelfCheck check = CreateCheck();
            check.Add("Wrong", () => false);

            SelfCheckView.Create(_parent.transform, true, check, _screen);

            string[] lines = ReadLines(_parent.GetComponentInChildren<SelfCheckView>());
            CollectionAssert.AreEqual(new[] { "Wrong: FAIL" }, lines.Where(l => !l.EndsWith(": OK")));
        }

        [UnityTest]
        public IEnumerator ShopScene_Loaded_HasOneScreenWithEveryCheckOk()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);

            string[] lines = ReadLines(FindInShop<SelfCheckView>().Single());

            CollectionAssert.AreEqual(CreateCheck().Run().Select(r => r.Name + ": OK"), lines);
        }

        [UnityTest]
        public IEnumerator ShopScene_GameRootDestroyed_RemovesTheScreen()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            GameObject screen = FindInShop<SelfCheckView>().Single().gameObject;

            Object.DestroyImmediate(FindInShop<GameRoot>().Single().gameObject);

            Assert.IsTrue(screen == null);
        }

        private static SelfCheck CreateCheck() => new SelfCheck(new JsonUtilityJson());

        private static string[] ReadLines(SelfCheckView screen) =>
            screen.GetComponentInChildren<TMP_Text>().text.Split('\n');

        private static T[] FindInShop<T>() where T : Component =>
            SceneManager.GetSceneByName(ShopScene).GetRootGameObjects()
                .SelectMany(o => o.GetComponentsInChildren<T>(true))
                .ToArray();
    }
}
