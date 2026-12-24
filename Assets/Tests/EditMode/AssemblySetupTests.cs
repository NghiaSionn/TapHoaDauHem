using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TapHoa.Tests.EditMode
{
    /// <summary>ADR-0001 section 1: the five assemblies exist and keep their agreed settings.</summary>
    public class AssemblySetupTests
    {
        private const string LogicPath = "Assets/TapHoa/Logic/TapHoa.Logic.asmdef";
        private const string GamePath = "Assets/TapHoa/Game/TapHoa.Game.asmdef";
        private const string EditorPath = "Assets/TapHoa/Editor/TapHoa.Editor.asmdef";
        private const string EditModePath = "Assets/Tests/EditMode/TapHoa.Tests.EditMode.asmdef";
        private const string PlayModePath = "Assets/Tests/PlayMode/TapHoa.Tests.PlayMode.asmdef";

        [TestCase(LogicPath, "TapHoa.Logic")]
        [TestCase(GamePath, "TapHoa.Game")]
        [TestCase(EditorPath, "TapHoa.Editor")]
        [TestCase(EditModePath, "TapHoa.Tests.EditMode")]
        [TestCase(PlayModePath, "TapHoa.Tests.PlayMode")]
        public void Asmdef_HasAgreedName_AndIsNotAutoReferenced(string path, string expectedName)
        {
            Asmdef asmdef = Read(path);

            Assert.AreEqual(expectedName, asmdef.name);
            Assert.IsFalse(asmdef.autoReferenced);
        }

        [TestCase(LogicPath, new string[0])]
        [TestCase(GamePath, new[] { "TapHoa.Logic", "UnityEngine.UI", "Unity.TextMeshPro", "Unity.InputSystem" })]
        [TestCase(EditorPath, new[] { "TapHoa.Logic", "TapHoa.Game", "UnityEngine.UI", "Unity.TextMeshPro" })]
        [TestCase(EditModePath, new[] { "TapHoa.Logic", "TapHoa.Game", "TapHoa.Editor", "UnityEngine.UI", "Unity.TextMeshPro", "UnityEngine.TestRunner", "UnityEditor.TestRunner" })]
        [TestCase(PlayModePath, new[] { "TapHoa.Logic", "TapHoa.Game", "UnityEngine.UI", "Unity.TextMeshPro", "Unity.InputSystem", "UnityEngine.TestRunner" })]
        public void Asmdef_References_MatchAdr(string path, string[] expected)
        {
            // ADR-0001 lets Game add URP when it needs it, so URP is not compared.
            string[] actual = Read(path).references
                .Where(r => path != GamePath || !r.StartsWith("Unity.RenderPipelines."))
                .ToArray();

            CollectionAssert.AreEquivalent(expected, actual);
        }

        [Test]
        public void LogicAsmdef_EngineAndPrecompiledReferences_AreOff()
        {
            Asmdef asmdef = Read(LogicPath);

            Assert.IsTrue(asmdef.noEngineReferences);
            Assert.IsTrue(asmdef.overrideReferences);
            Assert.IsEmpty(asmdef.precompiledReferences);
        }

        [Test]
        public void EditorAsmdef_IsEditorOnly_AndUsesEditorToolsNamespace()
        {
            Asmdef asmdef = Read(EditorPath);

            CollectionAssert.AreEqual(new[] { "Editor" }, asmdef.includePlatforms);
            Assert.AreEqual("TapHoa.EditorTools", asmdef.rootNamespace);
        }

        // A platform limit or a define would leave the assembly out of the APK while every editor test stays green.
        [TestCase(LogicPath)]
        [TestCase(GamePath)]
        public void GameplayAsmdef_HasNoPlatformOrDefineLimits(string path)
        {
            Asmdef asmdef = Read(path);

            Assert.IsEmpty(asmdef.includePlatforms);
            Assert.IsEmpty(asmdef.excludePlatforms);
            Assert.IsEmpty(asmdef.defineConstraints);
        }

        private static Asmdef Read(string path) => JsonUtility.FromJson<Asmdef>(File.ReadAllText(path));

        // Field names match the keys in the asmdef JSON. JsonUtility fills them.
#pragma warning disable 0649
        [Serializable]
        private class Asmdef
        {
            public string name;
            public string rootNamespace;
            public string[] references;
            public string[] includePlatforms;
            public string[] excludePlatforms;
            public string[] defineConstraints;
            public string[] precompiledReferences;
            public bool overrideReferences;
            public bool noEngineReferences;

            // Unity treats a missing key as true, so a missing key must fail the test.
            public bool autoReferenced = true;
        }
#pragma warning restore 0649
    }
}
