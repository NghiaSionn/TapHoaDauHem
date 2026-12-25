using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// The numbers of the HUD. The game reads them from HudTuningAsset. Values and safe ranges:
    /// design/gdd/camera-hud.md, Tuning Knobs.
    /// </summary>
    /// <example><code>float time = tuning.Value.CountTime;</code></example>
    public sealed class HudTuning
    {
        /// <summary>Creates a set of numbers. The parameters are in the order of the properties.</summary>
        public HudTuning(
            float countTime, float standTime, float flyTime, float plusGap, float arcLift, float pillBounce,
            float pillShrink, float buttonMoveTime, float revealTime, float noticeTime, float noticeWidth,
            float bigUiFactor)
        {
            CountTime = countTime;
            StandTime = standTime;
            FlyTime = flyTime;
            PlusGap = plusGap;
            ArcLift = arcLift;
            PillBounce = pillBounce;
            PillShrink = pillShrink;
            ButtonMoveTime = buttonMoveTime;
            RevealTime = revealTime;
            NoticeTime = noticeTime;
            NoticeWidth = noticeWidth;
            BigUiFactor = bigUiFactor;
        }

        /// <summary>The money counts up. Seconds.</summary>
        public float CountTime { get; }

        /// <summary>A "+N" stands over the customer. Seconds.</summary>
        public float StandTime { get; }

        /// <summary>A "+N" flies to the money. Seconds.</summary>
        public float FlyTime { get; }

        /// <summary>Shortest time between two "+N". Seconds.</summary>
        public float PlusGap { get; }

        /// <summary>How far the way of a "+N" bends up. 0.2 is 20% of the screen height.</summary>
        public float ArcLift { get; }

        /// <summary>The money pill grows when money arrives. 0.12 is 12%.</summary>
        public float PillBounce { get; }

        /// <summary>The money pill shrinks when money is spent. 0.05 is 5%.</summary>
        public float PillShrink { get; }

        /// <summary>The decorate button moves out of the way of the panel. Seconds.</summary>
        public float ButtonMoveTime { get; }

        /// <summary>The HUD and a notice pop up. Seconds.</summary>
        public float RevealTime { get; }

        /// <summary>A notice stays on the screen. Seconds.</summary>
        public float NoticeTime { get; }

        /// <summary>Widest notice. 0.7 is 70% of the screen.</summary>
        public float NoticeWidth { get; }

        /// <summary>How many times as big the interface is when the player wants it big. design/gdd/settings.md.</summary>
        public float BigUiFactor { get; }

        /// <summary>
        /// Adds an Error for a number the game cannot work with and a Warning for one outside the safe range of the
        /// GDD.
        /// </summary>
        /// <param name="tuning">The numbers to check.</param>
        /// <param name="source">Name of the asset, for the messages.</param>
        /// <param name="problems">Gets the problems.</param>
        /// <example><code>HudTuning.Check(asset.Read(), asset.name, problems);</code></example>
        public static void Check(HudTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("count time", tuning.CountTime, 0f, 5f, 0.2f, 0.8f);
            check.Number("stand time", tuning.StandTime, 0f, 5f, 0.2f, 0.6f);
            check.Number("fly time", tuning.FlyTime, 0f, 5f, 0.3f, 0.8f);
            check.Number("plus gap", tuning.PlusGap, 0f, 5f, 0.05f, 0.3f);
            check.Number("arc lift", tuning.ArcLift, 0f, 1f, 0.1f, 0.3f);
            check.Number("pill bounce", tuning.PillBounce, 0f, 1f, 0.08f, 0.2f);
            check.Number("pill shrink", tuning.PillShrink, 0f, 0.9f, 0.03f, 0.08f);
            check.Number("button move time", tuning.ButtonMoveTime, 0f, 5f, 0.1f, 0.3f);
            check.Number("reveal time", tuning.RevealTime, 0f, 5f, 0.1f, 0.4f);
            check.Number("notice time", tuning.NoticeTime, 0.5f, 60f, 4f, 8f);
            check.Number("notice width", tuning.NoticeWidth, 0.1f, 1f, 0.5f, 0.8f);
            check.Number("big UI factor", tuning.BigUiFactor, 1f, 3f, 1.1f, 1.5f);
        }
    }
}
