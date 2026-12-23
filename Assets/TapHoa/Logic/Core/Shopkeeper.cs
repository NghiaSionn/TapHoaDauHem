using System;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The shopkeeper: turns the joystick into speed, position, facing and steps. Walls change only the position, so
    /// the speed is there again as soon as the way is free. Stands still until <see cref="PlaceAt"/> and while the
    /// player decorates. Rules: design/gdd/shopkeeper-control.md; ADR-0008, sections 1 and 2. Main thread only.
    /// </summary>
    /// <example><code>
    /// shopkeeper.PlaceAt(anchors.CounterSpot, anchors.CounterFacingDegrees); // once, while loading
    /// shopkeeper.Tick(realTime.RealDelta);                                   // every frame
    /// </code></example>
    public sealed class Shopkeeper : IShopkeeper
    {
        // The limits of the formulas in the GDD, not balance values.
        private const float MaxDelta = 0.1f;
        private const float MinTurnSpeed = 0.05f;

        private readonly GridBody _body;
        private readonly IShopLayoutRead _layout;
        private readonly IStickInput _stick;
        private readonly ICameraView _camera;
        private readonly IDecorSession _decor;
        private readonly ITuned<ShopkeeperTuning> _tuning;
        private readonly ILog _log;

        private Vector2 _velocity;
        private bool _isPlaced;

        /// <summary>Creates a shopkeeper that has no place yet.</summary>
        public Shopkeeper(
            IShopLayoutRead layout, IStickInput stick, ICameraView camera, IDecorSession decor,
            ITuned<ShopkeeperTuning> tuning, ILog log)
        {
            _body = new GridBody(layout, log);
            _layout = layout;
            _stick = stick;
            _camera = camera;
            _decor = decor;
            _tuning = tuning;
            _log = log;
        }

        /// <inheritdoc/>
        public Vector2 Position { get; private set; }

        /// <inheritdoc/>
        public float FacingDegrees { get; private set; }

        /// <inheritdoc/>
        public bool IsMoving { get; private set; }

        /// <inheritdoc/>
        public float SpeedFactor { get; private set; }

        /// <inheritdoc/>
        public float StepPhase { get; private set; }

        /// <inheritdoc/>
        public event Action Footstep;

        /// <inheritdoc/>
        public event Action Stopped;

        /// <summary>
        /// Puts the shopkeeper on the floor, standing still. Raises no event. Only GameRoot calls it, after the layout
        /// is loaded. A point that is not on an aisle cell is a mistake in the map: it logs an error and takes the
        /// middle of the nearest aisle cell.
        /// </summary>
        /// <param name="position">In metres on the floor.</param>
        /// <param name="facingDegrees">0 is along +z, clockwise from above.</param>
        public void PlaceAt(Vector2 position, float facingDegrees)
        {
            if (_layout.KindAt(_layout.WorldToCell(position)) != CellKind.Aisle)
            {
                Vector2 free = _body.NearestFree(position, true);
                _log.Error($"The shopkeeper cannot start at {position}, not an aisle cell. Moved to {free}");
                position = free;
            }

            Position = position;
            FacingDegrees = FloorMath.WrapDegrees(facingDegrees);
            _velocity = Vector2.Zero;
            IsMoving = false;
            SpeedFactor = 0f;
            StepPhase = 0f;
            _isPlaced = true;
        }

        /// <summary>
        /// Stops at once, without the short slide. Only GameRoot calls it, when the app goes to the background.
        /// </summary>
        public void Halt()
        {
            _velocity = Vector2.Zero;
            SetMoving(false, 0f);
        }

        /// <summary>Walks for one frame.</summary>
        /// <param name="realDelta">Seconds since the last frame. More than 0.1 counts as 0.1.</param>
        public void Tick(float realDelta)
        {
            if (!_isPlaced) return;

            if (_decor.IsActive)
            {
                Halt();
                return;
            }

            float dt = Math.Clamp(realDelta, 0f, MaxDelta);
            ShopkeeperTuning tuning = _tuning.Value;
            float tilt = _stick.IsHeld ? _stick.Tilt : 0f;
            float factor = Math.Clamp((tilt - tuning.DeadZone) / (tuning.FullTilt - tuning.DeadZone), 0f, 1f);

            Vector2 target = FloorMath.Rotate(_stick.Direction, _camera.YawDegrees) * (tuning.MaxSpeed * factor);
            float ramp = target.LengthSquared() >= _velocity.LengthSquared() ? tuning.AccelTime : tuning.StopTime;
            _velocity = FloorMath.MoveTowards(_velocity, target, tuning.MaxSpeed / ramp * dt);

            // Also when standing: a radius changed in the editor may have put the body into a shelf.
            Position = _body.Move(Position, _velocity * dt, tuning.BodyRadius);
            if (_velocity.Length() > MinTurnSpeed)
            {
                FacingDegrees = FloorMath.TurnTowards(
                    FacingDegrees, FloorMath.ToDegrees(_velocity), tuning.TurnRate * dt);
            }

            SetMoving(tilt > tuning.DeadZone, factor);
            if (IsMoving) Step(tuning, dt);
        }

        private void SetMoving(bool isMoving, float speedFactor)
        {
            bool wasMoving = IsMoving;
            IsMoving = isMoving;
            SpeedFactor = speedFactor;
            if (isMoving && !wasMoving) StepPhase = 0f;
            if (wasMoving && !isMoving) Stopped?.Invoke();
        }

        // The longest frame is shorter than one step, so there is never more than one event to raise.
        private void Step(ShopkeeperTuning tuning, float dt)
        {
            float before = StepPhase;
            StepPhase += (tuning.StepHzMin + (tuning.StepHzMax - tuning.StepHzMin) * SpeedFactor) * dt;
            if (MathF.Floor(StepPhase) > MathF.Floor(before)) Footstep?.Invoke();
        }
    }
}
