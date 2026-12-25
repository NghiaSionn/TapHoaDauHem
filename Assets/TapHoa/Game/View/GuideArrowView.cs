using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The guide arrow over things in the shop, over the decorate button and over the tray. The computer panel draws its
    /// own. Rules: design/gdd/guide-hints.md, 5 to 7 and 9; ADR-0012, section 5. Main thread only.
    /// </summary>
    /// <example><code>guideArrowView.LateTick(); // after the HUD and the decorate screen, which it reads</code></example>
    public sealed class GuideArrowView : GameView
    {
        // Metres over the floor. design/gdd/guide-hints.md, rule 1.
        private const float LowHeight = 0.9f;
        private const float ShelfHeight = 1.9f;

        // Seconds. design/gdd/guide-hints.md, rule 6.
        private const float FlyTime = 0.35f;
        private const float PopTime = 0.15f;

        // The look: how far the way to a new target bends up, at most in dp, and space over a button in dp.
        private const float LiftShare = 0.3f;
        private const float MostLift = 40f;
        private const float ButtonGap = 2f;

        [SerializeField, Tooltip("Holds the arrow. It takes no touches.")]
        private ArrowPart _arrow;

        [SerializeField, Tooltip("The desk of the counter.")]
        private Transform _counter;

        [SerializeField, Tooltip("The desk with the computer.")]
        private Transform _computer;

        private readonly Dictionary<string, Transform> _shelves =
            new Dictionary<string, Transform>(StringComparer.Ordinal);

        private IGuideProgress _guide;
        private ICameraView _camera;
        private ICameraRig _rig;
        private IScreenMetrics _screen;
        private IRealTime _time;
        private ITuned<GuideTuning> _tuning;
        private IReadOnlyList<NVector2> _boxSpots;
        private HudView _hud;
        private DecorUiView _decorUi;
        private IUiComfort _comfort;

        private GuideTarget? _shown;
        private NVector2 _place;
        private NVector2 _from;
        private float _degrees;
        private float _fromDegrees;
        private TimedMotion _flight;
        private TimedMotion _pop;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _arrow != null && _arrow.HasAllParts && _counter != null && _computer != null;

        /// <summary>Connects the view.</summary>
        /// <param name="boxSpots">Where the boxes stand at the door, slot 0 first.</param>
        public void Bind(
            IGuideProgress guide, ICameraView camera, ICameraRig rig, IScreenMetrics screen, IRealTime time,
            ITuned<GuideTuning> tuning, IReadOnlyList<ShelfView> shelves, IReadOnlyList<NVector2> boxSpots, HudView hud,
            DecorUiView decorUi, IUiComfort comfort)
        {
            _guide = guide;
            _camera = camera;
            _rig = rig;
            _screen = screen;
            _time = time;
            _tuning = tuning;
            _boxSpots = boxSpots;
            _hud = hud;
            _decorUi = decorUi;
            _comfort = comfort;
            foreach (ShelfView shelf in shelves) _shelves.Add(shelf.Marker.ShelfId, shelf.transform);
            UiParts.Show(_arrow.gameObject, false);
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
        }

        /// <summary>Draws the arrow. Call it once per frame.</summary>
        public void LateTick()
        {
            if (!_guide.TryGetTarget(out GuideTarget target) || !TryPlace(target, out NVector2 end, out float degrees))
            {
                _shown = null;
                UiParts.Show(_arrow.gameObject, false);
                return;
            }

            double now = _time.RealTime;
            if (_shown == null || !_shown.Value.Equals(target)) Turn(target, now);

            float progress = Ease.Smooth(_flight.Progress(now));
            float dp = _screen.PixelsPerDp;
            float lift = Mathf.Min(LiftShare * NVector2.Distance(_from, end), MostLift * dp);
            _place = PlusPath.Place(_from, end, lift, Mathf.Sqrt(progress));
            _degrees = Mathf.LerpAngle(_fromDegrees, degrees, progress);

            GuideTuning tuning = _tuning.Value;
            float back = _comfort.IsCalm ? 0f : GuideMotion.Bob(tuning.BobHeight, tuning.BobTime, now) * dp;
            float radians = degrees * Mathf.Deg2Rad;
            UiParts.Show(_arrow.gameObject, true);
            _arrow.Resize(tuning.ArrowSize);
            _arrow.Turn(_degrees);
            UiParts.MoveTo(
                (RectTransform)_arrow.transform,
                _place - new NVector2(Mathf.Cos(radians), Mathf.Sin(radians)) * back);
            UiParts.Scale(_arrow.transform, Ease.OutBack(_pop.Progress(now)));
        }

        // From one thing in the shop to another the arrow flies, so the eye goes with it. Everywhere else it pops up.
        private void Turn(in GuideTarget target, double now)
        {
            bool isFlying = _shown != null && _shown.Value.IsInShop && target.IsInShop;
            _shown = target;
            _from = _place;
            _fromDegrees = _degrees;
            _flight = new TimedMotion(now, isFlying ? FlyTime : 0f);
            if (!isFlying) _pop = new TimedMotion(now, PopTime);
        }

        // The middle of the arrow at the lowest point of its hop, in pixels.
        private bool TryPlace(in GuideTarget target, out NVector2 place, out float degrees)
        {
            degrees = ArrowPart.Down;
            float half = _tuning.Value.ArrowSize / 2f;
            float dp = _screen.PixelsPerDp;
            switch (target.Kind)
            {
                case GuideTargetKind.DecorateButton:
                    bool hasButton = _hud.TryGetDecorateButton(out place, out float radius);
                    place += new NVector2(0f, (radius + ButtonGap + half) * dp);
                    return hasButton;
                case GuideTargetKind.FirstTrayCell:
                    bool hasCell = _decorUi.TryGetFirstCell(out place, out float cellRadius);
                    place += new NVector2(0f, (cellRadius + ButtonGap + half) * dp);
                    return hasCell;
                default:
                    place = default;
                    return TryFindInShop(target, out NVector2 floor, out float height)
                        && PlaceInShop(floor, height, half * dp, out place, out degrees);
            }
        }

        private bool TryFindInShop(in GuideTarget target, out NVector2 floor, out float height)
        {
            height = LowHeight;
            floor = default;
            switch (target.Kind)
            {
                case GuideTargetKind.DoorBox:
                    floor = _boxSpots[target.Slot];
                    return true;
                case GuideTargetKind.Shelf:
                    height = ShelfHeight;
                    bool hasShelf = _shelves.TryGetValue(target.Id, out Transform shelf);
                    if (hasShelf) floor = FloorSpace.ToFloor(shelf.position);
                    return hasShelf;
                case GuideTargetKind.Counter:
                    floor = FloorSpace.ToFloor(_counter.position);
                    return true;
                case GuideTargetKind.Computer:
                    floor = FloorSpace.ToFloor(_computer.position);
                    return true;
                default:
                    return false;
            }
        }

        // Always true: what cannot be seen gets an arrow at the edge.
        private bool PlaceInShop(NVector2 floor, float height, float half, out NVector2 place, out float degrees)
        {
            NVector2 point = _camera.FloorToScreen(floor, height);
            bool isBehind = CameraMath.IsBehind(_rig.Pose, floor, height);
            float margin = _tuning.Value.EdgeMargin * _screen.PixelsPerDp;
            if (EdgeArrow.Place(point, isBehind, _screen.SafeAreaPixels, margin, out place, out degrees)) return true;

            place += new NVector2(0f, half);
            degrees = ArrowPart.Down;
            return true;
        }
    }
}
