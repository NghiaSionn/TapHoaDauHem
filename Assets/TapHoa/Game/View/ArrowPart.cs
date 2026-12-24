using System;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The picture of a guide arrow. Its shadow falls down whatever way it points. The picture points down by itself.
    /// </summary>
    /// <example><code>arrow.Turn(90f); // points up</code></example>
    public sealed class ArrowPart : MonoBehaviour
    {
        /// <summary>The way of an arrow over its target.</summary>
        public const float Down = -90f;

        /// <summary>The way of an arrow under its target.</summary>
        public const float Up = 90f;

        [SerializeField, Tooltip("The arrow and its shadow.")]
        private RectTransform[] _pictures = Array.Empty<RectTransform>();

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _pictures.Length > 0 && Array.TrueForAll(_pictures, picture => picture != null);

        /// <summary>Points somewhere: 0 is right, 90 is up.</summary>
        public void Turn(float degrees)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, degrees - Down);
            foreach (RectTransform picture in _pictures)
            {
                if (picture.localRotation != turn) picture.localRotation = turn;
            }
        }

        /// <summary>Sets width and height, in dp.</summary>
        /// <example><code>arrow.Resize(tuning.ArrowSize);</code></example>
        public void Resize(float size)
        {
            var wanted = new Vector2(size, size);
            var part = (RectTransform)transform;
            if (part.sizeDelta != wanted) part.sizeDelta = wanted;
        }
    }
}
