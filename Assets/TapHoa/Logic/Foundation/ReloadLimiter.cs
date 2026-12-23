using System;
using System.Collections.Generic;
using System.Globalization;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Lets the game reload itself after a fault at most twice in five minutes, so a fault that comes back each
    /// time cannot loop. Rules: design/gdd/save-load.md, core rule 15; ADR-0004, section 7. Main thread only.
    /// </summary>
    /// <example><code>if (limiter.TryBegin()) ReloadScene(); else ShowFault();</code></example>
    public sealed class ReloadLimiter
    {
        private const int MaxReloads = 2;
        private const char Separator = ';';
        private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

        private readonly IReloadTimes _times;
        private readonly IWallClock _wallClock;

        /// <summary>Reads nothing yet.</summary>
        public ReloadLimiter(IReloadTimes times, IWallClock wallClock)
        {
            _times = times ?? throw new ArgumentNullException(nameof(times));
            _wallClock = wallClock ?? throw new ArgumentNullException(nameof(wallClock));
        }

        /// <summary>
        /// Stores the time of a reload that starts now. Returns false when there were too many already, or when
        /// the time could not be stored: the next one could then not be counted.
        /// </summary>
        /// <example><code>bool mayReload = limiter.TryBegin();</code></example>
        public bool TryBegin()
        {
            DateTime now = _wallClock.UtcNow;
            List<string> recent = ReadRecent(now);
            if (recent.Count >= MaxReloads)
            {
                return false;
            }

            recent.Add(now.Ticks.ToString(CultureInfo.InvariantCulture));
            return _times.TryWrite(string.Join(Separator.ToString(), recent));
        }

        // Skips a time in the future: the device's clock was set back, and the time would count for too long.
        private List<string> ReadRecent(DateTime now)
        {
            var recent = new List<string>();
            foreach (string text in _times.Read().Split(Separator))
            {
                if (long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long ticks)
                    && ticks <= now.Ticks
                    && now.Ticks - ticks < Window.Ticks)
                {
                    recent.Add(text);
                }
            }

            return recent;
        }
    }
}
