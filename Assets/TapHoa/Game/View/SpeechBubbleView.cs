using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TMPro;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The speech bubble over the head of a guest. It takes no touch, and it is under the HUD. Rules:
    /// design/gdd/regular-customers.md, core rules 11 to 13; ADR-0012. Main thread only.
    /// </summary>
    /// <example><code>
    /// view.Bind(bubble, customers, decorSession, clock, cameraView, screen);
    /// view.LateTick(); // every LateUpdate, after the camera
    /// </code></example>
    public sealed class SpeechBubbleView : GameView
    {
        // In dp. Two rows of 16 dp letters.
        private const float MostWords = 160f;
        private const float WidthStep = 4f;
        private const float SidePadding = 12f;
        private const float EndPadding = 7f;
        private const float TailHeight = 9f;
        private const float TailInset = 20f;
        private const float EdgeMargin = 8f;

        // Metres over the floor, for somebody of full height: over the hat.
        private const float HeadTop = 1.62f;

        private const float ComeTime = 0.15f;
        private const float GoTime = 0.1f;

        [SerializeField, Tooltip("The cream shape. Its pivot is in the middle of the lower edge.")]
        private RectTransform _body;

        [SerializeField, Tooltip("Under the body, at its lower edge: points down to the head.")]
        private RectTransform _tail;

        [SerializeField, Tooltip("Under the body.")]
        private TMP_Text _words;

        private ISpeechBubble _bubble;
        private ICustomersRead _customers;
        private IDecorSession _decorSession;
        private IGameClock _clock;
        private CameraView _camera;
        private IScreenMetrics _screen;
        private double _drawnAt = double.NegativeInfinity;

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts => _body != null && _tail != null && _words != null;

        /// <summary>Connects the view.</summary>
        public void Bind(
            ISpeechBubble bubble, ICustomersRead customers, IDecorSession decorSession, IGameClock clock,
            CameraView cameraView, IScreenMetrics screen)
        {
            _bubble = bubble;
            _customers = customers;
            _decorSession = decorSession;
            _clock = clock;
            _camera = cameraView;
            _screen = screen;
            UiParts.Show(_body.gameObject, false);
        }

        /// <inheritdoc/>
        public override void Unbind() => _bubble = null;

        /// <summary>Draws the bubble. Call it once per frame, after the camera and the rules.</summary>
        public void LateTick()
        {
            CustomerInfo speaker = _bubble.IsShown && !_decorSession.IsActive ? FindSpeaker() : null;
            UiParts.Show(_body.gameObject, speaker != null);
            if (speaker == null) return;

            if (_bubble.StartedAt != _drawnAt)
            {
                _drawnAt = _bubble.StartedAt;
                Write(_bubble.Text);
            }

            double now = _clock.GameTime;
            float come = Ease.OutBack(new TimedMotion(_bubble.StartedAt, ComeTime).Progress(now));
            float go = Mathf.Clamp01((float)(_bubble.EndsAt - now) / GoTime);
            UiParts.Scale(_body, come * go);
            Place(_camera.FloorToScreen(speaker.Position, HeadTop * speaker.Height));
        }

        private CustomerInfo FindSpeaker()
        {
            // No foreach: over an interface it allocates.
            for (int i = 0; i < _customers.All.Count; i++)
            {
                if (_customers.All[i].Id == _bubble.CustomerId) return _customers.All[i];
            }

            return null;
        }

        private void Write(string words)
        {
            _words.text = words;
            float width = Mathf.Min(Mathf.Ceil(_words.GetPreferredValues(words).x) + 1f, MostWords);
            float height = HeightAt(words, width);

            // Two rows of about the same length: no single word is left on the lower one.
            while (width - WidthStep >= MostWords / 2f && HeightAt(words, width - WidthStep) <= height)
            {
                width -= WidthStep;
            }

            _body.sizeDelta = new Vector2(width + 2f * SidePadding, Mathf.Ceil(height) + 2f * EndPadding);
        }

        private float HeightAt(string words, float width) =>
            _words.GetPreferredValues(words, width, float.PositiveInfinity).y;

        // Over the head, but always whole on the screen. The tail stays with the head as far as the shape goes.
        private void Place(NVector2 head)
        {
            float dp = _screen.PixelsPerDp;
            ScreenRect safe = _screen.SafeAreaPixels;
            float half = _body.sizeDelta.x / 2f * dp;
            float edge = EdgeMargin * dp;
            float x = Mathf.Clamp(head.X, safe.Min.X + edge + half, safe.Max.X - edge - half);
            float lowest = safe.Min.Y + edge + TailHeight * dp;
            float highest = safe.Max.Y - edge - _body.sizeDelta.y * dp;
            float y = Mathf.Clamp(head.Y + TailHeight * dp, lowest, Mathf.Max(lowest, highest));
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
