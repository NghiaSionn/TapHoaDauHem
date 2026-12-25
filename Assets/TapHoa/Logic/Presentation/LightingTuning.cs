using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// The sets of light the shop knows, and its lamp. Immutable. Rules: design/art/art-bible.md, section 2, and
    /// design/gdd/day-night-clock.md, rules 9 to 13.
    /// </summary>
    /// <example><code>LightingState night = tuning.Night;</code></example>
    public sealed class LightingTuning
    {
        // GDD, rule 10: more than this and the shadows leave the painted ones.
        private const float MaxSunTurn = 15f;

        /// <summary>Makes the numbers. <see cref="Check"/> finds bad ones.</summary>
        /// <example><code>var tuning = new LightingTuning(morning, afternoon, night, display, amber, 1.4f, 7f);</code></example>
        public LightingTuning(
            LightingState morning, LightingState afternoon, LightingState night, LightingState display,
            Vector3 lampColour, float lampIntensity, float lampRange)
        {
            Morning = morning;
            Afternoon = afternoon;
            Night = night;
            Display = display;
            LampColour = lampColour;
            LampIntensity = lampIntensity;
            LampRange = lampRange;
        }

        /// <summary>From dawn to the early afternoon.</summary>
        /// <example><code>LightingState light = tuning.Morning;</code></example>
        public LightingState Morning { get; }

        /// <summary>The golden hour.</summary>
        /// <example><code>LightingState light = tuning.Afternoon;</code></example>
        public LightingState Afternoon { get; }

        /// <summary>Moonlight outside and the lamp in the shop.</summary>
        /// <example><code>LightingState light = tuning.Night;</code></example>
        public LightingState Night { get; }

        /// <summary>The bright light of the decorate mode, the same at every hour.</summary>
        /// <example><code>LightingState light = tuning.Display;</code></example>
        public LightingState Display { get; }

        /// <summary>Colour of the lamp and of lit windows.</summary>
        /// <example><code>Vector3 amber = tuning.LampColour;</code></example>
        public Vector3 LampColour { get; }

        /// <summary>How bright the lamp is in a full night.</summary>
        /// <example><code>float bright = tuning.LampIntensity * state.Lamp;</code></example>
        public float LampIntensity { get; }

        /// <summary>How far the lamp shines. Metres.</summary>
        /// <example><code>float reach = tuning.LampRange;</code></example>
        public float LampRange { get; }

        /// <summary>Returns the set of light of a phase.</summary>
        /// <example><code>LightingState light = tuning.Of(DayPhase.Night);</code></example>
        public LightingState Of(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Afternoon: return Afternoon;
                case DayPhase.Night: return Night;
                default: return Morning;
            }
        }

        /// <summary>Adds one problem to <paramref name="problems"/> for each number outside its range.</summary>
        /// <example><code>LightingTuning.Check(tuning, "Lighting", problems);</code></example>
        public static void Check(LightingTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            Check(check, "morning", tuning.Morning, 0f);
            Check(check, "afternoon", tuning.Afternoon, 0f);
            Check(check, "night", tuning.Night, 1f);
            Check(check, "display", tuning.Display, 0f);
            check.Number("lamp intensity", tuning.LampIntensity, 0f, 8f, 0.5f, 5f);
            check.Number("lamp range", tuning.LampRange, 1f, 30f, 4f, 15f);
            check.Number(
                "turn of the sun in a day",
                Math.Max(Turn(tuning.Morning, tuning.Afternoon), Math.Max(
                    Turn(tuning.Afternoon, tuning.Night), Turn(tuning.Night, tuning.Morning))),
                0f, 90f, 0f, MaxSunTurn);
        }

        private static void Check(RangeCheck check, string name, LightingState light, float lamp)
        {
            check.Number(name + " sun intensity", light.SunIntensity, 0f, 4f, 0.1f, 2.5f);
            check.Number(name + " sun pitch", light.SunPitch, 10f, 90f, 35f, 75f);
            check.Number(name + " shadow", light.Shadow, 0f, 1f, 0.1f, 0.8f);
            check.Number(name + " lamp", light.Lamp, 0f, 1f, lamp, lamp);

            // The moon paints nothing on the floor.
            check.Number(name + " painted light", light.Painted, 0f, 1f, 0f, lamp > 0f ? 0f : 1f);
        }

        // Degrees between the directions of two suns.
        private static float Turn(LightingState a, LightingState b)
        {
            float dot = Vector3.Dot(Direction(a), Direction(b));
            return MathF.Acos(Math.Clamp(dot, -1f, 1f)) * 180f / MathF.PI;
        }

        private static Vector3 Direction(LightingState light)
        {
            float pitch = light.SunPitch * MathF.PI / 180f;
            float yaw = light.SunYaw * MathF.PI / 180f;
            return new Vector3(
                MathF.Sin(yaw) * MathF.Cos(pitch), -MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));
        }
    }
}
