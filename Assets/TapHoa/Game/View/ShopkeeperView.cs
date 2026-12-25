using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The shopkeeper on the screen: loose pieces that code moves (ADR-0010). It follows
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
        // ADR-0010, section 2.
        private static readonly GaitStyle Walk = new GaitStyle(
            rate: 1f, hop: 0.05f, tall: 0f, legs: 34f, arms: 26f, sway: 2.5f, bend: 5f);

        private const float BounceFadeTime = 0.08f;
        private const float BreathAmount = 0.03f;
        private const float BreathTime = 2.4f;

        // design/gdd/shopkeeper-control.md, core rule 18.
        private const float LeanPerBox = 5f;
        private const float LeanSpeed = 40f;
        private const float PickSquash = 0.05f;
        private const float PickTime = 0.2f;
        private const float HandsForward = 0.4f;

        // The arms start at the shoulder. With a box they are lower, so the hands are under it.
        private const float CarryDrop = 0.19f;
        private const float CarryReach = 0.02f;

        // design/gdd/unlocks.md, core rule 14. The whole picture, in dp.
        private const float BubbleWidth = 40f;

        // A body that gets lower gets a little wider.
        private const float Widening = 0.5f;

        [SerializeField, Tooltip("Everything that moves with a step. Its origin is on the floor.")]
        private Transform _body;

        [SerializeField, Tooltip("Reach forward while there is a box in the hands.")]
        private Transform[] _arms = Array.Empty<Transform>();

        [SerializeField, Tooltip("The left and the right leg, with their origins at the hip.")]
        private Transform[] _legs = Array.Empty<Transform>();

        [SerializeField, Tooltip("The head. May be empty in a test.")]
        private MeshFilter _head;

        [SerializeField, Tooltip("The head with closed eyes.")]
        private Mesh _headBlink;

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
        private Mesh _headOpen;
        private bool _isBlinking;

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
        public bool HasAllParts =>
            _body != null && _noShelf != null && _noShelf.sprite != null && _checkoutFirst != null
            && _arms.Length == 2 && _legs.Length == 2 && _head != null && _headBlink != null;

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
            if (_head != null) _headOpen = _head.sharedMesh;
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
            GaitPose gait = GaitMath.At(Walk, _shopkeeper.StepPhase, _bounce);
            _body.localPosition = new Vector3(0f, gait.Height, 0f);

            float breath = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (float)(_time.RealTime % BreathTime) / BreathTime);
            float squash = Mathf.Sin(Mathf.PI * _squash.Progress(_time.RealTime));
            float picked = Mathf.Sin(Mathf.PI * _pick.Progress(_time.RealTime));
            float tall = 1f + breath * BreathAmount * (1f - _bounce) - squash * _tuning.Value.SquashAmount
                - picked * PickSquash;
            float wide = 1f + (1f - tall) * Widening;
            _body.localScale = new Vector3(wide, tall, wide);
            Step(gait);
            Blink();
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

        private void Blink()
        {
            bool isBlinking = GaitMath.IsBlinking(_time.RealTime, 0);
            if (_head == null || isBlinking == _isBlinking) return;

            _isBlinking = isBlinking;
            _head.sharedMesh = isBlinking ? _headBlink : _headOpen;
        }

        // Swings the legs and the arms. With a box: leans back, further with each, and takes the arms forward.
        private void Step(in GaitPose gait)
        {
            int boxes = _carry.Boxes.Count;
            _lean = Mathf.MoveTowards(_lean, boxes * LeanPerBox, LeanSpeed * _time.RealDelta);
            bool hasBox = boxes > 0;
            _body.localRotation = Quaternion.Euler(
                hasBox ? -_lean : gait.Forward - _lean, 0f, hasBox ? 0f : -gait.Side);
            Sway = Mathf.Sin(Mathf.PI * _shopkeeper.StepPhase) * _bounce;
            for (int i = 0; i < _arms.Length; i++)
            {
                float swing = i == 0 ? gait.LeftArm : -gait.LeftArm;
                _arms[i].localRotation = Quaternion.Euler(hasBox ? -90f : -swing, 0f, 0f);
                _arms[i].localPosition = _armPlaces[i] + (hasBox ? new Vector3(0f, -CarryDrop, CarryReach) : Vector3.zero);
            }

            for (int i = 0; i < _legs.Length; i++)
            {
                _legs[i].localRotation = Quaternion.Euler(i == 0 ? -gait.LeftLeg : gait.LeftLeg, 0f, 0f);
            }
        }

        private void OnBoxPickedUp(BoxPickedInfo box) => _pick = new TimedMotion(_time.RealTime, PickTime);

        private void OnStopped() => _squash = new TimedMotion(_time.RealTime, _tuning.Value.SquashTime);
    }
}
