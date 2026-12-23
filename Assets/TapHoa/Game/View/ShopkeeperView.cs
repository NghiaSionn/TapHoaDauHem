using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The shopkeeper on the screen: a model of simple shapes until the real character exists (ADR-0010). It follows
    /// <see cref="IShopkeeper"/>, and bounces, squashes and breathes only with its own body, so the position in the
    /// rules never changes. Rules: design/gdd/shopkeeper-control.md, core rules 9 and 17; ADR-0008, section 2.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// _shopkeeperView.Bind(shopkeeper, tuning, this);
    /// _shopkeeperView.LateTick(); // every LateUpdate
    /// </code></example>
    public sealed class ShopkeeperView : GameView
    {
        // The look of the temporary model.
        private const float BounceHeight = 0.05f;
        private const float BounceFadeTime = 0.08f;
        private const float BreathAmount = 0.03f;
        private const float BreathTime = 2.4f;

        // A body that gets lower gets a little wider.
        private const float Widening = 0.5f;

        [SerializeField, Tooltip("Everything that moves with a step. Its origin is on the floor.")]
        private Transform _body;

        private IShopkeeper _shopkeeper;
        private ITuned<ShopkeeperTuning> _tuning;
        private IRealTime _time;

        private TimedMotion _squash;

        // 0 standing, 1 walking. Without it the body would drop to the floor in one frame.
        private float _bounce;

        /// <summary>Connects the view.</summary>
        public void Bind(IShopkeeper shopkeeper, ITuned<ShopkeeperTuning> tuning, IRealTime time)
        {
            _shopkeeper = shopkeeper;
            _tuning = tuning;
            _time = time;
            _shopkeeper.Stopped += OnStopped;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_shopkeeper == null) return;

            _shopkeeper.Stopped -= OnStopped;
            _shopkeeper = null;
        }

        /// <summary>Moves the model. Call it once per frame, after the rules.</summary>
        public void LateTick()
        {
            transform.SetPositionAndRotation(
                FloorSpace.ToUnity(_shopkeeper.Position), Quaternion.Euler(0f, _shopkeeper.FacingDegrees, 0f));

            _bounce = Mathf.MoveTowards(
                _bounce, _shopkeeper.IsMoving ? 1f : 0f, _time.RealDelta / BounceFadeTime);

            // On the floor at every whole step, when the footstep sounds.
            float height = Mathf.Abs(Mathf.Sin(Mathf.PI * _shopkeeper.StepPhase)) * BounceHeight * _bounce;
            _body.localPosition = new Vector3(0f, height, 0f);

            float breath = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (float)(_time.RealTime % BreathTime) / BreathTime);
            float squash = Mathf.Sin(Mathf.PI * _squash.Progress(_time.RealTime));
            float tall = 1f + breath * BreathAmount * (1f - _bounce) - squash * _tuning.Value.SquashAmount;
            float wide = 1f + (1f - tall) * Widening;
            _body.localScale = new Vector3(wide, tall, wide);
        }

        private void OnStopped() => _squash = new TimedMotion(_time.RealTime, _tuning.Value.SquashTime);
    }
}
