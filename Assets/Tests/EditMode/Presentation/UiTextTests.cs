using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>The texts of the screens. ADR-0012, section 8.</summary>
    public class UiTextTests
    {
        private UiTextAsset _texts;

        [SetUp]
        public void SetUp()
        {
            _texts = ScriptableObject.CreateInstance<UiTextAsset>();
            _texts.name = "Texts";
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_texts);

        [Test]
        public void Check_TextsOfTheGame_AreThoseOfTheGdd()
        {
            var texts = AssetDatabase.LoadAssetAtPath<UiTextAsset>("Assets/TapHoa/Data/UiTexts.asset");
            Assert.IsNotNull(texts);
            Assert.IsEmpty(ProblemsOf(texts));
            Assert.AreEqual("Sổ sách tiệm cũ bị ướt mất rồi, mở tiệm mới nha!", texts.Get(UiTextId.SaveBroken));
            Assert.AreEqual(
                "Sổ cũ của bản game mới hơn, đọc hổng được. Mở tiệm mới nha!", texts.Get(UiTextId.SaveFromNewerVersion));
            Assert.AreEqual("Ui, tiệm vấp hoài! Chạm để mở lại", texts.Get(UiTextId.Fault));
        }

        [Test]
        public void Check_NothingWritten_OneErrorForEachText()
        {
            Assert.AreEqual(3, ProblemsOf(_texts).Length);
            Assert.AreEqual("", _texts.Get(UiTextId.Fault));
        }

        [TestCase(" ", "Error SaveBroken has no text")]
        [TestCase("ướt", "Error SaveBroken has loose accents, type it again with a Unicode keyboard")]
        public void Check_OneBadText_SaysWhy(string text, string expected)
        {
            Write((UiTextId.Fault, "a"), (UiTextId.SaveBroken, text.Normalize(NormalizationForm.FormD)),
                (UiTextId.SaveFromNewerVersion, "b"));
            CollectionAssert.AreEqual(new[] { expected }, ProblemsOf(_texts));
        }

        [Test]
        public void Check_TextThereTwice_OneError()
        {
            Write((UiTextId.Fault, "a"), (UiTextId.SaveBroken, "b"), (UiTextId.SaveFromNewerVersion, "c"),
                (UiTextId.Fault, "d"));
            CollectionAssert.AreEqual(new[] { "Error Fault is there 2 times, not once" }, ProblemsOf(_texts));
            Assert.AreEqual("a", _texts.Get(UiTextId.Fault));
        }

        private static string[] ProblemsOf(UiTextAsset texts)
        {
            var problems = new List<DataProblem>();
            texts.Check(problems);
            return problems.Select(problem => $"{problem.Severity} {problem.Message}").ToArray();
        }

        private void Write(params (UiTextId Id, string Text)[] lines)
        {
            var serialized = new SerializedObject(_texts);
            SerializedProperty list = serialized.FindProperty("_lines");
            list.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("Id").intValue = (int)lines[i].Id;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("Text").stringValue = lines[i].Text;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
