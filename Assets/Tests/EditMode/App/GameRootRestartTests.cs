using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.EditMode.App
{
    /// <summary>
    /// ADR-0001: domain reload is off, so a second Play must start in the same state as the first.
    /// The project's own Play Mode setting is used, and locals of the test only survive without a reload.
    /// </summary>
    public class GameRootRestartTests
    {
        private const string ShopPath = "Assets/TapHoa/Scenes/Shop.unity";
        private const int PlayCount = 2;

        // One view switched on and one switched off.
        private const int ProbeViewCount = 2;

        // Sample assets of the probes, made again for each Play.
        private readonly List<Object> _created = new List<Object>();

        private string _saveFolder;

        // Both plays must start as new shops, and never touch the developer's own save files.
        [SetUp]
        public void SetUp()
        {
            _saveFolder = Path.Combine(Application.temporaryCachePath, "SaveTests", Guid.NewGuid().ToString("N"));
            SessionState.SetString(GameRoot.SaveFolderKey, _saveFolder);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (EditorApplication.isPlaying)
            {
                yield return new ExitPlayMode();
            }

            // Closes the shop scene. The test never saves it.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
            SessionState.EraseString(GameRoot.SaveFolderKey);
            if (Directory.Exists(_saveFolder))
            {
                Directory.Delete(_saveFolder, true);
            }
        }

        [UnityTest]
        public IEnumerator Play_Twice_StartsTheSameAndLeavesNoListeners()
        {
            EditorSceneManager.OpenScene(ShopPath);
            var listenersWhilePlaying = new List<int>();
            var listenersAfterStop = new List<int>();
            var rootsTakingCommands = new List<int>();

            for (int i = 0; i < PlayCount; i++)
            {
                yield return new EnterPlayMode(false);
                ProbeSource source = AddProbesToShop();
                yield return null;

                listenersWhilePlaying.Add(source.ListenerCount);
                rootsTakingCommands.Add(FindRoots().Count(TakesCommands));

                yield return new ExitPlayMode();

                listenersAfterStop.Add(source.ListenerCount);
            }

            CollectionAssert.AreEqual(new[] { ProbeViewCount, ProbeViewCount }, listenersWhilePlaying);
            CollectionAssert.AreEqual(new[] { 0, 0 }, listenersAfterStop);

            // The GameRoot of the shop and the probe.
            CollectionAssert.AreEqual(new[] { 2, 2 }, rootsTakingCommands);
        }

        // Added while playing: Unity cannot reliably reload scripts without a file of their own from a scene.
        private ProbeSource AddProbesToShop()
        {
            var activeView = new GameObject("Active View").AddComponent<ProbeView>();
            var inactiveObject = new GameObject("Inactive View");
            inactiveObject.SetActive(false);
            var inactiveView = inactiveObject.AddComponent<ProbeView>();

            var rootObject = new GameObject("Probe Root");
            rootObject.SetActive(false);
            var root = rootObject.AddComponent<ProbeRoot>();
            root.ProbeViews = new[] { activeView, inactiveView };
            var serialized = new SerializedObject(root);
            serialized.FindProperty("_camera").objectReferenceValue = Camera.main;
            SerializedProperty views = serialized.FindProperty("_views");
            views.arraySize = root.ProbeViews.Length;
            for (int i = 0; i < root.ProbeViews.Length; i++)
            {
                views.GetArrayElementAtIndex(i).objectReferenceValue = root.ProbeViews[i];
            }

            var catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalogAsset);
            serialized.FindProperty("_catalogAsset").objectReferenceValue = catalogAsset;
            var mapAsset = ScriptableObject.CreateInstance<ShopMapAsset>();
            _created.Add(mapAsset);
            SerializedProperty mapSlots = serialized.FindProperty("_mapAssets");
            mapSlots.arraySize = 1;
            mapSlots.GetArrayElementAtIndex(0).objectReferenceValue = mapAsset;
            serialized.FindProperty("_faultView").objectReferenceValue = rootObject.AddComponent<FaultView>();

            var tuningAssets = new TuningAsset[]
            {
                ScriptableObject.CreateInstance<MoneyTuningAsset>(),
                ScriptableObject.CreateInstance<ClockTuningAsset>(),
                ScriptableObject.CreateInstance<SaveTuningAsset>(),
                ScriptableObject.CreateInstance<SharedTuningAsset>(),
            };
            _created.AddRange(tuningAssets);
            SerializedProperty tuningSlots = serialized.FindProperty("_tuningAssets");
            tuningSlots.arraySize = tuningAssets.Length;
            for (int i = 0; i < tuningAssets.Length; i++)
            {
                tuningSlots.GetArrayElementAtIndex(i).objectReferenceValue = tuningAssets[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            rootObject.SetActive(true);
            return root.Source;
        }

        private static GameRoot[] FindRoots() =>
            SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(o => o.GetComponents<GameRoot>())
                .ToArray();

        // EntryGuard runs a command only when IsReady is true and IsFaulted is false.
        private static bool TakesCommands(GameRoot root)
        {
            bool ran = false;
            root.Run(() => ran = true);
            return ran;
        }

        private sealed class ProbeSource
        {
            public event Action Changed;

            public int ListenerCount => Changed?.GetInvocationList().Length ?? 0;
        }

        private sealed class ProbeRoot : GameRoot
        {
            public ProbeView[] ProbeViews { get; set; }

            public ProbeSource Source { get; private set; }

            protected override void Assemble()
            {
                base.Assemble();
                Source = new ProbeSource();
                foreach (ProbeView view in ProbeViews)
                {
                    view.Bind(Source);
                }
            }
        }

        private sealed class ProbeView : GameView
        {
            private ProbeSource _source;

            public void Bind(ProbeSource source)
            {
                _source = source;
                _source.Changed += OnChanged;
            }

            public override void Unbind()
            {
                if (_source != null)
                {
                    _source.Changed -= OnChanged;
                }
            }

            private void OnChanged()
            {
            }
        }
    }
}
