using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.View;
using TapHoa.Logic.Foundation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>ADR-0012, section 8. The scene is the real one, opened where nobody sees it and never saved.</summary>
    public class FontCheckTests
    {
        private const string Vowels = "aăâeêioôơuưy";
        private const string Accents = "\u0300\u0301\u0303\u0309\u0323";

        private Scene _scene;

        private static TMP_FontAsset GameFont => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontCheck.FontPath);

        [SetUp]
        public void SetUp() => _scene = EditorSceneManager.OpenPreviewScene(ShopSceneCheck.GamePath);

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(_scene);

        [Test]
        public void Run_DataOfTheGame_FindsNothing() =>
            Assert.IsEmpty(Lines(FontCheck.Run(DataCheck.ProjectFolder)));

        [Test]
        public void CheckScene_SceneOfTheGame_FindsNothing() => Assert.IsEmpty(Lines(FontCheck.CheckScene(_scene)));

        [Test]
        public void CheckText_EveryVietnameseLetter_IsInTheFont()
        {
            string letters = Vowels + "đ"
                + string.Concat(Vowels.SelectMany(v => Accents.Select(a => (v.ToString() + a).Normalize())));
            Assert.AreEqual(73, letters.Length);

            Assert.IsEmpty(Check(letters + letters.ToUpperInvariant()));
        }

        [Test]
        public void CheckText_LettersNotInTheFont_NamesEachOnce() =>
            CollectionAssert.AreEqual(new[] { "text: the font does not have: 米 ♥" }, Check("Mì 米米 ♥"));

        [Test]
        public void CheckText_LooseAccents_OneError() =>
            CollectionAssert.AreEqual(
                new[] { "text: has loose accents, type it again with a Unicode keyboard" },
                Check("Mì gói".Normalize(NormalizationForm.FormD)));

        [TestCase("")]
        [TestCase(null)]
        [TestCase("Hai\ndòng")]
        public void CheckText_NothingToDraw_FindsNothing(string text) => Assert.IsEmpty(Check(text));

        [Test]
        public void CheckScene_TextWithAnotherFont_NamesIt()
        {
            TMP_Text text = Texts().First(t => t.name == "Price");
            text.font = TMP_Settings.defaultFontAsset;

            CollectionAssert.AreEqual(
                new[] { "Price: uses the font LiberationSans SDF, not the one of the game" },
                Lines(FontCheck.CheckScene(_scene)));
        }

        [Test]
        public void CheckScene_MaterialOfAnotherFont_NamesIt()
        {
            TMP_Text text = Texts().First(t => t.name == "Price");
            text.fontSharedMaterial = TMP_Settings.defaultFontAsset.material;

            CollectionAssert.AreEqual(
                new[] { "Price: its material belongs to another font" }, Lines(FontCheck.CheckScene(_scene)));
        }

        [Test]
        public void CheckScene_BoldText_NamesIt()
        {
            Texts().First(t => t.name == "Price").fontStyle = FontStyles.Bold;

            CollectionAssert.AreEqual(new[] { "Price: must not be bold" }, Lines(FontCheck.CheckScene(_scene)));
        }

        [Test]
        public void CheckScene_FaultLineWithoutFont_NamesIt()
        {
            FaultView fault = _scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<FaultView>(true)).First(view => view != null);
            var view = new SerializedObject(fault);
            view.FindProperty("_font").objectReferenceValue = null;
            view.ApplyModifiedPropertiesWithoutUndo();

            CollectionAssert.AreEqual(
                new[] { fault.name + ": uses the font (none), not the one of the game" },
                Lines(FontCheck.CheckScene(_scene)));
        }

        private IEnumerable<TMP_Text> Texts() =>
            _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true));

        private static string[] Check(string text)
        {
            var problems = new List<DataProblem>();
            FontCheck.CheckText(GameFont, "text", text, problems);
            return Lines(problems);
        }

        private static string[] Lines(IEnumerable<DataProblem> problems) =>
            problems.Select(problem => problem.Source + ": " + problem.Message).ToArray();
    }
}
