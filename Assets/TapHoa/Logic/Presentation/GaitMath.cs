using System;

namespace TapHoa.Logic.Presentation
{
    /// <summary>How somebody walks. Each kind of person has their own numbers. Metres and degrees.</summary>
    /// <example><code>var slow = new GaitStyle(rate: 1f, hop: 0.02f, tall: 0.02f, legs: 16f, arms: 8f, sway: 5f, bend: 10f);</code></example>
    public readonly struct GaitStyle
    {
        /// <summary>Steps for each step of the rules. A child takes more of them.</summary>
        public readonly float Rate;

        /// <summary>How high the body goes between two steps.</summary>
        public readonly float Hop;

        /// <summary>How much of its height the body gains between two steps, and loses when a foot comes down.</summary>
        public readonly float Tall;

        /// <summary>How far a leg goes to the front and to the back.</summary>
        public readonly float Legs;

        /// <summary>The same for an arm.</summary>
        public readonly float Arms;

        /// <summary>How far the body leans over the foot it stands on.</summary>
        public readonly float Sway;

        /// <summary>How far the body bends to the front while it walks.</summary>
        public readonly float Bend;

        /// <summary>Creates a way to walk.</summary>
        public GaitStyle(float rate, float hop, float tall, float legs, float arms, float sway, float bend)
        {
            Rate = rate;
            Hop = hop;
            Tall = tall;
            Legs = legs;
            Arms = arms;
            Sway = sway;
            Bend = bend;
        }
    }

    /// <summary>How a body is held in one moment of a walk, compared with standing. Metres and degrees.</summary>
    public readonly struct GaitPose
    {
        /// <summary>Above the floor.</summary>
        public readonly float Height;

        /// <summary>Height of the body as a part of its own.</summary>
        public readonly float Tall;

        /// <summary>Bent to the front.</summary>
        public readonly float Forward;

        /// <summary>Leaning to local +x.</summary>
        public readonly float Side;

        /// <summary>The leg at local -x: over 0 is to the front. The other leg is the opposite.</summary>
        public readonly float LeftLeg;

        /// <summary>The arm at local -x: over 0 is to the front. The other arm is the opposite.</summary>
        public readonly float LeftArm;

        internal GaitPose(float height, float tall, float forward, float side, float leftLeg, float leftArm)
        {
            Height = height;
            Tall = tall;
            Forward = forward;
            Side = side;
            LeftLeg = leftLeg;
            LeftArm = leftArm;
        }
    }

    /// <summary>
    /// The walk and the blink as pure functions: design/gdd/customers.md, Visual/Audio Requirements, and ADR-0010,
    /// section 2. The feet are furthest apart when a foot comes down, which is at each whole step.
    /// </summary>
    /// <example><code>GaitPose pose = GaitMath.At(style, customer.StepPhase, 1f);</code></example>
    public static class GaitMath
    {
        // Seconds.
        private const double ClosedTime = 0.12;
        private const double ShortestGap = 3.0;
        private const double GapStep = 0.4;
        private const int GapCount = 6;

        /// <summary>Returns the pose.</summary>
        /// <param name="stepPhase">Steps since the walk began.</param>
        /// <param name="strength">1 while walking, 0 while standing, and between them for a moment at each stop.</param>
        /// <example><code>GaitPose standing = GaitMath.At(style, 3.2f, 0f);</code></example>
        public static GaitPose At(in GaitStyle style, float stepPhase, float strength)
        {
            float k = Math.Min(1f, Math.Max(0f, strength));
            float angle = MathF.PI * stepPhase * style.Rate;
            float between = MathF.Sin(angle);
            float apart = MathF.Cos(angle);
            float up = Math.Abs(between);
            return new GaitPose(
                up * style.Hop * k,
                1f + (up - 0.5f) * style.Tall * k,
                style.Bend * k,
                between * style.Sway * k,
                apart * style.Legs * k,
                -apart * style.Arms * k);
        }

        /// <summary>
        /// Whether the eyes are closed. Each number blinks in its own rhythm, once in three to five seconds.
        /// </summary>
        /// <example><code>bool isClosed = GaitMath.IsBlinking(clock.GameTime, customer.Id);</code></example>
        public static bool IsBlinking(double time, int number)
        {
            int own = (number & int.MaxValue) % GapCount;
            double gap = ShortestGap + GapStep * own;
            double since = (time + own * 0.7) % gap;
            return since >= 0.0 && since < ClosedTime;
        }
    }
}
