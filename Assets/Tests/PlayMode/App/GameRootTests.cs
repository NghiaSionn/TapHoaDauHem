using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>
    /// ADR-0001, sections 2 and 3. Probes get into GameRoot through a subclass in this assembly,
    /// and scene references through the serialized fields, as the Inspector does.
    /// </summary>
    public class GameRootTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const int FramesToWait = 3;

        private readonly List<Object> _created = new List<Object>();

        private int _originalFrameRate;

        // Read from the class, so a required field added later is tested too.
        private static IEnumerable<string> SceneFields => typeof(GameRoot)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(f => f.IsDefined(typeof(SerializeField)))
            .Select(f => f.Name);

        // GameRoot sets the frame rate of the whole app.
        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();

            if (SceneManager.GetSceneByName(ShopScene).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(ShopScene);
            }

            Application.targetFrameRate = _originalFrameRate;
        }

        [UnityTest]
        public IEnumerator Awake_OneFieldMissing_LogsItsNameAndNeverRuns(
            [ValueSource(nameof(SceneFields))] string field, [Values] bool destroyed)
        {
            ProbeRoot root = CreateRoot();
            string label = Clear(root, field, destroyed);
            LogAssert.Expect(LogType.Error, new Regex("not set: " + Regex.Escape(label) + @"\s"));

            root.gameObject.SetActive(true);
            yield return WaitFrames(FramesToWait);
            root.Run(() => root.Record("Command"));

            Assert.IsEmpty(root.Calls);
        }

        [UnityTest]
        public IEnumerator Awake_SeveralFieldsMissing_LogsEveryName()
        {
            ProbeRoot root = CreateRoot();
            string[] labels = SceneFields.Select(f => Clear(root, f, destroyed: false)).ToArray();
            LogAssert.Expect(
                LogType.Error, new Regex("not set: " + Regex.Escape(string.Join(", ", labels)) + @"\s"));

            root.gameObject.SetActive(true);
            yield return WaitFrames(FramesToWait);

            Assert.Greater(labels.Length, 1);
            Assert.IsEmpty(root.Calls);
        }

        [UnityTest]
        public IEnumerator Frame_ButtonsPressed_RunsCommandsThenTickThenViews()
        {
            ProbeRoot root = CreateRoot();
            Button button = Create<Button>("Button");
            button.onClick.AddListener(() => root.Run(() => root.Record("Command")));
            root.gameObject.SetActive(true);

            // The late one, at order 99, also proves that the attribute works on the subclass.
            Create<EarlyPresser>("Early").Target = button;
            Create<LatePresser>("Late").Target = button;
            yield return WaitFrames(FramesToWait);

            int frame = root.Calls.First(c => c.Name == "Command").Frame;
            CollectionAssert.AreEqual(
                new[] { "Command", "Command", "Tick", "Views" },
                root.Calls.Where(c => c.Frame == frame).Select(c => c.Name));
        }

        [Test]
        public void ExecutionOrder_OfGameRoot_Is100()
        {
            var attribute = typeof(GameRoot).GetCustomAttribute<DefaultExecutionOrder>();

            Assert.AreEqual(100, attribute.order);
        }

        [UnityTest]
        public IEnumerator OnDestroy_ActiveAndInactiveViews_UnbindsBoth()
        {
            ProbeRoot root = CreateRoot();
            root.gameObject.SetActive(true);
            yield return null;
            ProbeSource source = root.Source;
            Assert.AreEqual(2, source.ListenerCount);

            Object.DestroyImmediate(root.gameObject);

            Assert.AreEqual(1, root.ActiveView.UnbindCount);
            Assert.AreEqual(1, root.InactiveView.UnbindCount);
            Assert.AreEqual(0, source.ListenerCount);

            // The active view unbinds a second time in its own OnDestroy. An error here fails the test.
            Object.DestroyImmediate(root.ActiveView.gameObject);
            Assert.AreEqual(2, root.ActiveView.UnbindCount);
        }

        [UnityTest]
        public IEnumerator OnDestroy_ViewsDestroyedFirst_LeavesNoListeners()
        {
            ProbeRoot root = CreateRoot();
            root.gameObject.SetActive(true);
            yield return null;
            ProbeSource source = root.Source;

            // Unity picks the order when a scene unloads, so the views may go before GameRoot.
            Object.DestroyImmediate(root.ActiveView.gameObject);
            Object.DestroyImmediate(root.InactiveView.gameObject);
            Object.DestroyImmediate(root.gameObject);

            Assert.AreEqual(0, source.ListenerCount);
        }

        [UnityTest]
        public IEnumerator ShopScene_LoadedByName_HasReadyGameRootCameraAndEventSystem()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;

            GameRoot root = FindInShop<GameRoot>();
            bool ran = false;
            root.Run(() => ran = true);

            Assert.IsTrue(ran, "GameRoot is not ready or has faulted");
            Assert.AreEqual(0, SceneManager.GetSceneByName(ShopScene).buildIndex, "The app starts in scene 0");

            // The photo of the day has two cameras of its own, switched off.
            Assert.IsTrue(FindInShop<CameraView>().GetComponent<Camera>().enabled);
            Assert.AreEqual(
                "InputSystemUIInputModule", FindInShop<EventSystem>().GetComponent<BaseInputModule>().GetType().Name);
        }

        private static T FindInShop<T>() where T : Component =>
            SceneManager.GetSceneByName(ShopScene).GetRootGameObjects()
                .SelectMany(o => o.GetComponentsInChildren<T>())
                .Single();

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        /// <summary>Returns a switched off root with every field set, one view on and one view off.</summary>
        private ProbeRoot CreateRoot()
        {
            var rootObject = new GameObject("GameRoot");
            _created.Add(rootObject);
            rootObject.SetActive(false);
            var root = rootObject.AddComponent<ProbeRoot>();
            root.ActiveView = Create<ProbeView>("Active View");
            root.InactiveView = Create<ProbeView>("Inactive View", active: false);

            var tuningAsset = ScriptableObject.CreateInstance<FirstTuningAsset>();
            _created.Add(tuningAsset);

            var catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalogAsset);

            Field("_cameraView").SetValue(root, Create<CameraView>("Camera"));
            Field("_views").SetValue(root, new GameView[] { root.ActiveView, root.InactiveView });
            
            // First, so clearing slot 0 takes away an asset that no system asks for.
            TuningAsset[] tuningAssets = RequiredTuning.Create(_created).Prepend(tuningAsset).ToArray();
            Field("_tuningAssets").SetValue(root, tuningAssets);
            Field("_catalogAsset").SetValue(root, catalogAsset);
            Field("_mapAssets").SetValue(root, RequiredMaps.Create(_created));
            RequiredViews.AddTo(root, _created);

            // The lists of shelves and rings may be empty, but a slot in them may not.
            var good = ScriptableObject.CreateInstance<GoodAsset>();
            _created.Add(good);
            RequiredViews.SetField(good, "_id", "good_first");
            GoodModel model = Create<GoodModel>("Good Model", active: false);
            RequiredViews.SetField(model, "_good", good);
            RequiredViews.SetField(root, "_goodModels", new[] { model });
            RequiredViews.SetField(root, "_shelfViews", new[] { RequiredViews.CreateShelf(good, _created) });
            RequiredViews.SetField(root, "_ringViews", new[] { RequiredViews.CreateRing(_created) });
            Field("_faultView").SetValue(root, Create<FaultView>("Fault View"));
            return root;
        }

        private T Create<T>(string name, bool active = true) where T : Component
        {
            var created = new GameObject(name);
            _created.Add(created);
            created.SetActive(active);
            return created.AddComponent<T>();
        }

        private static FieldInfo Field(string name) =>
            typeof(GameRoot).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Empties a field, or the first slot of an array field, or destroys what it points to.
        /// Returns the name that the log must show.
        /// </summary>
        private static string Clear(GameRoot root, string name, bool destroyed)
        {
            object value = Field(name).GetValue(root);
            var slots = value as Object[];

            // A shop may do without shelves for the player, so the root of these tests has none.
            if (slots != null && slots.Length == 0)
            {
                var shelf = new GameObject("Shelf Of The Player", typeof(ShelfView)).GetComponent<ShelfView>();
                shelf.transform.SetParent(root.transform);
                slots = new[] { shelf };
                Field(name).SetValue(root, slots);
            }

            if (destroyed)
            {
                Object.DestroyImmediate(slots == null ? (Object)value : slots[0]);
            }
            else if (slots == null)
            {
                Field(name).SetValue(root, null);
            }
            else
            {
                slots[0] = null;
            }

            return slots == null ? name : name + "[0]";
        }

        private readonly struct Call
        {
            public Call(string name, int frame)
            {
                Name = name;
                Frame = frame;
            }

            public string Name { get; }

            public int Frame { get; }
        }

        private sealed class ProbeSource
        {
            public event Action Changed;

            public int ListenerCount => Changed?.GetInvocationList().Length ?? 0;
        }

        private sealed class ProbeRoot : GameRoot
        {
            public List<Call> Calls { get; } = new List<Call>();

            public ProbeView ActiveView { get; set; }

            public ProbeView InactiveView { get; set; }

            public ProbeSource Source { get; private set; }

            public void Record(string name) => Calls.Add(new Call(name, Time.frameCount));

            protected override void Assemble()
            {
                base.Assemble();
                Source = new ProbeSource();
                ActiveView.Bind(Source);
                InactiveView.Bind(Source);
            }

            protected override void Tick()
            {
                base.Tick();
                Record("Tick");
            }

            protected override void UpdateViews()
            {
                base.UpdateViews();
                Record("Views");
            }
        }

        private sealed class ProbeView : GameView
        {
            private ProbeSource _source;

            public int UnbindCount { get; private set; }

            public void Bind(ProbeSource source)
            {
                _source = source;
                _source.Changed += OnChanged;
            }

            public override void Unbind()
            {
                UnbindCount++;
                if (_source != null)
                {
                    _source.Changed -= OnChanged;
                }
            }

            private void OnChanged()
            {
            }
        }

        // Presses once, in its first Update.
        private abstract class Presser : MonoBehaviour
        {
            public Button Target { get; set; }

            private void Update()
            {
                Target.onClick.Invoke();
                enabled = false;
            }
        }

        // The order of uGUI's EventSystem.
        [DefaultExecutionOrder(-1000)]
        private sealed class EarlyPresser : Presser
        {
        }

        [DefaultExecutionOrder(99)]
        private sealed class LatePresser : Presser
        {
        }
    }
}
