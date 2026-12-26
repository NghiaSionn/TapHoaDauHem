using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine.InputSystem;

namespace TapHoa.Game.App
{
    /// <summary>
    /// The Back key of Android, which the Input System reports as Escape. It goes back in the settings, or
    /// else closes the photos, or else the card of the gift machine, or else leaves the decorate mode, or else closes the
    /// computer panel, or else does nothing. Rules: ADR-0006, section 10. Main thread only.
    /// </summary>
    /// <example><code>
    /// _backKey = new BackKey(settingsScreen, photoViewer, giftScreen, book, decorateMode, computerPanel, this);
    /// _backKey.Dispose(); // in OnDestroy
    /// </code></example>
    internal sealed class BackKey : IDisposable
    {
        private readonly InputAction _action;

        /// <summary>Starts listening.</summary>
        public BackKey(
            SettingsScreen settings, PhotoViewer photos, GiftScreen gifts, ShopBook book, LedgerScreen ledger,
            IDecorateMode decorateMode, IComputerPanel panel, ICommandRunner commands)
        {
            Action goBack = () =>
            {
                if (settings.IsOpen) settings.GoBack();
                else if (photos.IsOpen) photos.Close();
                else if (gifts.IsOpen) gifts.Close();
                else if (book.IsOpen) book.Close();
                else if (ledger.IsOpen) ledger.Close();
                else if (decorateMode.IsActive) decorateMode.Exit();
                else if (panel.IsOpen) panel.Close();
            };

            // An action also hears a keyboard that Android adds later.
            _action = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            _action.performed += context => commands.Run(goBack);
            _action.Enable();
        }

        /// <summary>Stops listening.</summary>
        public void Dispose() => _action.Dispose();
    }
}
