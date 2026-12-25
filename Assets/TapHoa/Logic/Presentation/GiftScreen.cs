using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>What the card of the gift machine shows.</summary>
    public enum GiftPage : byte
    {
        /// <summary>There is no card.</summary>
        Closed,

        /// <summary>The machine waits for the button.</summary>
        Ready,

        /// <summary>The machine turns and an egg falls out.</summary>
        Turning,

        /// <summary>The egg is open. A tap goes on.</summary>
        Opened,
    }

    /// <summary>
    /// The card of the gift machine. It opens when the shopkeeper stands in front of the machine and closes when they walk
    /// away. The shop goes on behind it. Rules: design/gdd/gift-machine.md. Main thread only.
    /// </summary>
    /// <example><code>if (screen.Page == GiftPage.Opened) ShowToy(screen.Gift.DecorId);</code></example>
    public sealed class GiftScreen : IOverlayScreen
    {
        private readonly IGiftMachine _machine;
        private readonly IRealTime _time;
        private readonly ITuned<GiftTuning> _tuning;
        private readonly IUiComfort _comfort;

        private double _turnedAt;

        /// <summary>Takes the machine, and the rings that open and close the card.</summary>
        public GiftScreen(
            IGiftMachine machine, IInteractionRings rings, IDecorSession decor, IRealTime time, ITuned<GiftTuning> tuning,
            IUiComfort comfort)
        {
            _machine = machine ?? throw new ArgumentNullException(nameof(machine));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _comfort = comfort ?? throw new ArgumentNullException(nameof(comfort));
            if (rings == null) throw new ArgumentNullException(nameof(rings));
            if (decor == null) throw new ArgumentNullException(nameof(decor));

            rings.Activated += spot =>
            {
                if (spot.Kind == SpotKind.GiftMachine && !IsOpen) Turn(GiftPage.Ready);
            };
            rings.Exited += spot =>
            {
                if (spot.Kind == SpotKind.GiftMachine) Close();
            };
            decor.Entered += Close;
        }

        /// <summary>What the card shows now.</summary>
        public GiftPage Page { get; private set; }

        /// <inheritdoc/>
        public bool IsOpen => Page != GiftPage.Closed;

        /// <summary>What came out last. Only for Turning and Opened.</summary>
        public GiftInfo Gift { get; private set; }

        /// <summary>How far the machine has turned, 0 to 1.</summary>
        public float Progress => Page != GiftPage.Turning
            ? 0f
            : new TimedMotion(_turnedAt, TurnTime).Progress(_time.RealTime);

        /// <summary>When the button could not turn the machine. For the shake of the button. Real time.</summary>
        public double RejectedAt { get; private set; } = double.NegativeInfinity;

        /// <inheritdoc/>
        public event Action OpenChanged;

        /// <summary>Raised after every change of <see cref="Page"/>.</summary>
        public event Action<GiftPage> PageChanged;

        /// <summary>Raised when the button could not turn the machine.</summary>
        public event Action<GiftAnswer> Rejected;

        /// <summary>The player pushed the button.</summary>
        public void Push()
        {
            if (Page != GiftPage.Ready) return;

            GiftAnswer answer = _machine.TryTurn(out GiftInfo gift);
            if (answer != GiftAnswer.Ok)
            {
                RejectedAt = _time.RealTime;
                Rejected?.Invoke(answer);
                return;
            }

            Gift = gift;
            _turnedAt = _time.RealTime;
            Turn(GiftPage.Turning);
        }

        /// <summary>The player tapped the open egg, or wants to skip the turning.</summary>
        public void GoOn()
        {
            if (Page == GiftPage.Turning) Turn(GiftPage.Opened);
            else if (Page == GiftPage.Opened) Turn(GiftPage.Ready);
        }

        /// <summary>Closes the card. A toy that is still in its egg is in the tray already.</summary>
        public void Close()
        {
            if (IsOpen) Turn(GiftPage.Closed);
        }

        /// <summary>Call once per frame.</summary>
        public void Tick()
        {
            if (Page == GiftPage.Turning && Progress >= 1f) Turn(GiftPage.Opened);
        }

        // Without moving pictures there is only a short wait, so the button does not seem broken.
        private float TurnTime => _comfort.IsCalm ? Math.Min(0.3f, _tuning.Value.TurnTime) : _tuning.Value.TurnTime;

        private void Turn(GiftPage page)
        {
            bool wasOpen = IsOpen;
            Page = page;
            PageChanged?.Invoke(page);
            if (wasOpen != IsOpen) OpenChanged?.Invoke();
        }
    }
}
