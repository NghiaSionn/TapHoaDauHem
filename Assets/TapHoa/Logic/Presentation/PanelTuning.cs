using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Numbers of the computer panel. Immutable. Rules: design/gdd/computer-panel.md, Tuning Knobs. A system may only
    /// use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float width = safeWidth * tuning.Value.WidthShare;</code></example>
    public sealed class PanelTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public PanelTuning(
            float widthShare, float tileWidth, float tileHeight, float buyCooldown, float openTime, float closeTime,
            float flightTime, float shakeTime, float dimmedAlpha, float backAlpha)
        {
            WidthShare = widthShare;
            TileWidth = tileWidth;
            TileHeight = tileHeight;
            BuyCooldown = buyCooldown;
            OpenTime = openTime;
            CloseTime = closeTime;
            FlightTime = flightTime;
            ShakeTime = shakeTime;
            DimmedAlpha = dimmedAlpha;
            BackAlpha = backAlpha;
        }

        /// <summary>Part of the safe area that the panel takes. 0.6 is 60%.</summary>
        public float WidthShare { get; }

        /// <summary>Width of a cell, in dp.</summary>
        public float TileWidth { get; }

        /// <summary>Height of a cell, in dp.</summary>
        public float TileHeight { get; }

        /// <summary>Seconds that a cell of decor ignores touches after it was bought.</summary>
        public float BuyCooldown { get; }

        /// <summary>Seconds to open.</summary>
        public float OpenTime { get; }

        /// <summary>Seconds to close.</summary>
        public float CloseTime { get; }

        /// <summary>Seconds that a bought piece flies to the decorate button.</summary>
        public float FlightTime { get; }

        /// <summary>Seconds that a refused cell shakes.</summary>
        public float ShakeTime { get; }

        /// <summary>Opacity of the picture of a cell that cannot be bought.</summary>
        public float DimmedAlpha { get; }

        /// <summary>Opacity of the dark sheet behind the panel.</summary>
        public float BackAlpha { get; }

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of
        /// the GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>PanelTuning.Check(Read(), name, problems);</code></example>
        public static void Check(PanelTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("width share", tuning.WidthShare, 0.1f, 1f, 0.5f, 0.7f);
            check.Number("tile width", tuning.TileWidth, 48f, 400f, 96f, 140f);
            check.Number("tile height", tuning.TileHeight, 48f, 400f, 96f, 120f);
            check.Number("buy cooldown", tuning.BuyCooldown, 0f, 10f, 0.25f, 0.8f);
            check.Number("open time", tuning.OpenTime, 0f, 5f, 0.1f, 0.3f);
            check.Number("close time", tuning.CloseTime, 0f, 5f, 0.1f, 0.3f);
            check.Number("flight time", tuning.FlightTime, 0f, 5f, 0.3f, 0.7f);
            check.Number("shake time", tuning.ShakeTime, 0f, 5f, 0.15f, 0.4f);
            check.Number("dimmed alpha", tuning.DimmedAlpha, 0f, 1f, 0.35f, 0.6f);
            check.Number("back alpha", tuning.BackAlpha, 0f, 1f, 0.25f, 0.55f);
        }
    }
}
