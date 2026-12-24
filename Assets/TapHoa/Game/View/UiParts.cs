using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>Small steps that every screen repeats. Each writes only what changed: a write redraws the canvas.</summary>
    internal static class UiParts
    {
        // A hundredth of a pixel. A place on the screen comes back from the canvas a little different.
        private const float SamePlace = 0.0001f;

        /// <summary>Moves the middle of a part to a point of the screen, in pixels. For overlay canvases.</summary>
        public static void MoveTo(RectTransform part, NVector2 pixels)
        {
            var position = new Vector3(pixels.X, pixels.Y, 0f);
            if ((part.position - position).sqrMagnitude > SamePlace) part.position = position;
        }

        /// <summary>Scales a part evenly.</summary>
        public static void Scale(Transform part, float scale)
        {
            if (part.localScale.x != scale) part.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>Switches an object on or off.</summary>
        public static void Show(GameObject part, bool isShown)
        {
            if (part.activeSelf != isShown) part.SetActive(isShown);
        }

        /// <summary>Up to a peak and back: 0 at both ends of the way, 1 in the middle.</summary>
        public static float Hop(float progress) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress));

        /// <summary>To the left and right and back again, getting smaller: -1 to 1.</summary>
        public static float Shake(float progress) => Mathf.Sin(6f * Mathf.PI * progress) * (1f - progress);
    }
}
