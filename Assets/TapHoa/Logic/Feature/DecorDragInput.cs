using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The finger of <see cref="FingerCapture"/> together with what lies under it on the decorate screen. Main thread
    /// only.
    /// </summary>
    /// <example><code>
    /// var input = new DecorDragInput(finger, screenLayout, layout);
    /// var mode = new DecorateMode(input, screenLayout, ...);
    /// input.ReadScrollFrom(() => mode.TrayScroll);
    /// </code></example>
    public sealed class DecorDragInput : IDragInput
    {
        private readonly FingerCapture _finger;
        private readonly DecorScreenLayout _screen;
        private readonly IShopLayoutRead _layout;
        private readonly List<TrayGroup> _slots = new List<TrayGroup>();

        private Func<float> _readScroll = () => 0f;

        /// <summary>Creates the input.</summary>
        public DecorDragInput(FingerCapture finger, DecorScreenLayout screen, IShopLayoutRead layout)
        {
            _finger = finger;
            _screen = screen;
            _layout = layout;
        }

        /// <inheritdoc/>
        public int PressCount => _finger.PressCount;

        /// <inheritdoc/>
        public bool IsHeld => _finger.IsHeld;

        /// <inheritdoc/>
        public Vector2 PressPosition => _finger.PressPosition;

        /// <inheritdoc/>
        public DragZone PressZone => _screen.ZoneAt(_finger.PressPosition);

        /// <inheritdoc/>
        public string PressTrayDecorId
        {
            get
            {
                TrayGroups.Build(_layout.Tray, _slots);
                return _screen.SlotAt(_finger.PressPosition, _slots, _readScroll());
            }
        }

        /// <inheritdoc/>
        public Vector2 Position => _finger.Position;

        /// <inheritdoc/>
        public DragZone Zone => _screen.ZoneAt(_finger.Position);

        /// <inheritdoc/>
        public int ReleaseCount => _finger.ReleaseCount;

        /// <inheritdoc/>
        public Vector2 LastReleasePosition => _finger.LastReleasePosition;

        /// <inheritdoc/>
        public DragZone LastReleaseZone => _screen.ZoneAt(_finger.LastReleasePosition);

        /// <inheritdoc/>
        public bool LastReleaseCancelled => _finger.LastReleaseCancelled;

        /// <summary>Says how far the tray is scrolled, in dp. The decorate mode knows it and is created later.</summary>
        public void ReadScrollFrom(Func<float> readScroll) => _readScroll = readScroll;
    }
}
