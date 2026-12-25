using System;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>What the settings screen shows.</summary>
    public enum SettingsPage : byte
    {
        /// <summary>Nothing.</summary>
        Closed,

        /// <summary>The settings.</summary>
        Settings,

        /// <summary>The question whether to start over.</summary>
        AskStartOver,

        /// <summary>The screen is being covered, then the shop starts over.</summary>
        Leaving,
    }

    /// <summary>
    /// The settings screen over the computer panel. The clock stands still while it is there. Rules:
    /// design/gdd/settings.md, rules 1, 2 and 6. Main thread only.
    /// </summary>
    /// <example><code>
    /// screen.Open();
    /// screen.AskStartOver();
    /// screen.GoBack(); // to the settings, and again: closed
    /// </code></example>
    public sealed class SettingsScreen : IOverlayScreen
    {
        private readonly IComputerPanel _panel;
        private readonly IGamePause _pause;
        private readonly IRealTime _time;
        private readonly ITuned<TierTuning> _tuning;
        private double _leftAt;
        private bool _isCovered;

        /// <summary>Starts closed.</summary>
        /// <param name="tuning">Gives the time in which the screen is covered.</param>
        public SettingsScreen(IComputerPanel panel, IGamePause pause, IRealTime time, ITuned<TierTuning> tuning)
        {
            _panel = panel ?? throw new ArgumentNullException(nameof(panel));
            _pause = pause ?? throw new ArgumentNullException(nameof(pause));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <summary>What is on the screen.</summary>
        public SettingsPage Page { get; private set; }

        /// <inheritdoc/>
        public bool IsOpen => Page != SettingsPage.Closed;

        /// <summary>How much of the screen is covered, 0 to 1.</summary>
        public float CoverAmount => Page != SettingsPage.Leaving
            ? 0f
            : Math.Clamp((float)(_time.RealTime - _leftAt) / _tuning.Value.CoverTime, 0f, 1f);

        /// <inheritdoc/>
        public event Action OpenChanged;

        /// <summary>Another page is on the screen.</summary>
        public event Action PageChanged;

        /// <summary>The screen is covered, and the shop can start over. Raised once.</summary>
        public event Action Covered;

        /// <summary>Opens the settings. Does nothing without the computer panel behind them.</summary>
        public void Open()
        {
            if (IsOpen || _panel.State != PanelState.Open) return;

            _pause.AddPause(PauseReason.Settings);
            Turn(SettingsPage.Settings);
        }

        /// <summary>Closes the settings, also from the question.</summary>
        public void Close()
        {
            if (!IsOpen || Page == SettingsPage.Leaving) return;

            _pause.RemovePause(PauseReason.Settings);
            Turn(SettingsPage.Closed);
        }

        /// <summary>From the question to the settings, from the settings to the panel.</summary>
        public void GoBack()
        {
            if (Page == SettingsPage.AskStartOver) Turn(SettingsPage.Settings);
            else Close();
        }

        /// <summary>Asks whether the player really wants to lose the shop.</summary>
        public void AskStartOver()
        {
            if (Page == SettingsPage.Settings) Turn(SettingsPage.AskStartOver);
        }

        /// <summary>The player said yes. Covers the screen and then raises <see cref="Covered"/>.</summary>
        public void StartOver()
        {
            if (Page != SettingsPage.AskStartOver) return;

            _leftAt = _time.RealTime;
            _isCovered = false;
            Turn(SettingsPage.Leaving);
        }

        /// <summary>The save file could not be put away, so the old shop stays.</summary>
        public void StayHere()
        {
            if (Page == SettingsPage.Leaving) Turn(SettingsPage.Settings);
        }

        /// <summary>Call it once per frame.</summary>
        public void Tick()
        {
            if (Page != SettingsPage.Leaving || _isCovered || CoverAmount < 1f) return;

            _isCovered = true;
            Covered?.Invoke();
        }

        private void Turn(SettingsPage page)
        {
            bool wasOpen = IsOpen;
            Page = page;
            PageChanged?.Invoke();
            if (wasOpen != IsOpen) OpenChanged?.Invoke();
        }
    }
}
