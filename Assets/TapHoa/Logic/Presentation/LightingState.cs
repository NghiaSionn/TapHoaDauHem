using System.Numerics;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// All the light of the shop at one moment. Colours are red, green and blue from 0 to 1, as in a paint program.
    /// Immutable. Rules: design/gdd/day-night-clock.md, rule 9.
    /// </summary>
    /// <example><code>LightingState noon = tuning.Morning;</code></example>
    public readonly struct LightingState
    {
        /// <summary>Makes one set of light.</summary>
        /// <example><code>var night = new LightingState(moon, 0.35f, 52f, -50f, 0.4f, above, below, sky, 1f, 0f);</code></example>
        public LightingState(
            Vector3 sun, float sunIntensity, float sunPitch, float sunYaw, float shadow, Vector3 ambientAbove,
            Vector3 ambientBelow, Vector3 sky, float lamp, float painted)
        {
            Sun = sun;
            SunIntensity = sunIntensity;
            SunPitch = sunPitch;
            SunYaw = sunYaw;
            Shadow = shadow;
            AmbientAbove = ambientAbove;
            AmbientBelow = ambientBelow;
            Sky = sky;
            Lamp = lamp;
            Painted = painted;
        }

        /// <summary>Colour of the sun, or of the moon.</summary>
        /// <example><code>Vector3 colour = state.Sun;</code></example>
        public Vector3 Sun { get; }

        /// <summary>How bright the sun is. 1 is a plain white light.</summary>
        /// <example><code>float bright = state.SunIntensity;</code></example>
        public float SunIntensity { get; }

        /// <summary>How high the sun stands. Degrees, 90 is straight above.</summary>
        /// <example><code>float height = state.SunPitch;</code></example>
        public float SunPitch { get; }

        /// <summary>Where the sun shines to. Degrees around the vertical, 0 is north.</summary>
        /// <example><code>float turn = state.SunYaw;</code></example>
        public float SunYaw { get; }

        /// <summary>How dark the shadows are, from 0 to 1.</summary>
        /// <example><code>float dark = state.Shadow;</code></example>
        public float Shadow { get; }

        /// <summary>Colour of the light without a direction, on sides that look up.</summary>
        /// <example><code>Vector3 colour = state.AmbientAbove;</code></example>
        public Vector3 AmbientAbove { get; }

        /// <summary>Colour of the light without a direction, on sides that look down.</summary>
        /// <example><code>Vector3 colour = state.AmbientBelow;</code></example>
        public Vector3 AmbientBelow { get; }

        /// <summary>Colour behind everything.</summary>
        /// <example><code>Vector3 colour = state.Sky;</code></example>
        public Vector3 Sky { get; }

        /// <summary>How bright the lamp of the shop and the lit windows are. 0 is off, 1 is the full night.</summary>
        /// <example><code>bool isLit = state.Lamp &gt; 0f;</code></example>
        public float Lamp { get; }

        /// <summary>How clear the painted sun on the floor and the painted shadows of the wires are, from 0 to 1.</summary>
        /// <example><code>bool isSeen = state.Painted &gt; 0f;</code></example>
        public float Painted { get; }
    }
}
