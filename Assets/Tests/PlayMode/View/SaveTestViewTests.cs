using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Tests.PlayMode.App;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TapHoa.Tests.PlayMode.View
{
    /// <summary>Save-load story 006: the panel for trying out saving on a phone.</summary>
    public class SaveTestViewTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";

        private int _originalFrameRate;

        [SetUp]
        public void SetUp() => _originalFrameRate = Application.targetFrameRate;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.UnloadSceneAsync(ShopScene);
            Application.targetFrameRate = _originalFrameRate;
        }

        [UnityTest]
        public IEnumerator Shop_Buttons_ChangeTheNumbers()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            string[] lines = ReadLines();
            Assert.AreEqual("Money 60, bought 0: OK", lines[0]);
            StringAssert.IsMatch("^Day 1, \\d+ s, played \\d+ s$", lines[1]);
            Assert.AreEqual("NewGame", lines[2]);

            Tap("Buy -1");
            Tap("Buy -1");
            Tap("+50");
            Tap("Buy -1");
            Tap("20 KB");

            Assert.AreEqual("Money 107, bought 3: OK", ReadLines()[0]);

            typeof(GameRoot).GetMethod("OnApplicationPause", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(GameObject.Find("GameRoot").GetComponent<GameRoot>(), new object[] { true });
            long size = new FileInfo(Path.Combine(SaveFolder, "shop.json")).Length;
            Assert.That(size, Is.InRange(15 * 1024, 20 * 1024));
        }

        [UnityTest]
        public IEnumerator Shop_FaultButton_StopsTheGame()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            LogAssert.Expect(LogType.Error, new Regex("The Fault button was tapped"));

            Tap("Fault");

            bool isRunning = false;
            GameObject.Find("GameRoot").GetComponent<GameRoot>().Run(() => isRunning = true);
            Assert.IsFalse(isRunning);
            yield return null;
            yield return null;
            Assert.IsNotNull(GameObject.Find("Fault/Pill"));
        }

        private static SaveTestView FindPanel() =>
            Object.FindObjectsByType<SaveTestView>(FindObjectsInactive.Include).Single();

        private static string[] ReadLines() =>
            FindPanel().transform.Find("Numbers").GetComponentInChildren<TMP_Text>().text.Split('\n');

        private static void Tap(string button) =>
            FindPanel().transform.Find(button).GetComponent<Button>().onClick.Invoke();
    }
}
