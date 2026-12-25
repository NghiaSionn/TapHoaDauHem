using System;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The way of a unit from its shelf to the floor: down, two small jumps, still. No physics. Formula:
    /// design/gdd/falling-goods.md, Formulas.
    /// </summary>
    /// <example><code>float height = FallMath.Height(shelfHeight, progress);</code></example>
    public static class FallMath
    {
        /// <summary>The part of the fall at which the unit touches the floor for the first time.</summary>
        public const float FirstTouch = 0.45f;

        private const float SecondTouch = 0.78f;
        private const float FirstJump = 0.22f;
        private const float SecondJump = 0.07f;

        /// <summary>How far along the floor it is, 0 to 1. It gets slower toward the end.</summary>
        /// <param name="progress">0 to 1.</param>
        /// <example><code>Vector3 floor = Vector3.Lerp(from, to, FallMath.Along(progress));</code></example>
        public static float Along(float progress) => 1f - (1f - progress) * (1f - progress);

        /// <summary>How high it is above the place where it will lie. Metres.</summary>
        /// <param name="from">How high its slot is above that place.</param>
        /// <param name="progress">0 to 1.</param>
        /// <example><code>float height = FallMath.Height(0.6f, 0.5f);</code></example>
        public static float Height(float from, float progress)
        {
            if (progress < FirstTouch)
            {
                float part = progress / FirstTouch;
                return from * (1f - part * part);
            }

            return progress < SecondTouch
                ? Jump(FirstJump, (progress - FirstTouch) / (SecondTouch - FirstTouch))
                : Jump(SecondJump, (progress - SecondTouch) / (1f - SecondTouch));
        }

        private static float Jump(float height, float part) => MathF.Max(height * 4f * part * (1f - part), 0f);
    }
}
