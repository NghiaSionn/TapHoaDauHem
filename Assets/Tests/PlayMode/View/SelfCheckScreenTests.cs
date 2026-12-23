using System.Collections;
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

        // GameRoot sets the frame rate of the whole app.
        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
            _parent = new GameObject("Parent");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.DestroyImmediate(_parent);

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

            SelfCheckView.Create(_parent.transform, true, check);

            SelfCheckView screen = _parent.GetComponentsInChildren<SelfCheckView>().Single();
            CollectionAssert.AreEqual(check.Run().Select(r => r.Name + ": OK"), ReadLines(screen));
        }

        [Test]
        public void Create_InReleaseBuild_CreatesNothing()
        {
            SelfCheckView.Create(_parent.transform, false, CreateCheck());

            Assert.AreEqual(0, _parent.transform.childCount);
        }

        [Test]
        public void Create_WithFailedCheck_SaysFailOnThatLineOnly()
        {
            SelfCheck check = CreateCheck();
            check.Add("Wrong", () => false);

            SelfCheckView.Create(_parent.transform, true, check);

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
