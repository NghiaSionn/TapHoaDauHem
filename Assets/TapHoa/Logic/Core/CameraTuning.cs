using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The numbers of the camera. Immutable. Rules: design/gdd/camera-hud.md, Tuning Knobs. Systems may only use
    /// numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float height = tuning.Value.Height;</code></example>
    public sealed class CameraTuning
    {
        // Further apart than this and the shopkeeper is clearly not in the middle of the picture.
        private const float MaxPitchDifference = 5f;

        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        /// <example><code>
        /// var tuning = new CameraTuning(pitch: 50f, height: 6.6f, back: 5.4f, baseFov: 60f, followRate: 5f,
        ///     decorPitch: 64f, decorFitMargin: 0.04f);
        /// </code></example>
        public CameraTuning(
            float pitch, float height, float back, float baseFov, float followRate, float decorPitch,
            float decorFitMargin)
        {
            Pitch = pitch;
            Height = height;
            Back = back;
            BaseFov = baseFov;
            FollowRate = followRate;
            DecorPitch = decorPitch;
            DecorFitMargin = decorFitMargin;
        }

        /// <summary>How far the camera looks down while playing, in degrees.</summary>
        public float Pitch { get; }

        /// <summary>Height above the floor while playing, in metres.</summary>
        public float Height { get; }

        /// <summary>How far the camera stands back from the point it looks at, in metres.</summary>
        public float Back { get; }

        /// <summary>The vertical angle of the picture on a 16:9 screen, in degrees.</summary>
        public float BaseFov { get; }

        /// <summary>How fast the camera catches up, per second. A higher number keeps it closer.</summary>
        public float FollowRate { get; }

        /// <summary>How far the camera looks down while decorating, in degrees.</summary>
        public float DecorPitch { get; }

        /// <summary>Free strip around the map while decorating, as a part of the screen.</summary>
        public float DecorFitMargin { get; }

        /// <summary>
        /// Adds an error for each number that breaks a formula, and a warning for each one outside the safe range of
        /// the GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>CameraTuning.Check(Read(), name, problems);</code></example>
        public static void Check(CameraTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // The safe ranges are those of the GDD. It fixes the decor pitch at 64 and has no range for it: under 50
            // the upper edge of a square screen would look over the horizon and the decor formula breaks.
            check.Number("camera pitch", tuning.Pitch, 30f, 80f, 40f, 60f);
            check.Number("camera height", tuning.Height, 1f, 20f);
            check.Number("camera back", tuning.Back, 0.5f, 20f);
            check.Number("base field of view", tuning.BaseFov, 30f, 65f, 45f, 65f);
            check.Number("follow rate", tuning.FollowRate, 0.5f, 30f, 3f, 10f);
            check.Number("decor pitch", tuning.DecorPitch, 50f, 80f, 60f, 70f);
            check.Number("decor fit margin", tuning.DecorFitMargin, 0f, 0.2f, 0.02f, 0.1f);

            float distance = MathF.Sqrt(tuning.Height * tuning.Height + tuning.Back * tuning.Back);
            check.Number("camera distance", distance, 0f, float.MaxValue, 7f, 10f);

            float pitchToTarget = MathF.Atan2(tuning.Height, tuning.Back) * 180f / MathF.PI;
            if (MathF.Abs(pitchToTarget - tuning.Pitch) > MaxPitchDifference)
            {
                problems.Add(new DataProblem(
                    Severity.Warning, source,
                    "camera pitch, height and back do not fit: the shopkeeper is not in the middle of the picture"));
            }
        }
    }
}
