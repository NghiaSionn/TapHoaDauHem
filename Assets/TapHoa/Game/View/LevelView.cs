using System;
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
    /// The level of the shop beside the money: a number, a ring that fills, and a red dot when the book has something new.
    /// A tap opens the book. Rules: design/gdd/shop-level.md. Main thread only.
    /// </summary>
    /// <example><code>levelView.LateTick(); // once per frame</code></example>
    public sealed class LevelView : GameView
    {
        // Seconds and parts of the size.
        private const float ShowTime = 0.25f;
        private const float FillTime = 0.4f;
        private const float HopTime = 0.5f;
        private const float Hop = 0.3f;

        [SerializeField, Tooltip("The whole badge.")]
        private RectTransform _badge;

        [SerializeField, Tooltip("Opens the book.")]
        private Button _button;

        [SerializeField, Tooltip("The number.")]
        private TMP_Text _number;

        [SerializeField, Tooltip("The part of the points for the next level. A filled picture.")]
        private Image _fill;

        [SerializeField, Tooltip("Something new is in the book.")]
        private GameObject _dot;

        private IShopLevel _level;
        private ShopBook _book;
        private IDecorSession _decor;
        private ISaveService _saves;
        private IRealTime _time;
        private ICommandRunner _commands;
        private int _shownLevel;
        private float _shownFill = -1f;
        private float _size;
        private double _hopAt = double.NegativeInfinity;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts =>
            _badge != null && _button != null && _number != null && _fill != null && _dot != null;

        /// <summary>Connects the badge.</summary>
        public void Bind(
            IShopLevel level, ShopBook book, IDecorSession decor, ISaveService saves, IRealTime time,
            ICommandRunner commands)
        {
            _level = level;
            _book = book;
            _decor = decor;
            _saves = saves;
            _time = time;
            _commands = commands;
            UiParts.Show(_badge.gameObject, false);
            _button.onClick.AddListener(OnTapped);
            _level.LevelUp += OnLevelUp;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_level == null) return;

            _button.onClick.RemoveListener(OnTapped);
            _level.LevelUp -= OnLevelUp;
            _level = null;
        }

        /// <summary>Call once per frame. Allocates nothing while the level stays.</summary>
        public void LateTick()
        {
            bool isShown = _saves.IsLoaded && !_decor.IsActive;
            _size = Mathf.MoveTowards(_size, isShown ? 1f : 0f, _time.RealDelta / ShowTime);
            UiParts.Show(_badge.gameObject, _size > 0f);
            if (_size <= 0f) return;

            if (_shownLevel != _level.Level)
            {
                _shownLevel = _level.Level;
                _number.SetText("{0}", _shownLevel);
            }

            float fill = (float)_level.Points / _level.PointsNeeded;

            // After a level it starts empty again, and does not run backwards.
            _shownFill = _shownFill < 0f || fill < _shownFill
                ? fill : Mathf.MoveTowards(_shownFill, fill, _time.RealDelta / FillTime);
            if (_fill.fillAmount != _shownFill) _fill.fillAmount = _shownFill;

            UiParts.Show(_dot, _book.HasNews);
            float hop = Hop * UiParts.Hop(new TimedMotion(_hopAt, HopTime).Progress(_time.RealTime));
            UiParts.Scale(_badge, Ease.OutBack(_size) * (1f + hop));
        }

        private void OnLevelUp(int level) => _hopAt = _time.RealTime;

        private void OnTapped() => _commands.Run(_book.Open);
    }
}
