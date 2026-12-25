using System;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>Who rides past the shop.</summary>
    public enum PasserKind
    {
        /// <summary>Nobody: the road is empty.</summary>
        None = 0,

        /// <summary>A bicycle full of flowers. Never at night.</summary>
        Flowers = 1,

        /// <summary>A motorbike with crates of lemonade.</summary>
        Crates = 2,

        /// <summary>A cyclo with a hen in it.</summary>
        Cyclo = 3,
    }

    /// <summary>
    /// Sends one rider after the other over the road in front of the shop. Only to look at: nothing depends on it and
    /// nothing is saved. It counts game time, so a rider stands still while the clock does. Main thread only. Rules:
    /// design/quick-specs/alley-life.md, 1 to 4.
    /// </summary>
    /// <example><code>
    /// traffic.Tick(); // once in each frame, after the clock
    /// if (traffic.Kind != PasserKind.None) Show(traffic.Kind, traffic.Distance);
    /// </code></example>
    public sealed class AlleyTraffic
    {
        private const int KindCount = 3;

        private readonly IGameClock _clock;
        private readonly IRandom _random;
        private readonly ITuned<AlleyTuning> _tuning;
        private readonly ITuned<CustomerTuning> _customers;
        private readonly float _roadLength;

        private double _changesAt;
        private double _startedAt;
        private PasserKind _last;

        /// <summary>Creates the road. The first rider comes after a gap, like all others.</summary>
        /// <param name="customers">Has the factor for the night, which customers use too.</param>
        /// <param name="roadLength">Metres between the two ends, which no camera sees.</param>
        public AlleyTraffic(
            IGameClock clock, IRandom random, ITuned<AlleyTuning> tuning, ITuned<CustomerTuning> customers,
            float roadLength)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _customers = customers ?? throw new ArgumentNullException(nameof(customers));
            if (!(roadLength > 0f)) throw new ArgumentOutOfRangeException(nameof(roadLength));

            _roadLength = roadLength;
            _changesAt = _clock.GameTime + NextGap();
        }

        /// <summary>Who is on the road now.</summary>
        public PasserKind Kind { get; private set; }

        /// <summary>True when the rider goes to the right.</summary>
        public bool IsRightward { get; private set; }

        /// <summary>How far the rider came, in metres from the end where it started.</summary>
        public float Distance { get; private set; }

        /// <summary>Moves the rider, or lets the next one come.</summary>
        /// <example><code>traffic.Tick();</code></example>
        public void Tick()
        {
            double now = _clock.GameTime;
            if (now >= _changesAt)
            {
                if (Kind == PasserKind.None) Start(now);
                else End(now);
            }

            if (Kind != PasserKind.None) Distance = (float)(now - _startedAt) * _tuning.Value.SpeedOf(Kind);
        }

        private void Start(double now)
        {
            Kind = Pick();
            _last = Kind;
            IsRightward = _random.Range(0, 2) == 1;
            _startedAt = now;
            _changesAt = now + _roadLength / _tuning.Value.SpeedOf(Kind);
        }

        private void End(double now)
        {
            Kind = PasserKind.None;
            Distance = 0f;
            _changesAt = now + NextGap();
        }

        private float NextGap()
        {
            AlleyTuning tuning = _tuning.Value;
            float gap = tuning.GapMin + (tuning.GapMax - tuning.GapMin) * _random.Next01();
            return gap * (_clock.Phase == DayPhase.Night ? _customers.Value.NightFactor : 1f);
        }

        // Counts who may come, then takes one of them: no second try, so it always ends.
        private PasserKind Pick()
        {
            int choices = 0;
            for (int i = 1; i <= KindCount; i++)
            {
                if (MayCome((PasserKind)i)) choices++;
            }

            int left = _random.Range(0, choices);
            for (int i = 1; i <= KindCount; i++)
            {
                if (MayCome((PasserKind)i) && left-- == 0) return (PasserKind)i;
            }

            return PasserKind.Crates;
        }

        private bool MayCome(PasserKind kind) =>
            kind != _last && (kind != PasserKind.Flowers || _clock.Phase != DayPhase.Night);
    }
}
