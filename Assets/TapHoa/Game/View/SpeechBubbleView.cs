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

        // Without room over the head, the shape goes beside the body: its lower edge at the belt, over the arrow that
        // points at a box in the door, and clear of a wardrobe on the back. Metres.
        private const float BeltHeight = 0.45f;
        private const float BesideGap = 0.75f;

        // How far the tail is inside the shape, so no line shows between them. In dp.
        private const float TailOverlap = 2.4f;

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

        // 0 for over the head, -1 for left of it, 1 for right of it. Changes at most once in a line.
        private int _side;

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
                TurnTail(0);
            }

            double now = _clock.GameTime;
            float come = Ease.OutBack(new TimedMotion(_bubble.StartedAt, ComeTime).Progress(now));
            float go = Mathf.Clamp01((float)(_bubble.EndsAt - now) / GoTime);
            UiParts.Scale(_body, come * go);
            NVector2 head = _camera.FloorToScreen(speaker.Position, HeadTop * speaker.Height + speaker.Above);
            if (_side == 0 && !HasRoomOver(head)) TurnTail(ChooseSide(speaker.Position));
            if (_side == 0) Place(head);
            else PlaceBeside(speaker.Position);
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

        private bool HasRoomOver(NVector2 head) =>
            head.Y + (TailHeight + _body.sizeDelta.y + EdgeMargin) * _screen.PixelsPerDp <= _screen.SafeAreaPixels.Max.Y;

        // The tail points down, or to the side where the head is.
        private void TurnTail(int side)
        {
            _side = side;
            var corner = new Vector2(side == 0 ? 0.5f : side < 0 ? 1f : 0f, 0f);
            _tail.anchorMin = _tail.anchorMax = corner;
            _tail.localRotation = Quaternion.Euler(0f, 0f, -90f * side);
            _tail.anchoredPosition = side == 0
                ? new Vector2(0f, TailOverlap)
                : new Vector2(side * TailOverlap, TailInset);
        }

        private void PlaceBeside(NVector2 floor)
        {
            NVector2 place = Beside(floor, _side);
            UiParts.MoveTo(_body, KeepOnTheScreen(place, 0f));
        }

        private NVector2 Beside(NVector2 floor, int side)
        {
            NVector2 near = _camera.FloorToScreen(floor + new NVector2(side * BesideGap, 0f), BeltHeight);
            float dp = _screen.PixelsPerDp;
            return new NVector2(
                near.X + side * (TailHeight + _body.sizeDelta.x / 2f) * dp, near.Y);
        }

        // To the outside, for the shopkeeper is near the middle. To the inside when there is no room.
        private int ChooseSide(NVector2 floor)
        {
            ScreenRect safe = _screen.SafeAreaPixels;
            int outwards = _camera.FloorToScreen(floor, 0f).X * 2f > safe.Min.X + safe.Max.X ? 1 : -1;
            NVector2 place = Beside(floor, outwards);
            return KeepOnTheScreen(place, 0f).X - place.X is > -1f and < 1f ? outwards : -outwards;
        }

        // Over the head, but always whole on the screen. The tail stays with the head as far as the shape goes.
        private void Place(NVector2 head)
        {
            float dp = _screen.PixelsPerDp;
            NVector2 place = KeepOnTheScreen(new NVector2(head.X, head.Y + TailHeight * dp), TailHeight);
            UiParts.MoveTo(_body, place);

            float reach = Mathf.Max(0f, _body.sizeDelta.x / 2f - TailInset);
            float tail = Mathf.Clamp((head.X - place.X) / dp, -reach, reach);
            if (Mathf.Abs(_tail.anchoredPosition.x - tail) > 0.1f)
            {
                _tail.anchoredPosition = new Vector2(tail, _tail.anchoredPosition.y);
            }
        }

        // The place of the middle of the lower edge.
        private NVector2 KeepOnTheScreen(NVector2 place, float roomBelow)
        {
            float dp = _screen.PixelsPerDp;
            ScreenRect safe = _screen.SafeAreaPixels;
            float half = _body.sizeDelta.x / 2f * dp;
            float edge = EdgeMargin * dp;
            float x = Mathf.Clamp(place.X, safe.Min.X + edge + half, safe.Max.X - edge - half);
            float lowest = safe.Min.Y + edge + roomBelow * dp;
            float highest = safe.Max.Y - edge - _body.sizeDelta.y * dp;
            float y = Mathf.Clamp(place.Y, lowest, Mathf.Max(lowest, highest));
            return new NVector2(Mathf.Round(x), Mathf.Round(y));
        }
    }
}
