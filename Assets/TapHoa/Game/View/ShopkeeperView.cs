using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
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

        // design/gdd/shopkeeper-control.md, core rule 18.
        private const float LeanPerBox = 5f;
        private const float LeanSpeed = 40f;
        private const float PickSquash = 0.05f;
        private const float PickTime = 0.2f;
        private const float HandsForward = 0.4f;

        // design/gdd/unlocks.md, core rule 14. The whole picture, in dp.
        private const float BubbleWidth = 40f;

        // A body that gets lower gets a little wider.
        private const float Widening = 0.5f;

        [SerializeField, Tooltip("Everything that moves with a step. Its origin is on the floor.")]
        private Transform _body;

        [SerializeField, Tooltip("Reach forward while there is a box in the hands.")]
        private Transform[] _arms = Array.Empty<Transform>();

        [SerializeField, Tooltip("The bubble with an empty shelf. The object is at its lower edge, above the head.")]
        private SpriteRenderer _noShelf;

        [SerializeField, Tooltip("The bubble with a cash register, in place of the empty shelf.")]
        private Sprite _checkoutFirst;

        private IShopkeeper _shopkeeper;
        private ICarryStack _carry;
        private ITuned<ShopkeeperTuning> _tuning;
        private IRealTime _time;
        private IShelfSwap _swap;
        private IShelves _shelves;
        private ICameraRig _camera;
        private IScreenMetrics _screen;
        private Vector3 _bubblePlace;
        private Sprite _needsShelf;

        private TimedMotion _squash;
        private TimedMotion _pick;
        private float _lean;
        private Vector3[] _armPlaces;

        // 0 standing, 1 walking. Without it the body would drop to the floor in one frame.
        private float _bounce;

        /// <summary>
        /// The middle of a box in the hands, as high as the body bounces, in the world. The height of the box is not in
        /// it.
        /// </summary>
        public Vector3 HandsPosition => transform.TransformPoint(0f, _body.localPosition.y, HandsForward);

        /// <summary>-1 to 1: how far things in the hands sway to one side, in the rhythm of the steps.</summary>
        public float Sway { get; private set; }

        /// <summary>True when no part is missing. The check before a build reads it.</summary>
        public bool HasAllParts => _body != null && _noShelf != null && _noShelf.sprite != null && _checkoutFirst != null;

        /// <summary>Connects the view.</summary>
        public void Bind(IShopkeeper shopkeeper, ICarryStack carry, ITuned<ShopkeeperTuning> tuning, IRealTime time,
            IShelfSwap swap, IShelves shelves, ICameraRig cameraRig, IScreenMetrics screen)
        {
            _shopkeeper = shopkeeper;
            _carry = carry;
            _tuning = tuning;
            _time = time;
            _swap = swap;
            _shelves = shelves;
            _camera = cameraRig;
            _screen = screen;
            _bubblePlace = _noShelf.transform.localPosition;
            _needsShelf = _noShelf.sprite;
            _noShelf.enabled = false;
            _armPlaces = Array.ConvertAll(_arms, arm => arm.localPosition);
            _shopkeeper.Stopped += OnStopped;
            _carry.BoxPickedUp += OnBoxPickedUp;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_shopkeeper == null) return;

            _shopkeeper.Stopped -= OnStopped;
            _carry.BoxPickedUp -= OnBoxPickedUp;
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
            float picked = Mathf.Sin(Mathf.PI * _pick.Progress(_time.RealTime));
            float tall = 1f + breath * BreathAmount * (1f - _bounce) - squash * _tuning.Value.SquashAmount
                - picked * PickSquash;
            float wide = 1f + (1f - tall) * Widening;
            _body.localScale = new Vector3(wide, tall, wide);
            Carry();
            UpdateBubble();
        }

        // Stands still: it tells something and asks for nothing.
        private void UpdateBubble()
        {
            HandHint hint = _swap.FindHint(_shelves, _carry);
            bool isShown = hint != HandHint.None;
            CameraPose pose = isShown ? _camera.Pose : default;
            isShown &= pose.VerticalFov > 0f;
            _noShelf.enabled = isShown;
            if (!isShown) return;

            Sprite sprite = hint == HandHint.NeedsCheckout ? _checkoutFirst : _needsShelf;
            if (_noShelf.sprite != sprite) _noShelf.sprite = sprite;
            Billboard.Place(_noShelf, transform.position + _bubblePlace, pose, _screen, BubbleWidth, 0f);
        }

        // Leans back, further with each box, and takes the arms forward.
        private void Carry()
        {
            int boxes = _carry.Boxes.Count;
            _lean = Mathf.MoveTowards(_lean, boxes * LeanPerBox, LeanSpeed * _time.RealDelta);
            _body.localRotation = Quaternion.Euler(-_lean, 0f, 0f);
            Sway = Mathf.Sin(Mathf.PI * _shopkeeper.StepPhase) * _bounce;
            for (int i = 0; i < _arms.Length; i++)
            {
                _arms[i].localRotation = boxes > 0 ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
                _arms[i].localPosition = _armPlaces[i] + (boxes > 0 ? new Vector3(0f, 0f, HandsForward / 2f) : Vector3.zero);
            }
        }

        private void OnBoxPickedUp(BoxPickedInfo box) => _pick = new TimedMotion(_time.RealTime, PickTime);

        private void OnStopped() => _squash = new TimedMotion(_time.RealTime, _tuning.Value.SquashTime);
    }
}
