using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The <see cref="IGameClock"/> of the game and its part of the save file. Rules:
    /// design/gdd/day-night-clock.md; ADR-0002. Main thread only.
    /// Allocates nothing after construction, except when it logs, saves or loads.
    /// </summary>
    /// <example><code>
    /// var clock = new GameClock(tuning, json, log);
    /// clock.SetNewGame();
    /// clock.AnnounceLoaded();
    /// clock.Tick(0.033f); // GameTime is 0.033
    /// </code></example>
    public sealed class GameClock : IGameClock, IGamePause, IClockLifecycle, ISaveSection
    {
        private const int SaveVersion = 1;
        private const int FirstDay = 1;

        // More than any step can pass with valid numbers: three phases and one new day.
        private const int EventCapacity = 8;

        private readonly ITuned<ClockTuning> _tuning;
        private readonly IJson _json;
        private readonly ILog _log;

        // What the current step passed, in the order of time. Raised once the state is final.
        private readonly List<PassedMark> _passed = new List<PassedMark>(EventCapacity);

        private PauseReason _pauseReasons;
        private bool _isAnnounced;
        private bool _isNewDayWaiting;

        /// <summary>Makes a clock at the start of day 1.</summary>
        /// <param name="tuning">Gives the length of the day and the limits. Read at each use.</param>
        /// <param name="json">Writes and reads the save data.</param>
        /// <param name="log">Where a pause mistake and repaired save data are reported.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        /// <example><code>var clock = new GameClock(tuning, json, log);</code></example>
        public GameClock(ITuned<ClockTuning> tuning, IJson json, ILog log)
        {
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            SetNewGame();
        }

        /// <inheritdoc/>
        public double GameTime { get; private set; }

        /// <inheritdoc/>
        public float GameDelta { get; private set; }

        /// <inheritdoc/>
        public float TimeScale => _tuning.Value.TimeScale;

        /// <inheritdoc/>
        public DayPhase Phase { get; private set; }

        /// <inheritdoc/>
        public float PhaseBlend { get; private set; }

        /// <summary>Second of the day, from 0 to just under the length of the day. For saving and tests.</summary>
        /// <example><code>double second = clock.TimeOfDay; // 0 to 239.99 in the MVP</code></example>
        public double TimeOfDay { get; private set; }

        /// <summary>The number of the day, from 1. The player never sees it. For saving and tests.</summary>
        /// <example><code>int day = clock.DayCount; // 1 in a new game</code></example>
        public int DayCount { get; private set; }

        /// <inheritdoc/>
        public bool IsPaused => _pauseReasons != PauseReason.None;

        /// <inheritdoc/>
        public string Key => "clock";

        /// <inheritdoc/>
        public int LoadOrder => 20;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => false;

        /// <inheritdoc/>
        public event Action<PhaseChange> PhaseChanged;

        /// <inheritdoc/>
        public event Action DayStarted;

        /// <inheritdoc/>
        public event Action PauseChanged;

        /// <inheritdoc/>
        public bool HasPause(PauseReason reason) => (_pauseReasons & reason) != 0;

        /// <inheritdoc/>
        public void AddPause(PauseReason reason)
        {
            if ((_pauseReasons | reason) == _pauseReasons)
            {
                return;
            }

            _pauseReasons |= reason;
            GameDelta = 0f;
            PauseChanged?.Invoke();
        }

        /// <inheritdoc/>
        public void RemovePause(PauseReason reason)
        {
            if (!HasPause(reason))
            {
                _log.Warning($"GameClock: cannot remove the pause reason {reason}, it is not there");
                return;
            }

            _pauseReasons &= ~reason;
            PauseChanged?.Invoke();
        }

        /// <inheritdoc/>
        public void Tick(float rawDelta)
        {
            if (IsPaused)
            {
                GameDelta = 0f;
                return;
            }

            ClockTuning tuning = _tuning.Value;
            GameDelta = Math.Min(Math.Max(rawDelta, 0f), tuning.MaxDelta) * tuning.TimeScale;
            GameTime += GameDelta;
            MoveDay(GameDelta, tuning);
            RaisePassed();
        }

        /// <inheritdoc/>
        public void ApplyAbsence(DateTime awaySinceUtc, DateTime nowUtc)
        {
            // A device clock that was set back gives a negative time, which is below the limit too.
            if ((nowUtc - awaySinceUtc).TotalMinutes < _tuning.Value.AwayResetMinutes)
            {
                return;
            }

            SetDay(0, DayCount + 1);

            // After SetDay, which clears it.
            _isNewDayWaiting = true;
            if (_isAnnounced)
            {
                RaiseInstant();
            }
        }

        /// <inheritdoc/>
        public void AnnounceLoaded()
        {
            _isAnnounced = true;
            RaiseInstant();
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new SaveData
        {
            v = SaveVersion, game_time = GameTime, time_of_day = TimeOfDay, day_count = DayCount,
        });

        /// <summary>
        /// Reads the save data. A bad number is repaired with a warning and it still returns true
        /// (design/gdd/day-night-clock.md, Edge Cases). Returns false and changes nothing for bad JSON or an
        /// unknown version. Raises no event and does not use <paramref name="report"/>.
        /// </summary>
        /// <example><code>if (!clock.TryRestore(json, report)) clock.SetDamaged();</code></example>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out SaveData data) || data.v != SaveVersion)
            {
                return false;
            }

            bool isGameTimeGood = data.game_time >= 0 && !double.IsInfinity(data.game_time);
            GameTime = isGameTimeGood ? data.game_time : 0;
            SetDay(WrapDay(data.time_of_day), Math.Max(data.day_count, FirstDay));

            if (!isGameTimeGood || TimeOfDay != data.time_of_day || DayCount != data.day_count)
            {
                _log.Warning(
                    $"GameClock: saved game time {data.game_time}, time of day {data.time_of_day}, day " +
                    $"{data.day_count} repaired to {GameTime}, {TimeOfDay}, {DayCount}");
            }

            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            GameTime = 0;
            SetDay(0, FirstDay);
        }

        /// <inheritdoc/>
        public void SetDamaged() => SetNewGame();

        // Moves the time of day and notes every mark on the way.
        private void MoveDay(float step, ClockTuning tuning)
        {
            double from = TimeOfDay;
            double to = from + step;
            while (to >= tuning.DayLength)
            {
                PassMarks(from, tuning.DayLength, tuning);
                _passed.Add(PassedMark.NewDay);
                DayCount++;
                to -= tuning.DayLength;

                // The new day starts at 0. No phase mark is there.
                from = 0;
            }

            PassMarks(from, to, tuning);
            TimeOfDay = to;

            // Differs from the last mark only when the numbers were edited while playing.
            PassPhase(PhaseAt(to, tuning));
            PhaseBlend = BlendAt(to, tuning);
        }

        private void PassMarks(double from, double to, ClockTuning tuning)
        {
            if (from < tuning.AfternoonStart && to >= tuning.AfternoonStart) PassPhase(DayPhase.Afternoon);
            if (from < tuning.NightStart && to >= tuning.NightStart) PassPhase(DayPhase.Night);
            if (from < tuning.DawnStart && to >= tuning.DawnStart) PassPhase(DayPhase.Morning);
        }

        private void PassPhase(DayPhase phase)
        {
            if (phase != Phase)
            {
                Phase = phase;
                _passed.Add(PassedMark.NewPhase(phase));
            }
        }

        // Puts the day at a time without passing the marks before it. A new day that still waited belonged to the
        // state this one replaces.
        private void SetDay(double timeOfDay, int dayCount)
        {
            ClockTuning tuning = _tuning.Value;
            _isNewDayWaiting = false;
            TimeOfDay = timeOfDay;
            DayCount = dayCount;
            Phase = PhaseAt(timeOfDay, tuning);
            PhaseBlend = BlendAt(timeOfDay, tuning);
        }

        // NaN and infinity become 0. The second remainder is for a tiny negative number, which rounds up to a
        // whole day.
        private double WrapDay(double timeOfDay)
        {
            double dayLength = _tuning.Value.DayLength;

            // The sum below would round a good number.
            if (timeOfDay >= 0 && timeOfDay < dayLength)
            {
                return timeOfDay;
            }

            double wrapped = (timeOfDay % dayLength + dayLength) % dayLength;
            return double.IsNaN(wrapped) ? 0 : wrapped;
        }

        private void RaisePassed()
        {
            foreach (PassedMark mark in _passed)
            {
                if (mark.IsNewDay)
                {
                    DayStarted?.Invoke();
                }
                else
                {
                    PhaseChanged?.Invoke(new PhaseChange(Before(mark.Phase), mark.Phase, instant: false));
                }
            }

            _passed.Clear();
        }

        private void RaiseInstant()
        {
            PhaseChanged?.Invoke(new PhaseChange(Before(Phase), Phase, instant: true));
            if (_isNewDayWaiting)
            {
                _isNewDayWaiting = false;
                DayStarted?.Invoke();
            }
        }

        private static DayPhase PhaseAt(double timeOfDay, ClockTuning tuning)
        {
            if (timeOfDay < tuning.AfternoonStart || timeOfDay >= tuning.DawnStart) return DayPhase.Morning;
            return timeOfDay < tuning.NightStart ? DayPhase.Afternoon : DayPhase.Night;
        }

        private static float BlendAt(double timeOfDay, ClockTuning tuning)
        {
            // The first morning hold has no turn before it: dawn belongs to the end of the day.
            if (timeOfDay < tuning.AfternoonStart) return 1f;

            float start = timeOfDay >= tuning.DawnStart ? tuning.DawnStart
                : timeOfDay >= tuning.NightStart ? tuning.NightStart
                : tuning.AfternoonStart;
            return Math.Min((float)((timeOfDay - start) / tuning.BlendLength), 1f);
        }

        private static DayPhase Before(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Afternoon: return DayPhase.Morning;
                case DayPhase.Night: return DayPhase.Afternoon;
                default: return DayPhase.Night;
            }
        }

        private readonly struct PassedMark
        {
            public readonly bool IsNewDay;
            public readonly DayPhase Phase;

            private PassedMark(bool isNewDay, DayPhase phase)
            {
                IsNewDay = isNewDay;
                Phase = phase;
            }

            public static PassedMark NewDay => new PassedMark(true, default);

            public static PassedMark NewPhase(DayPhase phase) => new PassedMark(false, phase);
        }

        // The field names are the names in the save file. Never change them.
        [Serializable]
        private sealed class SaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;

            // A missing field keeps these values, which are repaired like any bad number.
            public double game_time = double.NaN;

            public double time_of_day = double.NaN;

            public int day_count;
        }
    }
}
