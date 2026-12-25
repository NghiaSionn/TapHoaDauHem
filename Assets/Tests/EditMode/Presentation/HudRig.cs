using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>The numbers of the HUD, as in the GDD.</summary>
    /// <example><code>var display = new MoneyDisplay(HudRig.Tuning());</code></example>
    internal static class HudRig
    {
        /// <summary>Returns the numbers of the GDD with some of them changed.</summary>
        public static FakeTuned<HudTuning> Tuning(float standTime = 0.3f, float flyTime = 0.5f, float plusGap = 0.1f) =>
            new FakeTuned<HudTuning>(new HudTuning(
                0.4f, standTime, flyTime, plusGap, 0.2f, 0.12f, 0.05f, 0.2f, 0.2f, 6f, 0.7f, 1.3f));
    }
}
