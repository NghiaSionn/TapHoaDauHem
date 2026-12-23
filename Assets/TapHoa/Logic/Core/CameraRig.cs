using System;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Follows the shopkeeper inside the frame of the map, and goes up to see the whole map while the player
    /// decorates. Runs on real time: the game clock stands still while decorating. Rules: design/gdd/camera-hud.md,
    /// Camera; ADR-0008, section 4. Main thread only.
    /// </summary>
    /// <example><code>
    /// var rig = new CameraRig(shopkeeper, layout, decorSession, screen, realTime, cameraTuning, sharedTuning);
    /// rig.LateTick(realTime.RealDelta); // every LateUpdate, before every view
    /// </code></example>
    public sealed class CameraRig : ICameraRig
    {
        // Same limit as the shopkeeper: a long frame must not make the camera jump.
        private const float MaxDelta = 0.1f;

        private readonly IShopkeeper _shopkeeper;
        private readonly IShopLayoutRead _layout;
        private readonly IDecorSession _decor;
        private readonly IScreenMetrics _screen;
        private readonly IRealTime _time;
        private readonly ITuned<CameraTuning> _tuning;
        private readonly ITuned<SharedTuning> _shared;

        private bool _hasPose;
        private Vector2 _followed;

        // The way between the two views. 0 is the play view, 1 the decorate view.
        private TimedMotion _motion;
        private CameraPose _from;
        private float _fromPart;
        private float _toPart;
        private bool _isDecorating;
        private bool _isMotionDone = true;

        /// <summary>Creates the rig. It has no pose until the first <see cref="LateTick"/>.</summary>
        public CameraRig(
            IShopkeeper shopkeeper, IShopLayoutRead layout, IDecorSession decor, IScreenMetrics screen,
            IRealTime time, ITuned<CameraTuning> tuning, ITuned<SharedTuning> shared)
        {
            _shopkeeper = shopkeeper;
            _layout = layout;
            _decor = decor;
            _screen = screen;
            _time = time;
            _tuning = tuning;
            _shared = shared;
        }

        /// <inheritdoc/>
        public CameraPose Pose { get; private set; }

        /// <inheritdoc/>
        public bool IsSettled => _isMotionDone && _isDecorating == _decor.IsActive;

        /// <summary>
        /// Moves the camera for one frame. The first call after loading puts it right at its place. Does nothing
        /// while the screen has no size.
        /// </summary>
        /// <param name="realDelta">Seconds since the last frame.</param>
        public void LateTick(float realDelta)
        {
            Vector2 size = _screen.SizePixels;
            if (size.X <= 0f || size.Y <= 0f || _screen.PixelsPerDp <= 0f) return;

            // Worked out anew each frame: the screen may turn or fold at any time.
            float aspect = size.X / size.Y;
            float fov = CameraMath.VerticalFov(_tuning.Value.BaseFov, aspect);

            bool isFirst = !_hasPose;

            // Also while decorating, so the way back ends at a camera that already follows.
            CameraPose play = Follow(Math.Clamp(realDelta, 0f, MaxDelta), fov);
            TurnToTheRightView(isFirst);

            float progress = _motion.Progress(_time.RealTime);
            _isMotionDone = progress >= 1f;
            CameraPose target = _isDecorating ? DecorPose(fov, aspect, size.Y) : play;
            Pose = _isMotionDone ? target : CameraMath.Blend(_from, target, Ease.Smooth(progress));
        }

        private CameraPose Follow(float dt, float fov)
        {
            CameraPose goal = CameraMath.Play(_shopkeeper.Position, _layout.Anchors.CameraFrame, _tuning.Value, fov);
            _followed = _hasPose
                ? _followed + (goal.Floor - _followed) * CameraMath.FollowFactor(_tuning.Value.FollowRate, dt)
                : goal.Floor;
            _hasPose = true;
            return new CameraPose(_followed, goal.Height, goal.PitchDegrees, goal.YawDegrees, fov);
        }

        private void TurnToTheRightView(bool isFirst)
        {
            if (_isDecorating == _decor.IsActive) return;

            _isDecorating = _decor.IsActive;
            double now = _time.RealTime;
            _fromPart += (_toPart - _fromPart) * _motion.Progress(now);
            _toPart = _isDecorating ? 1f : 0f;
            _from = Pose;

            // There is no picture yet to come from.
            if (isFirst)
            {
                _fromPart = _toPart;
                return;
            }

            // Turning around takes only the time for the way that is left.
            _motion = new TimedMotion(now, _shared.Value.DecorTransitionTime * MathF.Abs(_toPart - _fromPart));
        }

        private CameraPose DecorPose(float fov, float aspect, float heightPixels)
        {
            Vector2 near = _layout.CellCenter(new Cell(0, 0)) - new Vector2(ShopMap.CellSize / 2f);
            var map = new FloorRect(
                near.X, near.X + _layout.Width * ShopMap.CellSize, near.Y, near.Y + _layout.Depth * ShopMap.CellSize);
            float dp = _screen.PixelsPerDp;
            float coveredDp = _shared.Value.TrayHeight + _screen.SafeBottomPixels / dp;
            return CameraMath.Decor(map, _tuning.Value, fov, aspect, heightPixels / dp, coveredDp);
        }
    }
}
