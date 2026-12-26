using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Where the tray, its slots and the exit button are on this screen. The rules and the picture both ask here, so a
    /// slot is always touched where it is drawn. Rules: design/gdd/decorate-mode.md, core rule 3 and UI Requirements.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// var screenLayout = new DecorScreenLayout(screenMetrics, tuning, sharedTuning);
    /// Vector2 middle = screenLayout.SlotCenter(0, decorateMode.TrayScroll); // pixels
    /// </code></example>
    public sealed class DecorScreenLayout
    {
        /// <summary>Space between two slots, in dp.</summary>
        public const float SlotGap = 12f;

        /// <summary>Width of the exit button, in dp.</summary>
        public const float ExitSize = 64f;

        /// <summary>Space between the exit button and the safe area, in dp.</summary>
        public const float ExitMargin = 20f;

        /// <summary>Width of the place where a piece is sold, in dp.</summary>
        public const float SellSize = 88f;

        private readonly IScreenMetrics _screen;
        private readonly ITuned<DecorateTuning> _tuning;
        private readonly ITuned<SharedTuning> _shared;

        /// <summary>Creates the layout. It reads the screen and the numbers at each call.</summary>
        public DecorScreenLayout(IScreenMetrics screen, ITuned<DecorateTuning> tuning, ITuned<SharedTuning> shared)
        {
            _screen = screen;
            _tuning = tuning;
            _shared = shared;
        }

        /// <summary>The exit button, in pixels.</summary>
        public ScreenRect Exit
        {
            get
            {
                float dp = _screen.PixelsPerDp;
                Vector2 max = _screen.SafeAreaPixels.Max - new Vector2(ExitMargin * dp);
                return new ScreenRect(max - new Vector2(ExitSize * dp), max);
            }
        }

        /// <summary>The paint roller, left of the exit button, in pixels.</summary>
        public ScreenRect Paint
        {
            get
            {
                ScreenRect exit = Exit;
                var way = new Vector2((ExitSize + SlotGap) * _screen.PixelsPerDp, 0f);
                return new ScreenRect(exit.Min - way, exit.Max - way);
            }
        }

        /// <summary>
        /// Where a piece from the tray can be sold, in pixels: at the left, over the tray. Only there during such a drag.
        /// </summary>
        public ScreenRect Sell
        {
            get
            {
                float dp = _screen.PixelsPerDp;
                var min = new Vector2(_screen.SafeAreaPixels.Min.X + ExitMargin * dp, TrayTop + ExitMargin * dp);
                return new ScreenRect(min, min + new Vector2(SellSize * dp));
            }
        }

        /// <summary>The upper edge of the tray, in pixels.</summary>
        public float TrayTop => _screen.SafeBottomPixels + _shared.Value.TrayHeight * _screen.PixelsPerDp;

        /// <summary>Returns the middle of a slot, in pixels.</summary>
        /// <param name="slot">Counted from the left, from 0.</param>
        /// <param name="scroll">How far the row is moved to the left, in dp.</param>
        public Vector2 SlotCenter(int slot, float scroll)
        {
            DecorateTuning tuning = _tuning.Value;
            float x = tuning.TrayMargin + tuning.SlotSize / 2f + slot * (tuning.SlotSize + SlotGap) - scroll;
            return new Vector2(
                _screen.SafeAreaPixels.Min.X + x * _screen.PixelsPerDp,
                _screen.SafeBottomPixels + _shared.Value.TrayHeight / 2f * _screen.PixelsPerDp);
        }

        /// <summary>Returns the farthest that this many slots can be scrolled, in dp. 0 when they all fit.</summary>
        public float MaxScroll(int slots)
        {
            DecorateTuning tuning = _tuning.Value;
            ScreenRect safe = _screen.SafeAreaPixels;
            float width = (safe.Max.X - safe.Min.X) / _screen.PixelsPerDp - 2f * tuning.TrayMargin;
            return Math.Max(slots * (tuning.SlotSize + SlotGap) - SlotGap - width, 0f);
        }

        /// <summary>Returns what is under a point. The tray goes down to the lower edge of the screen.</summary>
        public DragZone ZoneAt(Vector2 pixels)
        {
            if (pixels.Y <= TrayTop) return DragZone.Tray;

            return Exit.Contains(pixels) || Paint.Contains(pixels) ? DragZone.Blocked : DragZone.Floor;
        }

        /// <summary>Returns the item whose slot is under a point, null when there is none.</summary>
        public string SlotAt(Vector2 pixels, List<TrayGroup> slots, float scroll)
        {
            float radius = _tuning.Value.SlotSize / 2f * _screen.PixelsPerDp;
            for (int i = 0; i < slots.Count; i++)
            {
                if (Vector2.DistanceSquared(pixels, SlotCenter(i, scroll)) <= radius * radius) return slots[i].DecorId;
            }

            return null;
        }
    }
}
