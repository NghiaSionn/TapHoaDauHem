using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Numbers of the decorate mode. Immutable. Rules: design/gdd/decorate-mode.md, Tuning Knobs. A system may only use
    /// numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float offset = tuning.Value.FingerOffset * screen.PixelsPerDp;</code></example>
    public sealed class DecorateTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public DecorateTuning(
            float fingerOffset, float tapMaxTime, float takeAngle, float minTouch, float slotSize, float trayMargin,
            float uiTime, float flyBackTime, float stowTime, float selectBounce, float ghostLift, float tintAlpha,
            float gridAlpha, float gridDragAlpha)
        {
            FingerOffset = fingerOffset;
            TapMaxTime = tapMaxTime;
            TakeAngle = takeAngle;
            MinTouch = minTouch;
            SlotSize = slotSize;
            TrayMargin = trayMargin;
            UiTime = uiTime;
            FlyBackTime = flyBackTime;
            StowTime = stowTime;
            SelectBounce = selectBounce;
            GhostLift = ghostLift;
            TintAlpha = tintAlpha;
            GridAlpha = gridAlpha;
            GridDragAlpha = gridDragAlpha;
        }

        /// <summary>A dragged piece is this much higher than the finger, in dp.</summary>
        public float FingerOffset { get; }

        /// <summary>A finger that is up within this many seconds taps.</summary>
        public float TapMaxTime { get; }

        /// <summary>A drag on the tray takes a piece when it is at most this many degrees off straight up.</summary>
        public float TakeAngle { get; }

        /// <summary>The smallest width and height of the area that touches a piece, in dp.</summary>
        public float MinTouch { get; }

        /// <summary>Diameter of a slot of the tray, in dp.</summary>
        public float SlotSize { get; }

        /// <summary>Empty space at both ends of the tray, in dp.</summary>
        public float TrayMargin { get; }

        /// <summary>Seconds that the tray and the buttons take to come and go.</summary>
        public float UiTime { get; }

        /// <summary>Seconds that a piece takes back to where it was.</summary>
        public float FlyBackTime { get; }

        /// <summary>Seconds that a piece takes into the tray.</summary>
        public float StowTime { get; }

        /// <summary>A piece grows this much when it is selected. 0.1 is 10%.</summary>
        public float SelectBounce { get; }

        /// <summary>A dragged piece is this many metres above the floor.</summary>
        public float GhostLift { get; }

        /// <summary>Opacity of the green and red cells.</summary>
        public float TintAlpha { get; }

        /// <summary>Opacity of the grid.</summary>
        public float GridAlpha { get; }

        /// <summary>Opacity of the grid during a drag.</summary>
        public float GridDragAlpha { get; }

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of
        /// the GDD.
        /// </summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>DecorateTuning.Check(Read(), name, problems);</code></example>
        public static void Check(DecorateTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("finger offset", tuning.FingerOffset, 0f, 200f, 32f, 80f);
            check.Number("tap max time", tuning.TapMaxTime, 0.05f, 5f, 0.25f, 0.6f);
            check.Number("take angle", tuning.TakeAngle, 0f, 90f, 30f, 60f);
            check.Number("min touch", tuning.MinTouch, 0f, 200f, 48f, 64f);
            check.Number("slot size", tuning.SlotSize, 1f, 200f, 64f, 88f);
            check.Number("tray margin", tuning.TrayMargin, 0f, 100f, 8f, 24f);
            check.Number("UI time", tuning.UiTime, 0f, 5f, 0.15f, 0.4f);
            check.Number("fly back time", tuning.FlyBackTime, 0f, 5f, 0.1f, 0.4f);
            check.Number("stow time", tuning.StowTime, 0f, 5f, 0.2f, 0.5f);
            check.Number("select bounce", tuning.SelectBounce, 0f, 1f, 0.05f, 0.2f);
            check.Number("ghost lift", tuning.GhostLift, 0f, 2f, 0.1f, 0.3f);
            check.Number("tint alpha", tuning.TintAlpha, 0f, 1f, 0.4f, 0.7f);
            check.Number("grid alpha", tuning.GridAlpha, 0f, 1f, 0.2f, 0.7f);
            check.Number("grid drag alpha", tuning.GridDragAlpha, 0f, 1f, 0.2f, 0.7f);
        }
    }
}
