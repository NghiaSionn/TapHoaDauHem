using System;
using TapHoa.Logic.Feature;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// How the thief holds the arms and the head: on tiptoe, looking around, running with a sack, saying sorry. Pure
    /// functions of the time. Rules: design/gdd/thief.md.
    /// </summary>
    /// <example><code>HelperPose pose = ThiefMotion.At(thief.State, now - thief.StateSince);</code></example>
    public static class ThiefMotion
    {
        // The jump of somebody who is caught. Seconds and metres.
        private const float StartleTime = 0.35f;
        private const float StartleHeight = 0.24f;

        /// <summary>The pose without the steps.</summary>
        /// <param name="seconds">Since this state began.</param>
        public static HelperPose At(ThiefState state, double seconds)
        {
            float time = (float)seconds;
            switch (state)
            {
                case ThiefState.Looking:
                    return new HelperPose { LeftArm = 40f, RightArm = 40f, Turn = 55f * Wave(time, 0.7f), Nod = 6f };
                case ThiefState.Taking:
                    float reach = Math.Abs(Wave(time, 0.65f));
                    return new HelperPose { LeftArm = 30f + 65f * reach, RightArm = 30f + 65f * reach, Nod = 10f };
                case ThiefState.Fleeing:
                    return new HelperPose { LeftArm = 165f, RightArm = 120f, Lean = 5f * Wave(time, 2.5f), Nod = -8f };
                case ThiefState.Caught:
                    float jump = Math.Min(1f, time / StartleTime);
                    bool isSorry = time > StartleTime;
                    return new HelperPose
                    {
                        Height = StartleHeight * 4f * jump * (1f - jump),
                        LeftArm = isSorry ? 60f : 170f,
                        RightArm = isSorry ? 60f : 170f,
                        Nod = isSorry ? 18f + 12f * Wave(time - StartleTime, 1.2f) : -10f,
                    };
                case ThiefState.Leaving:
                    return new HelperPose { LeftArm = 4f, RightArm = 4f, Nod = 22f };
                default:
                    return new HelperPose
                    {
                        LeftArm = 72f + 14f * Wave(time, 0.8f), RightArm = 72f - 14f * Wave(time, 0.8f), Nod = 8f,
                        Turn = 12f * Wave(time, 0.4f),
                    };
            }
        }

        private static float Wave(float time, float perSecond) => (float)Math.Sin(2d * Math.PI * time * perSecond);
    }
}
