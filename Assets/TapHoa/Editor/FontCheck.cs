using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Finds texts that the font of the game cannot draw, and screens that use another font. The font is baked, so
    /// a letter that is not in it would show up as an empty box. Rules: ADR-0012, section 8. Main thread only.
    /// </summary>
    public static class FontCheck
    {
        /// <summary>The one font of the game.</summary>
        public const string FontPath = "Assets/TapHoa/Art/Fonts/Baloo2-ExtraBold SDF.asset";

        // What the code itself puts together: 999,9tr, +15k, 0/6, ×2.
        private const string BuiltInCode = "0123456789+,/×ktr";

        /// <summary>Checks the font and every text in the data under a folder.</summary>
        /// <example><code>problems.AddRange(FontCheck.Run(DataCheck.ProjectFolder));</code></example>
        public static List<DataProblem> Run(string rootFolder)
        {
            var problems = new List<DataProblem>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                Error(problems, FontPath, "the font is missing");
                return problems;
            }

            CheckFont(font, problems);
            CheckText(font, font.name, BuiltInCode, problems);
            foreach (UiTextAsset texts in DataCheck.LoadAll<UiTextAsset>(rootFolder))
            {
                foreach (UiTextId id in (UiTextId[])Enum.GetValues(typeof(UiTextId)))
                {
                    CheckText(font, texts.name + "." + id, texts.Get(id), problems);
                }
            }

            foreach (GoodAsset good in DataCheck.LoadAll<GoodAsset>(rootFolder))
            {
                CheckText(font, good.name, good.ToSource().ShortName, problems);
            }

            foreach (DecorAsset decor in DataCheck.LoadAll<DecorAsset>(rootFolder))
            {
                CheckText(font, decor.name, decor.ToSource().ShortName, problems);
            }

            foreach (RegularsAsset regulars in DataCheck.LoadAll<RegularsAsset>(rootFolder))
            {
                foreach (string name in regulars.ReadNames()) CheckText(font, regulars.name + ".names", name, problems);
                foreach (SpeechTopic topic in regulars.ReadTopics())
                {
                    CheckText(font, regulars.name + "." + topic.Id, string.Concat(topic.Lines), problems);
                }
            }

            foreach (FunnyGuestsAsset funny in DataCheck.LoadAll<FunnyGuestsAsset>(rootFolder))
            {
                foreach (FunnyGuest guest in funny.Read())
                {
                    CheckText(font, funny.name + "." + guest.Guest.Id, string.Concat(guest.Lines), problems);
                }
            }

            return problems;
        }

        /// <summary>Checks that every text of an open scene uses the font of the game.</summary>
        /// <example><code>
        /// problems.AddRange(ShopSceneCheck.Run(ShopSceneCheck.GamePath, FontCheck.CheckScene));
        /// </code></example>
        public static List<DataProblem> CheckScene(Scene scene)
        {
            var problems = new List<DataProblem>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    CheckUse(text.name, text.font, text.fontSharedMaterial, font, problems);

                    // The font has one weight, the heaviest. Bold would only smear it and push the letters apart.
                    if ((text.fontStyle & FontStyles.Bold) != 0) Error(problems, text.name, "must not be bold");
                }

                // It makes its text while the game runs.
                foreach (FaultView fault in root.GetComponentsInChildren<FaultView>(true))
                {
                    var used = (TMP_FontAsset)new SerializedObject(fault).FindProperty("_font").objectReferenceValue;
                    CheckUse(fault.name, used, used == null ? null : used.material, font, problems);
                }
            }

            return problems;
        }

        /// <summary>Adds an Error for loose accents, or for the letters the font does not have.</summary>
        /// <example><code>FontCheck.CheckText(font, "good_noodle", "Mì gói", problems);</code></example>
        public static void CheckText(TMP_FontAsset font, string source, string text, List<DataProblem> problems)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (!text.IsNormalized(NormalizationForm.FormC))
            {
                Error(problems, source, "has loose accents, type it again with a Unicode keyboard");
                return;
            }

            char[] missing = text.Distinct()
                .Where(letter => !char.IsControl(letter) && !font.HasCharacter(letter)).ToArray();
            if (missing.Length > 0)
            {
                Error(problems, source, "the font does not have: " + string.Join(" ", missing));
            }
        }

        private static void CheckFont(TMP_FontAsset font, List<DataProblem> problems)
        {
            if (font.atlasPopulationMode != AtlasPopulationMode.Static) Error(problems, font.name, "must be Static");
            if (font.fallbackFontAssetTable != null && font.fallbackFontAssetTable.Count > 0)
            {
                Error(problems, font.name, "must have no fallback font");
            }
        }

        private static void CheckUse(
            string source, TMP_FontAsset used, Material material, TMP_FontAsset font, List<DataProblem> problems)
        {
            if (used != font)
            {
                Error(problems, source, $"uses the font {(used == null ? "(none)" : used.name)}, not the one of the game");
            }
            else if (font != null && (material == null || material.mainTexture != font.atlasTexture))
            {
                Error(problems, source, "its material belongs to another font");
            }
        }

        private static void Error(List<DataProblem> problems, string source, string message) =>
            problems.Add(new DataProblem(Severity.Error, source, message));
    }
}
