using System;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Says in one short line what a new level brought. Nothing stops the game for it. Rules: design/gdd/shop-level.md.
    /// Main thread only.
    /// </summary>
    /// <example><code>var news = new LevelNews(level, helpers, oldPackaging, catalog, tuning, notices);</code></example>
    public sealed class LevelNews
    {
        /// <summary>Listens for as long as the shop is there.</summary>
        public LevelNews(
            ShopLevel level, IHelpers helpers, IOldPackaging old, IItemCatalog catalog, ITuned<LevelTuning> tuning,
            NoticeQueue notices)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (helpers == null) throw new ArgumentNullException(nameof(helpers));
            if (old == null) throw new ArgumentNullException(nameof(old));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (notices == null) throw new ArgumentNullException(nameof(notices));

            level.LevelUp += reached =>
            {
                if (HasPacksAt(catalog, reached)) notices.Show(NoticeId.NewGoods);
                if (reached == tuning.Value.KnockLevel) notices.Show(NoticeId.SomebodyKnocks);
                if (reached == tuning.Value.LitterLevel) notices.Show(NoticeId.LitterBegins);
                if (reached == tuning.Value.ShelvesLevel) notices.Show(NoticeId.ShelvesWork);
                if (reached == tuning.Value.OrdersLevel) notices.Show(NoticeId.OrdersWork);
                if (reached == tuning.Value.CleanerLevel) notices.Show(NoticeId.CleanerWorks);
            };
            level.TicketEarned += () => notices.Show(NoticeId.TicketEarned);
            old.BoxOpened += _ => notices.Show(NoticeId.OldBox);

            // The others come in the book, where the player sees them.
            helpers.Met += person =>
            {
                if (person == helpers.All[0]) notices.Show(NoticeId.HelperCame);
            };
            helpers.GotBetter += _ => notices.Show(NoticeId.HelperGotBetter);
        }

        private static bool HasPacksAt(IItemCatalog catalog, int level)
        {
            foreach (PackDef pack in catalog.Packs)
            {
                if (pack.Level == level && pack.HasItemOnSale) return true;
            }

            return false;
        }
    }
}
