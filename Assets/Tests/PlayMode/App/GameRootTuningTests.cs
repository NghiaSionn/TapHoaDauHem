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
using TapHoa.Logic.Foundation;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>
    /// AC-1 to AC-4 of app-shell story 008: tuning assets in GameRoot, at startup and while playing.
    /// An error log that no test expects fails that test, so each Expect here means exactly one error.
    /// </summary>
    public class GameRootTuningTests : GameRootTestBase
    {
        private const int FramesToWait = 3;
        private const string FirstName = "FirstSample";
        private const string SecondName = "SecondSample";

        private const int StartPrice = 10;
        private const int NewPrice = 20;
        private const int BrokenPrice = PriceTuning.MinPrice - 1;
        private const int UnusualPrice = PriceTuning.MaxUsualPrice + 1;

        private readonly List<Object> _created = new List<Object>();
        private readonly List<string> _warnings = new List<string>();

        private int _originalFrameRate;

        // GameRoot sets the frame rate of the whole app.
        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
            _warnings.Clear();
            Application.logMessageReceived += KeepWarning;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= KeepWarning;
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
            Application.targetFrameRate = _originalFrameRate;
        }

        [UnityTest]
        public IEnumerator Assemble_OneAssetPerType_GivesEachTypeItsNumbers()
        {
            ProbeRoot root = StartRoot(
                CreateAsset<SecondTuningAsset>(SecondName, NewPrice),
                CreateAsset<FirstTuningAsset>(FirstName, StartPrice));

            yield return WaitFrames(FramesToWait);

            Assert.IsNotEmpty(root.PricesInTick);
            Assert.That(root.PricesInTick, Is.All.EqualTo(StartPrice));
            Assert.AreEqual(NewPrice, root.GetSecond().Value.Price);
        }

        [UnityTest]
        public IEnumerator Assemble_NoAssetOfTheType_LogsTheTypeAndNeverTicks()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"No tuning asset for FirstTuning\b"));

            ProbeRoot root = StartRoot(CreateAsset<SecondTuningAsset>(SecondName, StartPrice));
            yield return WaitFrames(FramesToWait);

            Assert.IsEmpty(root.PricesInTick);
        }

        [UnityTest]
        public IEnumerator Assemble_TwoAssetsOfOneType_LogsTheTypeAndNeverTicks()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"More than one tuning asset for FirstTuning\b"));

            ProbeRoot root = StartRoot(
                CreateAsset<FirstTuningAsset>(FirstName, StartPrice),
                CreateAsset<FirstTuningAsset>(SecondName, NewPrice));
            yield return WaitFrames(FramesToWait);

            Assert.IsEmpty(root.PricesInTick);
        }

        [UnityTest]
        public IEnumerator Assemble_EmptySlot_LogsTheSlotAndNeverTicks()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"not set: _tuningAssets\[1\]\s"));

            ProbeRoot root = StartRoot(CreateAsset<FirstTuningAsset>(FirstName, StartPrice), null);
            yield return WaitFrames(FramesToWait);

            Assert.IsEmpty(root.PricesInTick);
        }

        [UnityTest]
        public IEnumerator Assemble_TwoAssetsBreakRules_LogsBothInOneErrorAndNeverRuns()
        {
            LogAssert.Expect(LogType.Error, new Regex($"rules broken: {FirstName}: .*{SecondName}: "));

            ProbeRoot root = StartRoot(
                CreateAsset<FirstTuningAsset>(FirstName, BrokenPrice),
                CreateAsset<SecondTuningAsset>(SecondName, BrokenPrice));
            yield return WaitFrames(FramesToWait);
            bool commandRan = false;
            root.Run(() => commandRan = true);

            Assert.IsEmpty(root.PricesInTick);
            Assert.IsFalse(commandRan);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator Assemble_OnlyWarning_RunsAndLogsOneWarning()
        {
            ProbeRoot root = StartRoot(CreateAsset<FirstTuningAsset>(FirstName, UnusualPrice));
            yield return WaitFrames(FramesToWait);

            Assert.IsNotEmpty(root.PricesInTick);
            Assert.That(root.PricesInTick, Is.All.EqualTo(UnusualPrice));
            Assert.AreEqual(1, _warnings.Count(w => w.Contains(FirstName)));
        }

        [UnityTest]
        public IEnumerator Update_EditThenUndo_TicksWithTheNumbersOfTheAsset()
        {
            var asset = CreateAsset<FirstTuningAsset>(FirstName, StartPrice);
            ProbeRoot root = StartRoot(asset);
            yield return null;

            Edit(asset, NewPrice);
            yield return null;
            Assert.AreEqual(NewPrice, root.PricesInTick.Last(), "After the edit");

            Undo.PerformUndo();
            yield return null;
            Assert.AreEqual(StartPrice, asset.Read().Price, "Undo did not change the asset");
            Assert.AreEqual(StartPrice, root.PricesInTick.Last(), "After undo");
        }

        [UnityTest]
        public IEnumerator Update_RuleBroken_TicksWithTheOldNumbersAndLogsOneError()
        {
            var asset = CreateAsset<FirstTuningAsset>(FirstName, StartPrice);
            ProbeRoot root = StartRoot(asset);
            yield return null;
            int ticksBefore = root.PricesInTick.Count;
            LogAssert.Expect(LogType.Error, new Regex(FirstName));

            Edit(asset, BrokenPrice);
            yield return WaitFrames(FramesToWait);

            Assert.AreEqual(ticksBefore + FramesToWait, root.PricesInTick.Count);
            Assert.That(root.PricesInTick, Is.All.EqualTo(StartPrice));
        }

        [UnityTest]
        public IEnumerator RereadTuning_ChangeWithoutDirtyCount_TakesNewNumbers()
        {
            var asset = CreateAsset<FirstTuningAsset>(FirstName, StartPrice);
            ProbeRoot root = StartRoot(asset);
            asset.Price = NewPrice;
            yield return null;
            Assert.AreEqual(StartPrice, root.PricesInTick.Last(), "Update must not see this change");

            root.RereadTuning();
            yield return null;

            Assert.AreEqual(NewPrice, root.PricesInTick.Last());
        }

        // An edit that is saved during the pause leaves the dirty count as it was.
        [UnityTest]
        public IEnumerator Update_ChangedAndSavedDuringPause_TicksWithTheNewNumbers()
        {
            var asset = CreateAsset<FirstTuningAsset>(FirstName, StartPrice);
            ProbeRoot root = StartRoot(asset);
            yield return null;

            EditorApplication.update += EditAndResume;
            EditorApplication.isPaused = true;
            yield return WaitFrames(FramesToWait);

            Assert.IsFalse(EditorApplication.isPaused);
            Assert.AreEqual(NewPrice, root.PricesInTick.Last());

            // The editor keeps updating while the game does not.
            void EditAndResume()
            {
                if (EditorApplication.isPaused)
                {
                    EditorApplication.update -= EditAndResume;
                    asset.Price = NewPrice;
                    EditorApplication.isPaused = false;
                }
            }
        }

        [UnityTest]
        public IEnumerator RereadTuning_AssetDeleted_KeepsTickingWithTheOldNumbers()
        {
            var asset = CreateAsset<FirstTuningAsset>(FirstName, StartPrice);
            ProbeRoot root = StartRoot(asset);
            yield return null;
            int ticksBefore = root.PricesInTick.Count;
            LogAssert.Expect(LogType.Error, new Regex(FirstName));

            Object.DestroyImmediate(asset);
            root.RereadTuning();
            yield return WaitFrames(FramesToWait);

            Assert.AreEqual(ticksBefore + FramesToWait, root.PricesInTick.Count);
            Assert.That(root.PricesInTick, Is.All.EqualTo(StartPrice));
        }

        /// <summary>Edits the asset as the Inspector does, as an undo step of its own.</summary>
        private static void Edit(Object asset, int price)
        {
            Undo.IncrementCurrentGroup();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("_price").intValue = price;
            serialized.ApplyModifiedProperties();
        }
#endif

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private void KeepWarning(string text, string stackTrace, LogType type)
        {
            if (type == LogType.Warning)
            {
                _warnings.Add(text);
            }
        }

        private T CreateAsset<T>(string name, int price) where T : TuningAsset, IPriced
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            asset.name = name;
            asset.Price = price;
            return asset;
        }

        /// <summary>
        /// Creates a root with a camera, these assets and those every root needs, and switches it on.
        /// </summary>
        private ProbeRoot StartRoot(params TuningAsset[] assets)
        {
            var rootObject = new GameObject("GameRoot");
            _created.Add(rootObject);
            rootObject.SetActive(false);
            var root = rootObject.AddComponent<ProbeRoot>();

            SetField(root, "_cameraView", rootObject.AddComponent<CameraView>());

            // Last, so the tests know the index of their own assets.
            SetField(root, "_tuningAssets", assets.Concat(RequiredTuning.Create(_created)).ToArray());

            var catalogAsset = ScriptableObject.CreateInstance<ItemCatalogAsset>();
            _created.Add(catalogAsset);
            SetField(root, "_catalogAsset", catalogAsset);
            SetField(root, "_mapAssets", RequiredMaps.Create(_created));
            RequiredViews.AddTo(root, _created);
            SetField(root, "_faultView", rootObject.AddComponent<FaultView>());
            rootObject.SetActive(true);
            return root;
        }

        private static void SetField(GameRoot root, string name, object value) =>
            typeof(GameRoot).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, value);

        private sealed class ProbeRoot : GameRoot
        {
            private ITuned<FirstTuning> _first;

            public List<int> PricesInTick { get; } = new List<int>();

            public ITuned<SecondTuning> GetSecond() => GetTuned<SecondTuning>();

            protected override void Assemble()
            {
                base.Assemble();
                _first = GetTuned<FirstTuning>();
            }

            protected override void Tick()
            {
                base.Tick();
                PricesInTick.Add(_first.Value.Price);
            }
        }
    }

    /// <summary>Immutable sample numbers. GameRoot finds numbers by type, so the tests need two types.</summary>
    internal abstract class PriceTuning
    {
        public const int MinPrice = 1;
        public const int MaxUsualPrice = 100;

        // Throws for a price that breaks the rule, so reading bad numbers fails the test.
        protected PriceTuning(int price)
        {
            if (price < MinPrice)
            {
                throw new ArgumentOutOfRangeException(nameof(price));
            }

            Price = price;
        }

        public int Price { get; }
    }

    internal sealed class FirstTuning : PriceTuning
    {
        public FirstTuning(int price) : base(price)
        {
        }
    }

    internal sealed class SecondTuning : PriceTuning
    {
        public SecondTuning(int price) : base(price)
        {
        }
    }

    internal interface IPriced
    {
        /// <summary>Sets the number without raising the asset's dirty count.</summary>
        int Price { set; }
    }

    /// <summary>A sample asset for CreateInstance only: it has no file of its own, so it cannot be saved.</summary>
    internal abstract class PriceTuningAsset<T> : TuningAsset<T>, IPriced where T : PriceTuning
    {
        [SerializeField]
        private int _price = PriceTuning.MinPrice;

        public int Price
        {
            protected get => _price;
            set => _price = value;
        }

        public override void Check(List<DataProblem> problems)
        {
            if (_price < PriceTuning.MinPrice)
            {
                problems.Add(new DataProblem(Severity.Error, name, "price is too low"));
            }
            else if (_price > PriceTuning.MaxUsualPrice)
            {
                problems.Add(new DataProblem(Severity.Warning, name, "price is unusually high"));
            }
        }
    }

    internal sealed class FirstTuningAsset : PriceTuningAsset<FirstTuning>
    {
        public override FirstTuning Read() => new FirstTuning(Price);
    }

    internal sealed class SecondTuningAsset : PriceTuningAsset<SecondTuning>
    {
        public override SecondTuning Read() => new SecondTuning(Price);
    }
}
