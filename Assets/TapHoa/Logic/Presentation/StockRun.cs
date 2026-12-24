using TapHoa.Logic.Foundation;
using TapHoa.Logic.Feature;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Counts the units that fly to a shelf without a break, so each sounds one step higher. Rules:
    /// design/gdd/asmr-audio.md, rule 7 and stock_pitch.
    /// </summary>
    /// <example><code>int step = run.NextStep(clock.GameTime);</code></example>
    public sealed class StockRun
    {
        private readonly ITuned<AudioTuning> _tuning;
        private double _lastAt = double.NegativeInfinity;
        private int _next;

        /// <summary>Creates the counter at the start of a run.</summary>
        public StockRun(ITuned<AudioTuning> tuning) => _tuning = tuning;

        /// <summary>The step of the scale for a unit that flies now. The last step stays until the run ends.</summary>
        public int NextStep(double gameTime)
        {
            if (gameTime - _lastAt > _tuning.Value.RunGap) _next = 0;
            _lastAt = gameTime;
            int step = _next;
            if (_next < PentatonicPitch.StepCount - 1) _next++;
            return step;
        }
    }
}
