using System;
using System.Collections.Generic;
using System.Globalization;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Foundation;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using Object = UnityEngine.Object;

namespace TapHoa.Game.App
{
    /// <summary>
    /// The only MonoBehaviour that creates rule systems. It wires them through constructors, ticks them in a
    /// fixed order in Update and updates the views in LateUpdate. Rules: ADR-0001, sections 2 and 3.
    /// Order 100 puts it after uGUI's EventSystem (-1000), so button commands finish before the Tick of the
    /// same frame. It is also the only place that reads the engine's time, and gives it out as
    /// <see cref="IRealTime"/> (ADR-0002, section 1). Main thread only.
    /// </summary>
    /// <example><code>
    /// // The scene holds one GameRoot. Views get it at Bind as an ICommandRunner:
    /// _payButton.Bind(_checkout, this);
    /// </code></example>
    [DefaultExecutionOrder(100)]
    public class GameRoot : MonoBehaviour, ICommandRunner, IRealTime
    {
        private const int TargetFps = 30;

        [SerializeField, Tooltip("The shop camera.")]
        private Camera _camera;

        [SerializeField, Tooltip("Every view in the scene, also those that start switched off.")]
        private GameView[] _views = Array.Empty<GameView>();

        [SerializeField, Tooltip("Every tuning asset of the game, one for each type of numbers.")]
        private TuningAsset[] _tuningAssets = Array.Empty<TuningAsset>();

        [SerializeField, Tooltip("The list of every item of the game.")]
        private ItemCatalogAsset _catalogAsset;

        private readonly RealTimeCounter _realTime = new RealTimeCounter();

        private ILog _log;
        private EntryGuard _guard;
        private bool _isTimeScaleOff;

        // Created once: a method group passed on every call would allocate every frame.
        private Action _runFrame;
        private Action _updateViews;
        private Action _enterBackground;
        private Action _leaveBackground;

        private IWallClock _wallClock;
        private IRandom _gameRandom;
        private IRandom _audioRandom;
        private IJson _json;

        private GameClock _clock;

        // Kept in memory: a failed save on the way out must not count as a long absence (ADR-0002, section 2).
        private DateTime _backgroundSince;

        private TunedValue[] _tunedValues = Array.Empty<TunedValue>();

        // Set once every field has been checked. Stays empty when nothing was bound.
        private GameView[] _viewsToUnbind = Array.Empty<GameView>();

        /// <summary>
        /// Every item that passed the checks, for the constructor of a system. Read it in
        /// <see cref="Assemble"/>, after the base method. Null before that.
        /// </summary>
        /// <example><code>bool isKnown = Catalog.TryGetGood("good_noodle", out GoodDef noodle);</code></example>
        protected IItemCatalog Catalog { get; private set; }

        /// <summary>
        /// The shop's money, for the constructor of a system. Read it in <see cref="Assemble"/>, after the base
        /// method. Null before that.
        /// </summary>
        /// <example><code>_checkout = new Checkout(Wallet);</code></example>
        protected IWallet Wallet { get; private set; }

        /// <summary>
        /// The time of the game world, for the constructor of a system. Read it in <see cref="Assemble"/>, after
        /// the base method. Null before that.
        /// </summary>
        /// <example><code>_ordering = new Ordering(Clock);</code></example>
        protected IGameClock Clock => _clock;

        /// <inheritdoc/>
        public float RealDelta => _realTime.RealDelta;

        /// <inheritdoc/>
        public double RealTime => _realTime.RealTime;

        /// <inheritdoc/>
        public void Run(Action command) => _guard.Run("Command", command);

#if UNITY_EDITOR
        /// <summary>
        /// Editor only. Checks and reads every tuning asset again, changed or not. Skipped when not ready or after
        /// a fault. For the menu that loads the assets from disk.
        /// </summary>
        /// <example><code>root.RereadTuning();</code></example>
        public void RereadTuning() => _guard.Run("RereadTuning", () =>
        {
            foreach (TunedValue tunedValue in _tunedValues)
            {
                tunedValue.Reread(_log);
            }
        });
#endif

        /// <summary>
        /// Checks the scene references, then creates and wires every system. An override must call the base
        /// method first. An error here keeps the game from ever becoming ready.
        /// </summary>
        protected virtual void Assemble()
        {
            CheckSceneReferences();
            _viewsToUnbind = _views;

            // Creation order, ADR-0001. A new system goes at its place here, with the reason for that place.
            //   0 Scene components: ICameraView, IDragInput, IScreenMetrics, IDecorScreen
            //   1 ILog (in Awake, the guard needs it), IRandom (one for rules, one for audio), IWallClock,
            //     ISaveStorage, IJson, SharedTuning, ItemCatalog, FingerCapture > FloatingStick
            //   2 Wallet, GameClock > SaveService
            //   3 ShopLayout > GridPathfinder, DecorSession > Shopkeeper > Shelves > InteractionRings > CameraRig
            //   4 Ordering > CarryStack > Customers > Checkout
            //   5 MoneyRecovery > DecorShop > ComputerPanel > DecorateMode > GuideProgress
            //   6 MoneyDisplay, NoticeQueue
            _wallClock = new SystemWallClock();

            // System.Random gives n and -n the same sequence. Both seeds are 0 or more and differ in one bit,
            // so they are never equal and never such a pair.
            int seed = (int)(_wallClock.UtcNow.Ticks & int.MaxValue);
            _gameRandom = new SeededRandom(seed);
            _audioRandom = new SeededRandom(seed ^ 1);

            _json = new JsonUtilityJson();
            _tunedValues = ReadTuning();

            // Before every rule system: they take the catalog in their constructors.
            Catalog = BuildCatalog();

            // After the tuning and the JSON it takes, before every system that earns or spends.
            Wallet = CreateWallet();

            // After the tuning and the JSON it takes, before every system that reads the game time. The save-load
            // epic loads it here; until then each launch is the morning of day 1.
            _clock = new GameClock(GetTuned<ClockTuning>(), _json, _log);

            // Last: no system needs it, and every step above that can throw has passed, so a scene or tuning
            // error leaves no screen behind.
            SelfCheckView.Create(transform, Debug.isDebugBuild, new SelfCheck(_json));
        }

        /// <summary>
        /// Returns the numbers of type <typeparamref name="T"/> for the constructor of a system. Call it in
        /// <see cref="Assemble"/>, after the base method. Throws when no tuning asset gives that type.
        /// </summary>
        /// <example><code>_shopkeeper = new Shopkeeper(GetTuned&lt;WalkTuning&gt;());</code></example>
        protected ITuned<T> GetTuned<T>() where T : class
        {
            foreach (TunedValue tunedValue in _tunedValues)
            {
                if (tunedValue is TunedValue<T> match)
                {
                    return match;
                }
            }

            throw new InvalidOperationException($"No tuning asset for {typeof(T).Name}");
        }

        /// <summary>Ticks every rule system once per frame. Skipped when not ready or after a fault.</summary>
        protected virtual void Tick()
        {
            // Tick order, ADR-0001. A new system goes at its place here, with the reason for that place.
            //   1 GameClock: first, so the whole frame uses one time
            //   2 DecorateMode: before Shopkeeper, so its lock works at once
            //   3 Shopkeeper
            //   4 InteractionRings: reads the new shopkeeper position
            //   5 Ordering  6 Shelves  7 CarryStack
            //   8 Customers: before Checkout, so a customer who just reached the counter is scanned at once
            //   9 Checkout  10 ComputerPanel
            //   11 GuideProgress: picks its target after every other rule of the frame
            //   12 SaveService: last, so it captures the finished state
            _clock.Tick(_realTime.RawDelta);
        }

        /// <summary>Updates every view once per frame, after Tick. Skipped when not ready or after a fault.</summary>
        protected virtual void UpdateViews()
        {
            // LateUpdate order, ADR-0001.
            //   13 CameraRig > shopkeeper, customers, shipper > shelves, boxes, flying items > lighting
            //      > HUD, computer panel, decorate UI > guide arrow (reads button and tray positions) > audio
            //   14 SaveService.Flush
        }

        private void Awake()
        {
            Application.targetFrameRate = TargetFps;

            _log = new UnityLog();
            _guard = new EntryGuard(_log);
            _runFrame = RunFrame;
            _updateViews = UpdateViews;
            _enterBackground = EnterBackground;
            _leaveBackground = LeaveBackground;

#if UNITY_EDITOR
            EditorApplication.pauseStateChanged += RereadAfterPause;
#endif

            _guard.Assemble("Awake", () =>
            {
                Assemble();

                // Here and not in Assemble: the systems and views that an override adds must hear it too.
                _clock.AnnounceLoaded();
            });
        }

        private void Update() => _guard.Run("Update", _runFrame);

        private void LateUpdate() => _guard.Run("LateUpdate", _updateViews);

        private void OnApplicationPause(bool isPaused) =>
            _guard.Run("OnApplicationPause", isPaused ? _enterBackground : _leaveBackground);

        private void OnDestroy()
        {
#if UNITY_EDITOR
            EditorApplication.pauseStateChanged -= RereadAfterPause;
#endif

            // A view that was never active gets no OnDestroy. Unity may also have destroyed it before this
            // object, so there is no == null check here: its subscriptions still have to go.
            foreach (GameView view in _viewsToUnbind)
            {
                view.Unbind();
            }
        }

#if UNITY_EDITOR
        // Numbers edited and saved during a pause have the same dirty count as before, so Update misses them.
        private void RereadAfterPause(PauseState state)
        {
            if (state == PauseState.Unpaused)
            {
                RereadTuning();
            }
        }
#endif

        // The time comes before Tick, so every system ticks with the time of its own frame.
        private void RunFrame()
        {
#if UNITY_EDITOR
            // First, so the whole frame uses one set of numbers.
            foreach (TunedValue tunedValue in _tunedValues)
            {
                tunedValue.RereadIfChanged(_log);
            }
#endif

            _realTime.Advance(Time.unscaledDeltaTime);
            CheckTimeScale();
            Tick();
        }

        // One error per deviation, which lasts until the scale is 1 again. Logged, not thrown: an exception
        // here would stop the game.
        private void CheckTimeScale()
        {
            if (!Debug.isDebugBuild)
            {
                return;
            }

            bool isOff = Time.timeScale != 1f;
            if (isOff && !_isTimeScaleOff)
            {
                _log.Error($"timeScale is {Time.timeScale}, it must stay 1 (ADR-0002)");
            }

            _isTimeScaleOff = isOff;
        }

        // Android may report the same change twice, so each way runs only when the other one came before it.
        // Later epics add their steps here, ADR-0002: Suspend, CancelDrag, Close, save, then AddPause.
        private void EnterBackground()
        {
            if (_clock.HasPause(PauseReason.Background))
            {
                return;
            }

            _backgroundSince = _wallClock.UtcNow;
            _clock.AddPause(PauseReason.Background);
        }

        // Unity also reports a return right after Awake, with no way out before it.
        private void LeaveBackground()
        {
            if (!_clock.HasPause(PauseReason.Background))
            {
                return;
            }

            // Before the pause ends, or the clock would run on at the old time of day.
            _clock.ApplyAbsence(_backgroundSince, _wallClock.UtcNow);
            _clock.RemovePause(PauseReason.Background);
        }

        // Checks every asset before reading any, so one error names all that break a rule.
        private TunedValue[] ReadTuning()
        {
            var problems = new List<DataProblem>();
            foreach (TuningAsset asset in _tuningAssets)
            {
                asset.Check(problems);
            }

            string errors = TunedValue.Describe(problems, Severity.Error);
            if (errors.Length > 0)
            {
                throw new InvalidOperationException("Tuning rules broken: " + errors);
            }

#if UNITY_EDITOR
            string warnings = TunedValue.Describe(problems, Severity.Warning);
            if (warnings.Length > 0)
            {
                _log.Warning("Tuning warnings: " + warnings);
            }
#endif

            var tunedValues = new TunedValue[_tuningAssets.Length];
            var types = new HashSet<Type>();
            for (int i = 0; i < tunedValues.Length; i++)
            {
                tunedValues[i] = _tuningAssets[i].CreateTunedValue();
                Type type = tunedValues[i].ValueType;
                if (!types.Add(type))
                {
                    throw new InvalidOperationException($"More than one tuning asset for {type.Name}");
                }
            }

            return tunedValues;
        }

        private Wallet CreateWallet()
        {
            var wallet = new Wallet(_log, GetTuned<MoneyTuning>(), _json);

            // Only until the save-load epic: its SaveService decides between a new game and a saved one, and this
            // line would overwrite the loaded balance. Remove it then.
            wallet.SetNewGame();
            return wallet;
        }

        // A broken item is left out and logged in every build, and the game goes on (ADR-0003, section 3).
        private IItemCatalog BuildCatalog()
        {
            var goods = new List<GoodSource>();
            var decors = new List<DecorSource>();
            var emptySlots = new List<(string ListName, int Index)>();
            var problems = new List<DataProblem>();
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            _catalogAsset.ReadSources(goods, decors, emptySlots);
            ItemCatalog catalog = CatalogRules.Build(goods, decors, problems);
            stopwatch.Stop();

            foreach ((string listName, int index) in emptySlots)
            {
                _log.Error($"Catalog: empty slot in {listName} at index {index}");
            }

            foreach (DataProblem problem in problems)
            {
                string text = $"Catalog: {problem.Source}: {problem.Message}";
                if (problem.Severity == Severity.Error) _log.Error(text);
                else _log.Warning(text);
            }

            if (Debug.isDebugBuild)
            {
                string time = stopwatch.Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture);
                _log.Info($"Catalog: {goods.Count + decors.Count} items, {time} ms");
            }

            return catalog;
        }

        // Unity's == null also catches an empty Inspector slot and a destroyed object. ?? does not.
        private void CheckSceneReferences()
        {
            var missing = new List<string>();

            if (_camera == null)
            {
                missing.Add(nameof(_camera));
            }

            AddEmptySlots(_views, nameof(_views), missing);
            AddEmptySlots(_tuningAssets, nameof(_tuningAssets), missing);

            if (_catalogAsset == null)
            {
                missing.Add(nameof(_catalogAsset));
            }

            if (missing.Count > 0)
            {
                throw new InvalidOperationException("GameRoot fields not set: " + string.Join(", ", missing));
            }
        }

        private static void AddEmptySlots(Object[] slots, string field, List<string> missing)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    missing.Add($"{field}[{i}]");
                }
            }
        }
    }
}
