using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// When the game saves, and the limits a development build warns about. Immutable.
    /// Rules: design/gdd/save-load.md, Tuning Knobs.
    /// </summary>
    /// <example><code>float interval = tuning.Value.AutosaveInterval; // 30 in the MVP</code></example>
    public sealed class SaveTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        /// <example><code>
        /// var tuning = new SaveTuning(autosaveInterval: 30f, minSaveGap: 1f, maxFileKilobytes: 20f,
        ///     maxSaveMilliseconds: 50f, maxCaptureMilliseconds: 5f);
        /// </code></example>
        public SaveTuning(
            float autosaveInterval,
            float minSaveGap,
            float maxFileKilobytes,
            float maxSaveMilliseconds,
            float maxCaptureMilliseconds)
        {
            AutosaveInterval = autosaveInterval;
            MinSaveGap = minSaveGap;
            MaxFileKilobytes = maxFileKilobytes;
            MaxSaveMilliseconds = maxSaveMilliseconds;
            MaxCaptureMilliseconds = maxCaptureMilliseconds;
        }

        /// <summary>Real seconds of play between two saves when nothing else asks for one.</summary>
        public float AutosaveInterval { get; }

        /// <summary>Real seconds between the end of one write and the start of the next.</summary>
        public float MinSaveGap { get; }

        /// <summary>A bigger file gets a warning.</summary>
        public float MaxFileKilobytes { get; }

        /// <summary>A longer save, collecting and writing together, gets a warning.</summary>
        public float MaxSaveMilliseconds { get; }

        /// <summary>Taking longer to collect the data gets a warning: the player may see that frame.</summary>
        public float MaxCaptureMilliseconds { get; }

        /// <summary>Adds an error for each number outside its range in the GDD.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>SaveTuning.Check(Read(), name, problems);</code></example>
        public static void Check(SaveTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);

            // GDD, section Tuning Knobs. Change them together with it.
            check.Number("autosave interval", tuning.AutosaveInterval, 15f, 120f);
            check.Number("min save gap", tuning.MinSaveGap, 0.5f, 5f);
            check.Number("max file kilobytes", tuning.MaxFileKilobytes, 10f, 100f);
            check.Number("max save milliseconds", tuning.MaxSaveMilliseconds, 20f, 100f);
            check.Number("max capture milliseconds", tuning.MaxCaptureMilliseconds, 2f, 10f);
        }
    }
}
