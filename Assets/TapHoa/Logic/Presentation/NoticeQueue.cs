using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>The short lines that the HUD can show. The words are in the texts of the game.</summary>
    public enum NoticeId : byte
    {
        /// <summary>No save file could be read, and a new shop has opened.</summary>
        SaveBroken,

        /// <summary>The save file is from a newer game, and a new shop has opened.</summary>
        SaveFromNewerVersion,

        /// <summary>The shop is bigger now.</summary>
        ShopGrew,

        /// <summary>The shop is bigger now, and some decor went to the tray.</summary>
        ShopGrewStowed,

        /// <summary>Goods were sold while the game was closed.</summary>
        SoldWhileAway,

        /// <summary>The level lets the player open more packs.</summary>
        NewGoods,

        /// <summary>The first helper has come.</summary>
        HelperCame,

        /// <summary>From now on people knock.</summary>
        SomebodyKnocks,

        /// <summary>There was an old packaging in a box.</summary>
        OldBox,

        /// <summary>The last level was full once more.</summary>
        TicketEarned,

        /// <summary>From now on somebody may fill the shelves.</summary>
        ShelvesWork,

        /// <summary>From now on somebody may order goods.</summary>
        OrdersWork,

        /// <summary>Guests drop litter from now on.</summary>
        LitterBegins,

        /// <summary>From now on somebody may sweep the floor.</summary>
        CleanerWorks,

        /// <summary>A thief is in the shop.</summary>
        ThiefCame,

        /// <summary>The thief is caught.</summary>
        ThiefCaught,

        /// <summary>The thief is gone with goods.</summary>
        ThiefEscaped,

        /// <summary>A helper got faster.</summary>
        HelperGotBetter,

        /// <summary>Goods got a cup.</summary>
        CupWon,

        /// <summary>A day of Tết, with a red envelope.</summary>
        TetCame,

        /// <summary>A day of the full moon festival, with a gift.</summary>
        MidAutumnCame,

        /// <summary>The whole alley wants one good.</summary>
        CrazeBegan,
    }

    /// <summary>
    /// Shows one short line after the other. A line that was covered comes back for its full time. Rules:
    /// design/gdd/camera-hud.md, H5; ADR-0012, section 4. Main thread only.
    /// </summary>
    /// <example><code>
    /// notices.Show(NoticeId.SaveBroken);
    /// notices.Tick(isHudUp &amp;&amp; panel.State == PanelState.Closed, realTime.RealTime);
    /// </code></example>
    public sealed class NoticeQueue
    {
        private readonly List<NoticeId> _all = new List<NoticeId>(4);
        private readonly ITuned<HudTuning> _tuning;

        private bool _isShown;
        private double _shownAt;

        /// <summary>Creates an empty queue.</summary>
        public NoticeQueue(ITuned<HudTuning> tuning) => _tuning = tuning;

        /// <summary>A line has appeared, for the first time or again.</summary>
        public event Action Shown;

        /// <summary>Adds a line. Does nothing when the same line is shown or waits already.</summary>
        public void Show(NoticeId id)
        {
            if (!_all.Contains(id)) _all.Add(id);
        }

        /// <summary>
        /// Puts a line before all others, for news that cannot wait. The line that it covers comes back later for its
        /// full time.
        /// </summary>
        /// <param name="id">The line.</param>
        /// <param name="insteadOf">An older line that is not true any more. It leaves the queue.</param>
        /// <example><code>notices.ShowNow(NoticeId.ThiefCaught, NoticeId.ThiefCame);</code></example>
        public void ShowNow(NoticeId id, NoticeId? insteadOf = null)
        {
            if (_isShown && _all[0] == id) return;

            _isShown = false;
            _all.Remove(id);
            if (insteadOf.HasValue) _all.Remove(insteadOf.Value);
            _all.Insert(0, id);
        }

        /// <summary>Takes the line away that is on the screen. The next one comes with the next Tick.</summary>
        public void Dismiss()
        {
            if (!_isShown) return;

            _isShown = false;
            _all.RemoveAt(0);
        }

        /// <summary>Moves the queue on. Call it once per frame.</summary>
        /// <param name="canShow">False while the game loads or the computer panel covers the place.</param>
        /// <param name="realTime">The real time.</param>
        public void Tick(bool canShow, double realTime)
        {
            if (_isShown && realTime - _shownAt >= _tuning.Value.NoticeTime) Dismiss();
            if (!canShow)
            {
                _isShown = false;
                return;
            }

            if (_isShown || _all.Count == 0) return;

            _isShown = true;
            _shownAt = realTime;
            Shown?.Invoke();
        }

        /// <summary>Returns the line on the screen and when it appeared, in real time.</summary>
        public bool TryGetCurrent(out NoticeId id, out double shownAt)
        {
            id = _isShown ? _all[0] : default;
            shownAt = _shownAt;
            return _isShown;
        }
    }
}
