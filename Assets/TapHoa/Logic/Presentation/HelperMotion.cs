using System;

namespace TapHoa.Logic.Presentation
{
    /// <summary>What somebody behind the counter does while nobody pays.</summary>
    public enum HelperHabit : byte
    {
        /// <summary>Taps a rhythm on the counter.</summary>
        Tap,

        /// <summary>Loses a sandal and turns to look for it.</summary>
        LoseSandal,

        /// <summary>Fans the goods.</summary>
        Fan,

        /// <summary>Sways to the radio.</summary>
        Sway,

        /// <summary>Counts, nods, and counts again.</summary>
        Count,

        /// <summary>Reaches for the hat, and there is a receipt.</summary>
        Hat,

        /// <summary>Sings.</summary>
        Sing,
    }

    /// <summary>How somebody behind the counter stands. Metres and degrees.</summary>
    public struct HelperPose
    {
        /// <summary>The feet over the floor.</summary>
        public float Height;

        /// <summary>To the left or right as seen from above.</summary>
        public float Turn;

        /// <summary>To the side.</summary>
        public float Lean;

        /// <summary>The head to the front.</summary>
        public float Nod;

        /// <summary>The left arm to the front and up.</summary>
        public float LeftArm;

        /// <summary>The right arm to the front and up.</summary>
        public float RightArm;
    }

    /// <summary>
    /// The small habits of the people who help, and the movement of the scan. Rules: design/gdd/helpers.md. Pure
    /// calculation, allocates nothing.
    /// </summary>
    /// <example><code>HelperPose pose = HelperMotion.Idle(HelperHabit.Fan, clock.GameTime);</code></example>
    public static class HelperMotion
    {
        // A habit takes a few seconds, and then there is a rest. Seconds.
        private const double Cycle = 6d;
        private const double Busy = 3.6d;

        /// <summary>The pose of a habit. It begins and ends with standing still.</summary>
        /// <param name="gameTime">The habit stops with the clock.</param>
        public static HelperPose Idle(HelperHabit habit, double gameTime)
        {
            float time = (float)(gameTime % Cycle);
            var pose = new HelperPose { Height = 0.006f * Wave(time, 0.5f), LeftArm = 4f, RightArm = 4f };
            if (time >= Busy) return pose;

            float progress = time / (float)Busy;
            float ease = Math.Min(1f, 5f * Math.Min(progress, 1f - progress));
            switch (habit)
            {
                case HelperHabit.Tap:
                    pose.LeftArm += ease * (46f + 12f * Wave(time, 2.5f));
                    pose.RightArm += ease * (46f - 12f * Wave(time, 2.5f));
                    pose.Nod = ease * 4f * Wave(time, 1.25f);
                    break;
                case HelperHabit.LoseSandal:
                    pose.Turn = ease * 70f;
                    pose.Nod = ease * 24f;
                    pose.Height += 0.09f * ease * Math.Abs(Wave(time, 0.8f));
                    break;
                case HelperHabit.Fan:
                    pose.Turn = 14f * ease * Wave(time, 0.3f);
                    pose.RightArm += ease * (62f + 20f * Wave(time, 2f));
                    break;
                case HelperHabit.Sway:
                    pose.Lean = 8f * ease * Wave(time, 1f);
                    pose.Nod = 7f * ease * Wave(time, 2f);
                    pose.Height += 0.03f * ease * Math.Abs(Wave(time, 1f));
                    break;
                case HelperHabit.Count:
                    pose.RightArm += ease * (52f + 14f * Math.Abs(Wave(time, 0.85f)));
                    pose.Nod = ease * (10f + 8f * Math.Abs(Wave(time, 0.85f)));
                    break;
                case HelperHabit.Hat:
                    pose.RightArm += 150f * ease;
                    pose.LeftArm += 30f * ease;
                    pose.Nod = -8f * ease;
                    break;
                default:
                    pose.LeftArm += ease * (55f + 14f * Wave(time, 0.55f));
                    pose.RightArm += ease * (55f - 14f * Wave(time, 0.55f));
                    pose.Lean = 5f * ease * Wave(time, 0.55f);
                    pose.Nod = -9f * ease;
                    break;
            }

            return pose;
        }

        /// <summary>The pose while somebody pays: both hands at the counter, and the right one goes over the scanner.</summary>
        /// <param name="gameTime">The movement stops with the clock.</param>
        /// <example><code>HelperPose pose = HelperMotion.Scan(clock.GameTime);</code></example>
        public static HelperPose Scan(double gameTime)
        {
            float wave = Wave((float)(gameTime % 60d), 1f);
            return new HelperPose { LeftArm = 50f, RightArm = 58f + 16f * wave, Turn = 6f * wave, Nod = 8f };
        }

        /// <summary>Two hands on a broom that goes from side to side.</summary>
        /// <param name="gameTime">Game time, not real time.</param>
        public static HelperPose Sweep(double gameTime)
        {
            float wave = SweepWave(gameTime);
            return new HelperPose
            {
                LeftArm = 48f - 10f * wave, RightArm = 62f + 10f * wave, Turn = 16f * wave, Lean = -4f * wave, Nod = 16f,
            };
        }

        /// <summary>Where the broom is in its stroke, from -1 at the left to 1 at the right.</summary>
        /// <example><code>broom.localRotation = Quaternion.Euler(0f, 0f, 20f * HelperMotion.SweepWave(now));</code></example>
        public static float SweepWave(double gameTime) => Wave((float)(gameTime % 60d), 1.5f);

        private static float Wave(float time, float perSecond) => (float)Math.Sin(2d * Math.PI * time * perSecond);
    }
}
