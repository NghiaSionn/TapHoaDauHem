namespace TapHoa.Logic.Foundation
{
    /// <summary>The part of the day, in order. Rules: design/gdd/day-night-clock.md, core rule 4.</summary>
    public enum DayPhase
    {
        /// <summary>From the start of dawn until the light starts to turn to afternoon.</summary>
        Morning,

        /// <summary>From the start of the turn to afternoon until dusk starts.</summary>
        Afternoon,

        /// <summary>From the start of dusk until dawn starts.</summary>
        Night,
    }
}
