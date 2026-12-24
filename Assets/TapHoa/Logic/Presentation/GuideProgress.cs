using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Remembers which of the seven first steps the player has done and picks what to point at: the next step, or after
    /// the first four a hint for a player who stands still. Rules: design/gdd/guide-hints.md; ADR-0012, section 5. Main
    /// thread only. A frame allocates nothing.
    /// </summary>
    /// <example><code>
    /// guide.Tick(time.RealDelta); // every frame, after the computer panel
    /// if (guide.TryGetTarget(out GuideTarget target)) DrawArrow(target);
    /// </code></example>
    public sealed class GuideProgress : IGuideProgress, ISaveSection
    {
        /// <summary>How many steps there are.</summary>
        public const int StepCount = 7;

        private const int Version = 1;
        private const int LastShopStep = 4;

        private readonly GuideWork _work;
        private readonly IComputerPanel _panel;
        private readonly IDecorSession _decor;
        private readonly ICheckout _checkout;
        private readonly IShopkeeper _shopkeeper;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly IRealTime _time;
        private readonly ITuned<GuideTuning> _tuning;
        private readonly IJson _json;

        // Step 1 is at index 0.
        private readonly Step[] _steps = new Step[StepCount];

        private GuideTarget? _target;
        private float _idleTime;

        /// <summary>Starts with no step done and listens to everything that ends one.</summary>
        public GuideProgress(
            GuideWork work, ICarryStack carry, IOrdering ordering, ICheckout checkout, IDecorShop shop,
            IComputerPanel panel, IDecorSession decor, IDecorateMode mode, IShopkeeper shopkeeper, IGameClock clock,
            ISaveService saves, IRealTime time, ITuned<GuideTuning> tuning, IJson json)
        {
            _work = work;
            _checkout = checkout;
            _panel = panel;
            _decor = decor;
            _shopkeeper = shopkeeper;
            _clock = clock;
            _saves = saves;
            _time = time;
            _tuning = tuning;
            _json = json;
            Clear();
            carry.BoxPickedUp += _ => Finish(1);
            carry.ItemFlew += _ => Finish(2);
            checkout.Paid += _ => Finish(3);
            ordering.OrderPlaced += _ => Finish(4);
            shop.DecorBought += _ => Finish(5);
            decor.Entered += () => Finish(6);
            mode.DecorDropped += drop =>
            {
                if (drop.FromTray) Finish(7);
            };
        }

        /// <inheritdoc/>
        public event Action<int> StepDone;

        /// <inheritdoc/>
        public string Key => "guide";

        /// <summary>After everything that the steps are about.</summary>
        public int LoadOrder => 70;

        /// <summary>True: an older list of steps only shows an arrow again.</summary>
        public bool CanRestoreFromBackup => true;

        /// <summary>True when the player has done this step, 1 to 7.</summary>
        /// <example><code>bool hasSold = guide.IsDone(3);</code></example>
        public bool IsDone(int step) => _steps[step - 1].IsDone;

        /// <inheritdoc/>
        public bool TryGetTarget(out GuideTarget target)
        {
            target = _target ?? default;
            return _target != null;
        }

        /// <summary>Picks the target of this frame.</summary>
        /// <param name="realDelta">Real seconds since the last call.</param>
        public void Tick(float realDelta)
        {
            _target = null;
            if (!_saves.IsLoaded) return;

            if (_shopkeeper.IsMoving) _idleTime = 0f;
            else if (!_clock.IsPaused) _idleTime += realDelta;

            GuideScreen screen = FindScreen();
            for (int step = 1; step <= StepCount; step++)
            {
                // Before the steps about decor, which can wait for a long time: design/gdd/guide-hints.md, 3b.
                if (step == LastShopStep + 1 && _target == null && screen == GuideScreen.Shop
                    && _work.TryFindFirstSwap(out GuideTarget swap)) _target = swap;

                if (IsDone(step) || !HasTarget(step, screen, out GuideTarget target)) continue;
                if (_target == null && IsShownOn(step, screen)) _target = target;
            }

            if (_target == null && ShouldNudge(screen) && _work.TryFindNudge(out GuideTarget nudge)) _target = nudge;
        }

        /// <inheritdoc/>
        public string Capture()
        {
            var data = new GuideSaveData { v = Version, done = new bool[StepCount] };
            for (int i = 0; i < StepCount; i++) data.done[i] = _steps[i].IsDone;
            return _json.Write(data);
        }

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out GuideSaveData data) || data.v != Version || data.done == null) return false;

            Clear();
            for (int i = 0; i < Math.Min(data.done.Length, StepCount); i++) _steps[i].IsDone = data.done[i];
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame() => Clear();

        /// <inheritdoc/>
        public void SetDamaged() => Clear();

        // While decorating only the tray, in the panel only what can be bought there and the button beside it.
        private static bool IsShownOn(int step, GuideScreen screen) => screen switch
        {
            GuideScreen.Decorating => step == 7,
            GuideScreen.GoodsTab => step >= 4 && step <= 6,
            GuideScreen.DecorTab => step >= 4 && step <= 6,
            _ => true,
        };

        private GuideScreen FindScreen()
        {
            if (_decor.IsActive) return GuideScreen.Decorating;
            if (!_panel.IsOpen) return GuideScreen.Shop;

            return _panel.Tab == PanelTab.Goods ? GuideScreen.GoodsTab : GuideScreen.DecorTab;
        }

        // Every step is looked at in every frame, or the time to keep a target would start too late.
        private bool HasTarget(int step, GuideScreen screen, out GuideTarget target)
        {
            ref Step state = ref _steps[step - 1];
            if (screen == GuideScreen.Shop) state.CellId = null;
            bool canStart = step != 5 || AreShopStepsDone();
            if (canStart && _work.TryFindStep(step, screen, out target))
            {
                state.SeenAt = _time.RealTime;
                state.Last = target;
                bool isCell = target.Kind == GuideTargetKind.GoodCell || target.Kind == GuideTargetKind.DecorCell;
                if (isCell) state.CellId = target.Id;
                return true;
            }

            if (_time.RealTime - state.SeenAt < _tuning.Value.TargetHold)
            {
                return _work.TryKeepStep(step, screen, state.CellId, state.Last, out target);
            }

            state.CellId = null;
            target = default;
            return false;
        }

        private bool ShouldNudge(GuideScreen screen) => screen == GuideScreen.Shop && AreShopStepsDone()
            && _idleTime >= _tuning.Value.IdleNudge && !_checkout.IsServing;

        private bool AreShopStepsDone()
        {
            for (int step = 1; step <= LastShopStep; step++)
            {
                if (!IsDone(step)) return false;
            }

            return true;
        }

        private void Finish(int step)
        {
            if (IsDone(step)) return;

            _steps[step - 1].IsDone = true;
            StepDone?.Invoke(step);
        }

        private void Clear()
        {
            for (int i = 0; i < StepCount; i++) _steps[i] = new Step { SeenAt = double.NegativeInfinity };
            _target = null;
            _idleTime = 0f;
        }

        private struct Step
        {
            public bool IsDone;

            // Real time of the last frame with a reason to point at it, and what it pointed at then.
            public double SeenAt;
            public GuideTarget Last;
            public string CellId;
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class GuideSaveData
        {
            public int v;
            public bool[] done;
        }
    }
}
