namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The part of the day in which guests want some goods more. Rules: design/gdd/customers.md, busy goods. The
    /// numbers are in the item assets: never change them.
    /// </summary>
    /// <example><code>bool isBusy = good.BusyTime.Is(clock.Phase);</code></example>
    public enum BusyTime : byte
    {
        /// <summary>The same all day.</summary>
        None = 0,

        /// <summary>In the morning.</summary>
        Morning = 1,

        /// <summary>In the afternoon.</summary>
        Afternoon = 2,

        /// <summary>At night.</summary>
        Night = 3,
    }

    /// <summary>Compares a <see cref="BusyTime"/> with the clock.</summary>
    public static class BusyTimes
    {
        /// <summary>True when this is the part of the day that the goods are wanted in.</summary>
        /// <example><code>if (good.BusyTime.Is(DayPhase.Night)) weight = 3f;</code></example>
        public static bool Is(this BusyTime time, DayPhase phase) => phase switch
        {
            DayPhase.Morning => time == BusyTime.Morning,
            DayPhase.Afternoon => time == BusyTime.Afternoon,
            DayPhase.Night => time == BusyTime.Night,
            _ => false,
        };
    }
}
