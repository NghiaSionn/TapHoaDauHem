using System;
using TapHoa.Logic.Feature;

namespace TapHoa.Logic.Presentation
{
    /// <summary>How a body and the thing it carries are held, compared with standing. Degrees and metres.</summary>
    public readonly struct TrickPose
    {
        /// <summary>Standing.</summary>
        public static readonly TrickPose Standing = new TrickPose(tall: 1f, thingWide: 1f);

        /// <summary>Turned around the vertical axis.</summary>
        public readonly float Turn;

        /// <summary>Bent forwards.</summary>
        public readonly float Forward;

        /// <summary>Leaning to one side.</summary>
        public readonly float Side;

        /// <summary>Above the floor.</summary>
        public readonly float Height;

        /// <summary>Height of the body as a part of its own.</summary>
        public readonly float Tall;

        /// <summary>The thing, turned around the vertical axis against the body.</summary>
        public readonly float ThingTurn;

        /// <summary>The thing, leaning to one side.</summary>
        public readonly float ThingSide;

        /// <summary>Width of the thing as a part of its own.</summary>
        public readonly float ThingWide;

        internal TrickPose(
            float turn = 0f, float forward = 0f, float side = 0f, float height = 0f, float tall = 0f, float thingTurn = 0f,
            float thingSide = 0f, float thingWide = 0f)
        {
            Turn = turn;
            Forward = forward;
            Side = side;
            Height = height;
            Tall = tall;
            ThingTurn = thingTurn;
            ThingSide = thingSide;
            ThingWide = thingWide;
        }
    }

    /// <summary>
    /// The eight tricks as pure functions: design/gdd/funny-customers.md, trick_pose. At the start and at the end each of
    /// them is the standing pose.
    /// </summary>
    /// <example><code>TrickPose pose = TrickMath.At(Trick.Float, 0.5f); // 0.6 metres above the floor</code></example>
    public static class TrickMath
    {
        /// <summary>Returns the pose.</summary>
        /// <param name="progress">0 to 1. Outside of it the guest stands.</param>
        /// <param name="strength">1 for the whole trick, 0 for standing: for a trick that is broken off.</param>
        public static TrickPose At(Trick trick, float progress, float strength = 1f)
        {
            if (!(progress > 0f && progress < 1f && strength > 0f)) return TrickPose.Standing;

            float once = Wave(0.5f, progress);
            float k = Math.Min(strength, 1f);
            switch (trick)
            {
                case Trick.Look:
                    float look = 50f * Wave(2f, progress) * k;
                    return new TrickPose(turn: look, tall: 1f, thingTurn: -2f * look, thingWide: 1f);
                case Trick.Bow:
                    return new TrickPose(forward: 35f * once * k, tall: 1f, thingWide: 1f);
                case Trick.Float:
                    return new TrickPose(height: 0.6f * once * k, tall: 1f, thingWide: 1f);
                case Trick.Doze:
                    return new TrickPose(side: 18f * once * k, tall: 1f - 0.08f * once * k, thingWide: 1f);
                case Trick.Spin:
                    float spin = 720f * progress * progress * (3f - 2f * progress);

                    // Broken off: the short way back.
                    if (k < 1f) spin = MathF.IEEERemainder(spin, 360f) * k;
                    return new TrickPose(turn: spin, tall: 1f, thingWide: 1f);
                case Trick.Pop:
                    return new TrickPose(tall: 1f, thingWide: 1f - 0.6f * Math.Abs(Wave(1f, progress)) * k);
                case Trick.Rustle:
                    return new TrickPose(side: 8f * Wave(8f, progress) * once * k, tall: 1f, thingWide: 1f);
                case Trick.Dance:
                    float beat = Wave(2f, progress) * k;
                    return new TrickPose(height: 0.25f * Math.Abs(beat), tall: 1f, thingSide: 12f * beat, thingWide: 1f);
                default:
                    return TrickPose.Standing;
            }
        }

        // This many whole waves in one trick.
        private static float Wave(float count, float progress) => MathF.Sin(2f * MathF.PI * count * progress);
    }
}
