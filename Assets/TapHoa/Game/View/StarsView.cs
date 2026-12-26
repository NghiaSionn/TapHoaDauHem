using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Five small stars under the money, beside them what the guests like least, and a picture over the guest who says so.
    /// The book has a bar for each of the four marks. No words. Rules: design/gdd/shop-stars.md. Main thread only.
    /// </summary>
    /// <example><code>starsView.LateTick(); // once per frame, after the customers</code></example>
    public sealed class StarsView : GameView
    {
        // Seconds, and metres over the floor.
        private const float ShowTime = 0.25f;
        private const float FillTime = 2f;
        private const float OpinionTime = 2.2f;
        private const float OpinionWidth = 0.72f;
        private const float OpinionHeight = 2f;
        private const float OpinionRise = 0.25f;
        private const float GrowShare = 0.12f;
        private const float FadeShare = 0.8f;

        // Parts of a bar.
        private const float LeastBar = 0.24f;
        private const float BarSteps = 50f;

        private static readonly Color Poor = new Color32(0xE8, 0x7A, 0x3E, 0xFF);
        private static readonly Color Good = new Color32(0x6F, 0xBF, 0x5E, 0xFF);

        [SerializeField, Tooltip("The whole row.")]
        private RectTransform _row;

        [SerializeField, Tooltip("The bright stars from left to right. Filled pictures.")]
        private Image[] _stars = Array.Empty<Image>();

        [SerializeField, Tooltip("What the guests like least.")]
        private Image _weakest;

        [SerializeField, Tooltip("In the book, in this order: litter, decor, shelves, wait. They grow to the right.")]
        private Image[] _bars = Array.Empty<Image>();

        [SerializeField, Tooltip("Over the head of a guest.")]
        private SpriteRenderer _opinion;

        [SerializeField, Tooltip("In this order: litter, decor, shelf, clock.")]
        private Sprite[] _pictures = Array.Empty<Sprite>();

        [SerializeField, Tooltip("The same in a bubble, and a star at the end.")]
        private Sprite[] _bubbles = Array.Empty<Sprite>();

        private IShopStars _state;
        private ICustomersRead _customers;
        private ITuned<StarTuning> _tuning;
        private ICameraRig _camera;
        private IDecorSession _decor;
        private ISaveService _saves;
        private IGameClock _clock;
        private IRealTime _time;
        private float _size;
        private float _shown = -1f;
        private int _guestId;
        private double _saidAt = double.NegativeInfinity;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _row != null && _stars.Length == 5 && Array.TrueForAll(_stars, star => star != null)
            && _bars.Length == 4 && Array.TrueForAll(_bars, bar => bar != null) && _weakest != null && _opinion != null && _pictures.Length == 4
            && Array.TrueForAll(_pictures, picture => picture != null) && _bubbles.Length == 5
            && Array.TrueForAll(_bubbles, picture => picture != null);

        /// <summary>Connects the view.</summary>
        public void Bind(
            IShopStars state, ICustomersRead customers, ITuned<StarTuning> tuning, ICameraRig camera, IDecorSession decor,
            ISaveService saves, IGameClock clock, IRealTime time)
        {
            _state = state;
            _customers = customers;
            _tuning = tuning;
            _camera = camera;
            _decor = decor;
            _saves = saves;
            _clock = clock;
            _time = time;
            UiParts.Show(_row.gameObject, false);
            UiParts.Show(_opinion.gameObject, false);
            _state.OpinionShown += OnOpinionShown;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_state == null) return;

            _state.OpinionShown -= OnOpinionShown;
            _state = null;
        }

        /// <summary>Call once per frame. Allocates nothing.</summary>
        public void LateTick()
        {
            DrawOpinion();
            for (int i = 0; i < _bars.Length; i++) DrawBar(_bars[i], _state.MarkOf((ShopMark)i));

            bool isShown = _saves.IsLoaded && !_decor.IsActive;
            _size = Mathf.MoveTowards(_size, isShown ? 1f : 0f, _time.RealDelta / ShowTime);
            UiParts.Show(_row.gameObject, _size > 0f);
            if (_size <= 0f) return;

            UiParts.Scale(_row, Ease.OutBack(_size));
            float stars = _state.Stars;
            float next = _shown < 0f ? stars : Mathf.MoveTowards(_shown, stars, _time.RealDelta / FillTime);
            if (next != _shown)
            {
                _shown = next;
                for (int i = 0; i < _stars.Length; i++) _stars[i].fillAmount = Mathf.Clamp01(_shown - i);
            }

            DrawWeakest();
        }

        // Small steps are not drawn, so the page is not built again for each guest.
        private static void DrawBar(Image bar, float mark)
        {
            float next = Mathf.Max(LeastBar, Mathf.Round(mark * BarSteps) / BarSteps);
            RectTransform place = bar.rectTransform;
            if (place.anchorMax.x == next) return;

            place.anchorMax = new Vector2(next, 1f);
            bar.color = Color.Lerp(Poor, Good, next);
        }

        private void DrawWeakest()
        {
            int weakest = 0;
            for (int i = 1; i < 4; i++)
            {
                if (_state.MarkOf((ShopMark)i) < _state.MarkOf((ShopMark)weakest)) weakest = i;
            }

            bool isWeak = _state.MarkOf((ShopMark)weakest) < _tuning.Value.ComplaintBelow;
            UiParts.Show(_weakest.gameObject, isWeak);
            if (isWeak && _weakest.sprite != _pictures[weakest]) _weakest.sprite = _pictures[weakest];
        }

        // Pops up over the head, stays with the guest, and fades.
        private void DrawOpinion()
        {
            var motion = new TimedMotion(_saidAt, OpinionTime);
            CustomerInfo guest = motion.IsDone(_clock.GameTime) ? null : Find(_guestId);
            UiParts.Show(_opinion.gameObject, guest != null);
            if (guest == null) return;

            float progress = motion.Progress(_clock.GameTime);
            float size = Ease.OutBack(Mathf.Clamp01(progress / GrowShare));
            CameraPose pose = _camera.Pose;
            Transform place = _opinion.transform;
            place.SetPositionAndRotation(
                new Vector3(guest.Position.X, OpinionHeight + OpinionRise * progress, guest.Position.Y),
                Quaternion.Euler(pose.PitchDegrees, pose.YawDegrees, 0f));
            place.localScale = Vector3.one * (size * OpinionWidth / _opinion.sprite.bounds.size.x);
            _opinion.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((progress - FadeShare) / (1f - FadeShare)));
        }

        private void OnOpinionShown(Opinion opinion)
        {
            _guestId = opinion.CustomerId;
            _saidAt = _clock.GameTime;
            _opinion.sprite = _bubbles[(int)opinion.Mark];
        }

        private CustomerInfo Find(int id)
        {
            for (int i = 0; i < _customers.All.Count; i++)
            {
                if (_customers.All[i].Id == id) return _customers.All[i];
            }

            return null;
        }
    }
}
