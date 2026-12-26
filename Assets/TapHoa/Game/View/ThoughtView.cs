using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;
using UnityEngine.UI;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The bubble with a picture and a face over the head of the tapped guest. It takes no touch. Rules:
    /// design/gdd/guest-thoughts.md; ADR-0012. Main thread only.
    /// </summary>
    /// <example><code>
    /// view.Bind(thoughts, bubble, visuals, "decor_basket_stack", clock, cameraView, screen);
    /// view.LateTick(); // every LateUpdate, after the camera
    /// </code></example>
    public sealed class ThoughtView : GameView, IGuestPlaces
    {
        // In dp.
        private const float WideBody = 88f;
        private const float NarrowBody = 48f;
        private const float FaceBesideThing = 21f;
        private const float TailHeight = 9f;
        private const float TailInset = 16f;
        private const float EdgeMargin = 8f;

        // Metres over the floor, for somebody of full height: over the hat.
        private const float HeadTop = 1.62f;

        private const float ComeTime = 0.15f;

        [SerializeField, Tooltip("The cream shape. Its pivot is in the middle of the lower edge.")]
        private RectTransform _body;

        [SerializeField, Tooltip("Under the body, at its lower edge: points down to the head.")]
        private RectTransform _tail;

        [SerializeField, Tooltip("Under the body, on the left: the thing the guest has in mind.")]
        private Image _thing;

        [SerializeField, Tooltip("Over the thing: it is out of stock.")]
        private GameObject _cross;

        [SerializeField, Tooltip("Under the body, on the right.")]
        private Image _face;

        [SerializeField, Tooltip("The faces, in the order of GuestMood.")]
        private Sprite[] _faces = System.Array.Empty<Sprite>();

        [SerializeField, Tooltip("For a guest who wants to pay.")]
        private Sprite _coin;

        private GuestThoughts _thoughts;
        private ISpeechBubble _speech;
        private ItemVisuals _visuals;
        private string _basketDecor;
        private IGameClock _clock;
        private CameraView _camera;
        private IScreenMetrics _screen;

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts => _body != null && _tail != null && _thing != null && _cross != null && _face != null
            && _coin != null && _faces.Length == 3 && System.Array.TrueForAll(_faces, face => face != null);

        /// <summary>Tells where guests are on the screen. Before <see cref="Bind"/>, for the rules need it first.</summary>
        public void See(CameraView cameraView) => _camera = cameraView;

        /// <summary>Connects the view.</summary>
        /// <param name="basketDecor">The decor whose picture stands for a basket.</param>
        public void Bind(
            GuestThoughts thoughts, ISpeechBubble speech, ItemVisuals visuals, string basketDecor, IGameClock clock,
            IScreenMetrics screen)
        {
            _thoughts = thoughts;
            _speech = speech;
            _visuals = visuals;
            _basketDecor = basketDecor;
            _clock = clock;
            _screen = screen;
            UiParts.Show(_body.gameObject, false);
        }

        /// <inheritdoc/>
        public override void Unbind() => _thoughts = null;

        /// <inheritdoc/>
        public void BodyOf(CustomerInfo guest, out NVector2 feet, out NVector2 head)
        {
            feet = _camera.FloorToScreen(guest.Position, guest.Above);
            head = _camera.FloorToScreen(guest.Position, HeadTop * guest.Height + guest.Above);
        }

        /// <summary>Draws the bubble. Call it once per frame, after the camera and the rules.</summary>
        public void LateTick()
        {
            bool isShown = _thoughts.TryGet(out CustomerInfo guest, out GuestThought thought)
                && !(_speech.IsShown && _speech.CustomerId == guest.Id);
            UiParts.Show(_body.gameObject, isShown);
            if (!isShown) return;

            Sprite thing = PictureOf(thought);
            bool hasThing = thing != null;
            UiParts.Show(_thing.gameObject, hasThing);
            if (hasThing) _thing.sprite = thing;
            UiParts.Show(_cross, thought.Kind == ThoughtKind.Missing);
            _face.sprite = _faces[(int)thought.Mood];

            float width = hasThing ? WideBody : NarrowBody;
            if (_body.sizeDelta.x != width)
            {
                _body.sizeDelta = new Vector2(width, _body.sizeDelta.y);
                _face.rectTransform.anchoredPosition = new Vector2(hasThing ? FaceBesideThing : 0f, 0f);
            }

            UiParts.Scale(_body, Ease.OutBack(new TimedMotion(_thoughts.StartedAt, ComeTime).Progress(_clock.GameTime)));
            BodyOf(guest, out _, out NVector2 head);
            Place(head);
        }

        private Sprite PictureOf(GuestThought thought)
        {
            switch (thought.Kind)
            {
                case ThoughtKind.Good:
                case ThoughtKind.Missing:
                    return _visuals.TryGetGood(thought.GoodId, out ItemVisuals.GoodVisual good) ? good.Icon : null;
                case ThoughtKind.Basket:
                    return _visuals.TryGetDecor(_basketDecor, out ItemVisuals.DecorVisual basket) ? basket.Icon : null;
                case ThoughtKind.Pay:
                    return _coin;
                default:
                    return null;
            }
        }

        // Over the head, but always whole on the screen. The tail stays with the head as far as the shape goes.
        private void Place(NVector2 head)
        {
            float dp = _screen.PixelsPerDp;
            ScreenRect safe = _screen.SafeAreaPixels;
            float half = _body.sizeDelta.x / 2f * dp;
            float edge = EdgeMargin * dp;
            float highest = safe.Max.Y - edge - _body.sizeDelta.y * dp;
            float x = Mathf.Clamp(head.X, safe.Min.X + edge + half, safe.Max.X - edge - half);
            float y = Mathf.Min(Mathf.Max(head.Y, safe.Min.Y + edge) + TailHeight * dp, highest);
            UiParts.MoveTo(_body, new NVector2(Mathf.Round(x), Mathf.Round(y)));

            float reach = Mathf.Max(0f, _body.sizeDelta.x / 2f - TailInset);
            float tail = Mathf.Clamp((head.X - x) / dp, -reach, reach);
            if (Mathf.Abs(_tail.anchoredPosition.x - tail) > 0.1f)
            {
                _tail.anchoredPosition = new Vector2(tail, _tail.anchoredPosition.y);
            }
        }
    }
}
