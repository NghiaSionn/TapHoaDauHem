using System;
using UnityEngine;
using UnityEngine.UI;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Pictures of items on their way over every other screen. The view that owns a flight asks for its picture again in
    /// each frame. Rules: ADR-0012, sections 2 and 6. Main thread only.
    /// </summary>
    /// <example><code>
    /// flyView.Draw(icon, pixels, 44f); // in the LateTick of another view
    /// flyView.LateTick();              // after all of them
    /// </code></example>
    public sealed class FlyView : GameView
    {
        [SerializeField, Tooltip("One picture for each item that can fly at the same time.")]
        private Image[] _pictures = Array.Empty<Image>();

        private int _used;

        /// <summary>True when there is at least one picture and none is missing.</summary>
        public bool HasAllParts => _pictures.Length > 0 && Array.TrueForAll(_pictures, picture => picture != null);

        /// <summary>Starts with nothing on the screen.</summary>
        public void Bind()
        {
            foreach (Image picture in _pictures) picture.enabled = false;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
        }

        /// <summary>Shows a picture in this frame. Does nothing when all are in use.</summary>
        /// <param name="icon">The picture.</param>
        /// <param name="pixels">Its middle on the screen.</param>
        /// <param name="size">Width in dp.</param>
        public void Draw(Sprite icon, NVector2 pixels, float size)
        {
            if (_used >= _pictures.Length) return;

            Image picture = _pictures[_used++];
            if (picture.sprite != icon) picture.sprite = icon;
            picture.enabled = true;
            picture.rectTransform.sizeDelta = new Vector2(size, size);
            UiParts.MoveTo(picture.rectTransform, pixels);
        }

        /// <summary>Hides the pictures that nobody asked for in this frame.</summary>
        public void LateTick()
        {
            for (int i = _used; i < _pictures.Length; i++)
            {
                if (_pictures[i].enabled) _pictures[i].enabled = false;
            }

            _used = 0;
        }
    }
}
