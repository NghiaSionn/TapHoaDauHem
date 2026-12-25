using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Numbers of the daily photo. Immutable. Rules: design/gdd/shop-photo.md, Tuning Knobs. A system may only use numbers
    /// that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>int most = tuning.Value.Keep;</code></example>
    public sealed class PhotoTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public PhotoTuning(int keep, int quality, float pitch, float thumbTime)
        {
            Keep = keep;
            Quality = quality;
            Pitch = pitch;
            ThumbTime = thumbTime;
        }

        /// <summary>Photos the game keeps.</summary>
        public int Keep { get; }

        /// <summary>Quality of the JPG, 1 to 100.</summary>
        public int Quality { get; }

        /// <summary>How far the photo camera looks down, in degrees.</summary>
        public float Pitch { get; }

        /// <summary>Real seconds that the small photo stays in the corner.</summary>
        public float ThumbTime { get; }

        /// <summary>Adds an error for a number that breaks a rule, and a warning for one outside the safe range.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>PhotoTuning.Check(Read(), name, problems);</code></example>
        public static void Check(PhotoTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("keep", tuning.Keep, 1f, 100f, 3f, 30f);
            check.Number("quality", tuning.Quality, 1f, 100f, 70f, 95f);
            check.Number("pitch", tuning.Pitch, 35f, 80f, 40f, 64f);
            check.Number("thumb time", tuning.ThumbTime, 0.5f, 60f, 3f, 10f);
        }
    }
}
