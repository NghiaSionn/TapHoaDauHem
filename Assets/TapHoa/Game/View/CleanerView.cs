using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The helper who sweeps the floor, with a broom of reed. It only reads. Rules: design/gdd/litter.md. Main thread
    /// only.
    /// </summary>
    /// <example><code>cleanerView.LateTick(); // once per frame, after the customers</code></example>
    public sealed class CleanerView : GameView
    {
        // Where the broom is held, from the feet: to the side, up and ahead. Metres and degrees.
        private static readonly Vector3 HeldAt = new Vector3(0.24f, 0.84f, 0.2f);
        private static readonly Vector3 SweepsAt = new Vector3(0.08f, 0.8f, 0.32f);
        private const float CarryAngle = 38f;
        private const float SweepSwing = 22f;
        private const float SweepLean = -16f;
        private const float HandSpeed = 1.5f;

        [SerializeField, Tooltip("Stands where the helper waits for work. Its guests are the people who help.")]
        private CustomerModel _model;

        [SerializeField, Tooltip("The broom. Not a child of the model; its origin is where the hand holds it.")]
        private Transform _broom;

        private CleanHelper _cleaner;
        private IHelpers _helpers;
        private IReadOnlyList<HelperHabit> _habits;
        private IGameClock _clock;
        private HelperFigure _figure;
        private GameObject _broomObject;
        private Vector3 _hand = HeldAt;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _model != null && _model.HasAllParts && _broom != null;

        /// <summary>Whether there are clothes for this one. The check before a build reads it.</summary>
        /// <example><code>bool isDressed = view.HasClothes("help_teo");</code></example>
        public bool HasClothes(string personId) => _model != null && _model.HasGuest(personId);

        /// <summary>Where the helper waits for work, in metres on the floor. Before <see cref="Bind"/>.</summary>
        /// <example><code>var cleaner = new CleanHelper(..., view.ReadHome(), ...);</code></example>
        public System.Numerics.Vector2 ReadHome() => FloorSpace.ToFloor(_model.transform.position);

        /// <summary>Connects the view.</summary>
        /// <param name="habits">What each of them does without work, in the order of the helpers.</param>
        public void Bind(CleanHelper cleaner, IHelpers helpers, IReadOnlyList<HelperHabit> habits, IGameClock clock)
        {
            _cleaner = cleaner;
            _helpers = helpers;
            _habits = habits;
            _clock = clock;
            _figure = new HelperFigure(_model);
            _broomObject = _broom.gameObject;
            _broomObject.SetActive(false);
        }

        /// <inheritdoc/>
        public override void Unbind() => _cleaner = null;

        /// <summary>Moves the helper and the broom. Allocates nothing.</summary>
        public void LateTick()
        {
            double now = _clock.GameTime;
            _figure.Wear(_helpers, HelperRole.Floor, _habits, now);
            UiParts.Show(_broomObject, _figure.IsThere);
            if (!_figure.IsThere) return;

            bool isSweeping = _cleaner.IsSweeping;
            var pose = new HelperPose { LeftArm = 4f, RightArm = CarryAngle };
            if (isSweeping) pose = HelperMotion.Sweep(now);
            _figure.Walk(_cleaner.Position, _cleaner.FacingDegrees, pose, isSweeping, _clock.GameDelta, now);

            _hand = Vector3.MoveTowards(_hand, isSweeping ? SweepsAt : HeldAt, HandSpeed * _clock.GameDelta);
            float swing = isSweeping ? SweepSwing * HelperMotion.SweepWave(now) : 0f;
            Quaternion turn = _figure.Place.rotation;
            _broom.SetPositionAndRotation(
                _figure.Place.position + turn * _hand,
                turn * Quaternion.Euler(isSweeping ? SweepLean : 0f, 0f, swing));
        }
    }
}
