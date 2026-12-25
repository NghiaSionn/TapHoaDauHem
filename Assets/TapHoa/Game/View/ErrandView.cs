using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The small pill under the money: what a neighbour asks for, how far it is, and what the thanks is. It is only to look
    /// at. Rules: design/gdd/errands.md. Main thread only.
    /// </summary>
    /// <example><code>errandView.LateTick(); // once per frame, after the HUD</code></example>
    public sealed class ErrandView : GameView
    {
        // Seconds.
        private const float HopTime = 0.2f;
        private const float ShowTime = 0.25f;
        private const float ThanksTime = 1.6f;
        private const float Hop = 0.12f;

        [SerializeField, Tooltip("The whole pill.")]
        private RectTransform _pill;

        [SerializeField, Tooltip("What it is about.")]
        private Image _icon;

        [SerializeField, Tooltip("How far it is.")]
        private TMP_Text _count;

        [SerializeField, Tooltip("What the thanks is.")]
        private Image _thanks;

        [SerializeField, Tooltip("Guests to serve.")]
        private Sprite _guests;

        [SerializeField, Tooltip("Shelves to fill.")]
        private Sprite _shelf;

        [SerializeField, Tooltip("A ticket for the gift machine.")]
        private Sprite _ticket;

        [SerializeField, Tooltip("Money.")]
        private Sprite _coin;

        private readonly char[] _letters = new char[16];

        private IErrands _errands;
        private IGiftMachine _machine;
        private ItemVisuals _visuals;
        private IRealTime _time;
        private IDecorSession _decor;
        private ITuned<GiftTuning> _tuning;
        private ErrandKind _shownKind;
        private string _shownGoodId;
        private int _shownDone = -1;
        private double _hopAt = double.NegativeInfinity;
        private double _thankedAt = double.NegativeInfinity;
        private float _size;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _pill != null && _icon != null && _count != null && _thanks != null && _guests != null
            && _shelf != null && _ticket != null && _coin != null;

        /// <summary>Connects the pill.</summary>
        public void Bind(
            IErrands errands, IGiftMachine machine, ItemVisuals visuals, IRealTime time, IDecorSession decor,
            ITuned<GiftTuning> tuning)
        {
            _errands = errands;
            _machine = machine;
            _visuals = visuals;
            _time = time;
            _decor = decor;
            _tuning = tuning;
            UiParts.Show(_pill.gameObject, false);
            _errands.Progressed += OnProgressed;
            _errands.Finished += OnFinished;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_errands == null) return;

            _errands.Progressed -= OnProgressed;
            _errands.Finished -= OnFinished;
            _errands = null;
        }

        /// <summary>Call once per frame. Allocates nothing while nothing changes.</summary>
        public void LateTick()
        {
            double now = _time.RealTime;
            bool isThanking = now - _thankedAt < ThanksTime;
            bool isShown = (isThanking || _errands.Kind != ErrandKind.None) && !_decor.IsActive;
            _size = Mathf.MoveTowards(_size, isShown ? 1f : 0f, _time.RealDelta / ShowTime);
            UiParts.Show(_pill.gameObject, _size > 0f);
            if (_size <= 0f) return;

            if (!isThanking && _errands.Kind != ErrandKind.None) Draw();
            float hop = Hop * UiParts.Hop(new TimedMotion(_hopAt, HopTime).Progress(now));
            UiParts.Scale(_pill, Ease.OutBack(_size) * (1f + hop));
            float wave = isThanking ? 0.45f * UiParts.Hop((float)((now - _thankedAt) / ThanksTime)) : 0f;
            UiParts.Scale(_thanks.transform, 1f + wave);
        }

        private void Draw()
        {
            if (_shownKind != _errands.Kind || _shownGoodId != _errands.GoodId)
            {
                _shownKind = _errands.Kind;
                _shownGoodId = _errands.GoodId;
                _shownDone = -1;
                _icon.sprite = PictureOf();
                _thanks.sprite = _machine.HasAll ? _coin : _ticket;
            }

            if (_shownDone == _errands.Done) return;

            _shownDone = _errands.Done;
            int length = MoneyFormat.WriteNumber(_shownDone, _letters, 0);
            _letters[length++] = '/';
            length += MoneyFormat.WriteNumber(_errands.Target, _letters, length);
            _count.SetCharArray(_letters, 0, length);
        }

        private Sprite PictureOf() => _shownKind switch
        {
            ErrandKind.SellGood when _visuals.TryGetGood(_shownGoodId, out ItemVisuals.GoodVisual good) => good.Icon,
            ErrandKind.ServeGuests => _guests,
            _ => _shelf,
        };

        private void OnProgressed() => _hopAt = _time.RealTime;

        private void OnFinished(bool isTicket)
        {
            _thankedAt = _time.RealTime;
            _shownKind = ErrandKind.None;
            _thanks.sprite = isTicket ? _ticket : _coin;
            _letters[0] = '+';
            int length = 1 + (isTicket
                ? MoneyFormat.WriteNumber(1, _letters, 1)
                : MoneyFormat.Write(_tuning.Value.ErrandMoney, _letters, 1));
            _count.SetCharArray(_letters, 0, length);
        }
    }
}
