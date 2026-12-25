using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Sells decor from the tray to the junk collector, always for less than it cost. Presents cannot be sold. Rules:
    /// design/gdd/decorate-mode.md, rule 17. Main thread only.
    /// </summary>
    /// <example><code>
    /// if (resale.PriceOf("decor_rug") &gt; 0) resale.TrySell("decor_rug", out int amount);
    /// </code></example>
    public sealed class DecorResale
    {
        private readonly IShopLayoutRead _layout;
        private readonly IShopLayoutEdit _edit;
        private readonly IWallet _wallet;
        private readonly ITuned<MoneyTuning> _tuning;

        /// <summary>Takes the tray it sells from and the wallet it pays into.</summary>
        public DecorResale(
            IShopLayoutRead layout, IShopLayoutEdit edit, IWallet wallet, ITuned<MoneyTuning> tuning)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _edit = edit ?? throw new ArgumentNullException(nameof(edit));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <summary>
        /// Returns what the next piece of this kind in the tray brings, in thousands of đồng. 0 when it cannot be sold.
        /// </summary>
        public int PriceOf(string decorId)
        {
            int index = Find(decorId);
            return index < 0 ? 0 : PriceFor(_layout.Tray[index].PricePaid);
        }

        /// <summary>Sells one piece of this kind out of the tray.</summary>
        /// <param name="decorId">The item.</param>
        /// <param name="amount">What it brought.</param>
        public bool TrySell(string decorId, out int amount)
        {
            amount = 0;
            int index = Find(decorId);
            if (index < 0) return false;

            int paid = _layout.Tray[index].PricePaid;
            int price = PriceFor(paid);
            if (price <= 0 || !_edit.RemoveFromTray(index).Ok) return false;

            _wallet.TakeBackDecor(paid, price);
            amount = price;
            return true;
        }

        private int PriceFor(int paid) => (int)MathF.Floor(paid * _tuning.Value.ResellRate);

        private int Find(string decorId)
        {
            IReadOnlyList<TrayItem> tray = _layout.Tray;
            for (int i = 0; i < tray.Count; i++)
            {
                if (tray[i].DecorId == decorId) return i;
            }

            return -1;
        }
    }
}
