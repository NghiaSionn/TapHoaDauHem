using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Numbers of the riders on the road. Immutable. Rules: design/quick-specs/alley-life.md. A system may only use
    /// numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float speed = tuning.Value.SpeedOf(PasserKind.Cyclo);</code></example>
    public sealed class AlleyTuning
    {
        private readonly float _flowerSpeed;
        private readonly float _crateSpeed;
        private readonly float _cycloSpeed;

        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public AlleyTuning(float gapMin, float gapMax, float flowerSpeed, float crateSpeed, float cycloSpeed)
        {
            GapMin = gapMin;
            GapMax = gapMax;
            _flowerSpeed = flowerSpeed;
            _crateSpeed = crateSpeed;
            _cycloSpeed = cycloSpeed;
        }

        /// <summary>The shortest empty road between two riders. Seconds of the game.</summary>
        public float GapMin { get; }

        /// <summary>The longest empty road between two riders. Seconds of the game.</summary>
        public float GapMax { get; }

        /// <summary>How fast somebody rides, in metres per second of the game. 0 for nobody.</summary>
        /// <example><code>float metres = tuning.SpeedOf(kind) * clock.GameDelta;</code></example>
        public float SpeedOf(PasserKind kind) => kind switch
        {
            PasserKind.Flowers => _flowerSpeed,
            PasserKind.Crates => _crateSpeed,
            PasserKind.Cyclo => _cycloSpeed,
            _ => 0f,
        };

        /// <summary>Adds an error for a number that breaks a rule, and a warning for one outside the safe range.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>AlleyTuning.Check(Read(), name, problems);</code></example>
        public static void Check(AlleyTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("gap min", tuning.GapMin, 0f, tuning.GapMax, 5f, 30f);
            check.Number("gap max", tuning.GapMax, 0f, 600f, 10f, 60f);
            check.Number("flower speed", tuning._flowerSpeed, 0.1f, 20f, 1.2f, 3f);
            check.Number("crate speed", tuning._crateSpeed, 0.1f, 20f, 2f, 5f);
            check.Number("cyclo speed", tuning._cycloSpeed, 0.1f, 20f, 1f, 2.5f);
        }
    }
}
