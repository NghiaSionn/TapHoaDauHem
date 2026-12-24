using System;
using TapHoa.Game.Data;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// One box of simple shapes until the real model exists (ADR-0007). Its origin is in the middle of the bottom. The
    /// tape and the picture on it tell the goods. Rules: design/gdd/ordering.md, Visual Requirements. Main thread only.
    /// </summary>
    /// <example><code>
    /// model.SetGoods(visual);
    /// model.SetShape(height: 0.22f, isOpened: true);
    /// </code></example>
    public sealed class BoxModel : MonoBehaviour
    {
        // A cream pattern would be gone on a cream tape.
        private const float LightTape = 0.85f;

        [SerializeField, Tooltip("The sides, 1 m high at scale 1.")]
        private Transform _sides;

        [SerializeField, Tooltip("Everything at the upper edge.")]
        private Transform _lid;

        [SerializeField, Tooltip("Under the lid: shown while the box is closed.")]
        private GameObject _closed;

        [SerializeField, Tooltip("Under the lid: shown once the box was opened.")]
        private GameObject _open;

        [SerializeField, Tooltip("Get the colour of the tape.")]
        private SpriteRenderer[] _tapes = Array.Empty<SpriteRenderer>();

        [SerializeField, Tooltip("Dots on the tape, for goods that have them.")]
        private SpriteRenderer[] _dots = Array.Empty<SpriteRenderer>();

        [SerializeField, Tooltip("Stripes on the tape, for goods that have them.")]
        private SpriteRenderer[] _stripes = Array.Empty<SpriteRenderer>();

        [SerializeField, Tooltip("Colour of dots and stripes on most tapes.")]
        private Color _onDarkTape = new Color(1f, 0.957f, 0.878f);

        [SerializeField, Tooltip("Colour of dots and stripes on a tape that is nearly white.")]
        private Color _onLightTape = new Color(0.91f, 0.263f, 0.227f);

        [SerializeField, Tooltip("Get the picture of the goods.")]
        private SpriteRenderer[] _icons = Array.Empty<SpriteRenderer>();

        [SerializeField, Tooltip("Width of a picture. Metres.")]
        private float _iconWidth = 0.26f;

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts =>
            _sides != null && _lid != null && _closed != null && _open != null && _tapes.Length > 0 && _icons.Length > 0
            && Array.TrueForAll(_tapes, tape => tape != null) && Array.TrueForAll(_dots, dots => dots != null)
            && Array.TrueForAll(_stripes, stripes => stripes != null)
            && Array.TrueForAll(_icons, icon => icon != null);

        /// <summary>Shows what is in the box.</summary>
        public void SetGoods(ItemVisuals.GoodVisual visual)
        {
            foreach (SpriteRenderer tape in _tapes) tape.color = visual.TapeColor;
            ShowPattern(_dots, visual.TapePattern == TapePattern.Dots, visual.TapeColor);
            ShowPattern(_stripes, visual.TapePattern == TapePattern.Stripes, visual.TapeColor);
            foreach (SpriteRenderer icon in _icons)
            {
                icon.sprite = visual.Icon;
                if (visual.Icon != null) icon.transform.localScale = Vector3.one * (_iconWidth / visual.Icon.bounds.size.x);
            }
        }

        private void ShowPattern(SpriteRenderer[] pattern, bool isShown, Color tape)
        {
            Color color = tape.grayscale > LightTape ? _onLightTape : _onDarkTape;
            foreach (SpriteRenderer part in pattern)
            {
                part.gameObject.SetActive(isShown);
                part.color = color;
            }
        }

        /// <summary>Shows how full the box is.</summary>
        /// <param name="height">In metres.</param>
        /// <param name="isOpened">Whether a unit left it already.</param>
        public void SetShape(float height, bool isOpened)
        {
            _sides.localScale = new Vector3(1f, height, 1f);
            _lid.localPosition = new Vector3(0f, height, 0f);
            if (_closed.activeSelf == isOpened) _closed.SetActive(!isOpened);
            if (_open.activeSelf != isOpened) _open.SetActive(isOpened);
        }
    }
}
