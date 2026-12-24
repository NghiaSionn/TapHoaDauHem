using System.Linq;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>
    /// ADR-0012, section 9. The broken screens are the real ones, opened where nobody sees them and never saved.
    /// </summary>
    public class UiSceneCheckTests
    {
        private const string Exit = "UI/SafeArea/Decor/Exit";
        private const string Close = "UI/SafeArea/Panel/Panel/Bar/Close";

        private Scene _scene;

        [SetUp]
        public void SetUp() => _scene = EditorSceneManager.OpenPreviewScene(ShopSceneCheck.GamePath);

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(_scene);

        [Test]
        public void Check_SceneOfTheGame_FindsNothing() => Assert.IsEmpty(Problems());

        [Test]
        public void Check_ButtonOneDpTooLow_SaysHowBigItIs()
        {
            var back = (RectTransform)Find(Exit + "/Back");
            back.sizeDelta = new Vector2(72f, 47f);
            CollectionAssert.AreEqual(new[] { Exit + ": can be touched on 72 x 47 dp, not 48 x 48" }, Problems());
            back.sizeDelta = new Vector2(48f, 48f);
            Assert.IsEmpty(Problems());
        }

        [Test]
        public void Check_ButtonWithoutItsWiderTouchArea_IsTooSmall()
        {
            Find(Close + "/Back").GetComponent<Graphic>().raycastPadding = Vector4.zero;
            CollectionAssert.AreEqual(new[] { Close + ": can be touched on 42 x 42 dp, not 48 x 48" }, Problems());
        }

        [Test]
        public void Check_ButtonThatTakesNoTouches_OneError()
        {
            Find(Exit + "/Back").GetComponent<Graphic>().raycastTarget = false;
            CollectionAssert.AreEqual(new[] { Exit + ": can be touched on 0 x 0 dp, not 48 x 48" }, Problems());
        }

        [Test]
        public void Check_EmptySlot_NamesTheObjectAndTheSlot()
        {
            var view = new SerializedObject(Find("UI/SafeArea/Panel").GetComponent<PanelView>());
            view.FindProperty("_close").objectReferenceValue = null;
            view.ApplyModifiedPropertiesWithoutUndo();
            CollectionAssert.AreEqual(new[] { "UI/SafeArea/Panel: PanelView._close is empty" }, Problems());
        }

        [Test]
        public void Check_PictureThatTakesTouches_OneError()
        {
            Find("UI/SafeArea/Decor/Tray/Back").GetComponent<Graphic>().raycastTarget = true;
            CollectionAssert.AreEqual(
                new[] { "UI/SafeArea/Decor/Tray/Back: takes touches but is no button" }, Problems());
        }

        [TestCase(typeof(Animator))]
        [TestCase(typeof(Mask))]
        [TestCase(typeof(ContentSizeFitter))]
        [TestCase(typeof(HorizontalLayoutGroup))]
        public void Check_ComponentThatIsNotAllowed_OneError(System.Type type)
        {
            Find("UI/SafeArea/Decor/Tray").gameObject.AddComponent(type);
            CollectionAssert.AreEqual(new[] { $"UI/SafeArea/Decor/Tray: {type.Name} is not allowed" }, Problems());
        }

        private string[] Problems() =>
            UiSceneCheck.Check(_scene).Select(problem => $"{problem.Source}: {problem.Message}").ToArray();

        private Transform Find(string path)
        {
            int end = path.IndexOf('/');
            Transform root = _scene.GetRootGameObjects().Single(part => part.name == path.Substring(0, end)).transform;
            return root.Find(path.Substring(end + 1));
        }
    }
}
