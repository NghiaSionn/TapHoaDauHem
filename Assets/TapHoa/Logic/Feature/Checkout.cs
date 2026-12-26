using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Scans the units of the customer at the counter one by one while the shopkeeper stands there, then takes the money.
    /// Progress waits when the shopkeeper leaves, and it is not saved. A helper goes on with it, slower and only after a
    /// while. Rules: design/gdd/checkout.md, design/gdd/helpers.md, ADR-0009, sections 5 and 6. Main thread only.
    /// </summary>
    /// <example><code>
    /// checkout.Tick(); // once per frame, after Customers
    /// </code></example>
    public sealed class Checkout : ICheckout
    {
        private const int Nobody = 0;

        private readonly ICustomerQueue _queue;
        private readonly IShelves _shelves;
        private readonly IInteractionRings _rings;
        private readonly string _counterSpotId;
        private readonly IItemCatalog _catalog;
        private readonly IWallet _wallet;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly ITuned<CheckoutTuning> _tuning;
        private readonly ILog _log;
        private readonly ShopCharm _charm;
        private readonly IShelfKinds _kinds;

        // The prices of one customer, for the time of one payment.
        private readonly List<int> _prices = new List<int>(8);

        // The progress belongs to this customer. The time counts from the last scan.
        private int _customerId = Nobody;
        private int _scanned;
        private double _elapsed;

        // How long the shopkeeper has let this customer wait. The helper begins after a while.
        private double _waited;

        private int _streak;
        private double _lastPaidAt;
        private ITillHelper _helper;

        /// <summary>Creates the system. It does nothing until the save file is loaded.</summary>
        /// <param name="counterSpotId">The ring at the counter, or null in a scene without one.</param>
        public Checkout(
            ICustomerQueue queue, IShelves shelves, IInteractionRings rings, string counterSpotId, IItemCatalog catalog,
            IWallet wallet, IGameClock clock, ISaveService saves, ITuned<CheckoutTuning> tuning, ILog log,
            ShopCharm charm = null, IShelfKinds kinds = null)
        {
            _queue = queue ?? throw new ArgumentNullException(nameof(queue));
            _shelves = shelves ?? throw new ArgumentNullException(nameof(shelves));
            _rings = rings ?? throw new ArgumentNullException(nameof(rings));
            _counterSpotId = counterSpotId;
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _charm = charm;
            _kinds = kinds;
        }

        /// <inheritdoc/>
        public event Action<ItemScannedInfo> ItemScanned;

        /// <inheritdoc/>
        public event Action<PaidInfo> Paid;

        /// <inheritdoc/>
        public bool IsServing { get; private set; }

        /// <inheritdoc/>
        public bool IsHelperServing { get; private set; }

        /// <summary>
        /// Lets somebody scan while the shopkeeper is away. The people come after the checkout, for they are paid with the
        /// money that it takes in.
        /// </summary>
        /// <example><code>checkout.LetHelp(helpers);</code></example>
        public void LetHelp(ITillHelper helper) => _helper = helper ?? throw new ArgumentNullException(nameof(helper));

        /// <summary>Runs one frame.</summary>
        public void Tick()
        {
            if (_counterSpotId == null) return;

            bool hasCustomer = _queue.TryGetReady(out ReadyCustomer customer);
            int customerId = hasCustomer ? customer.CustomerId : Nobody;
            bool isSame = customerId == _customerId;
            if (!isSame) Restart(customerId);

            bool wasServing = (IsServing || IsHelperServing) && isSame;
            bool canWork = hasCustomer && _saves.IsLoaded && !_clock.IsPaused;
            IsServing = canWork && _rings.IsActivated(_counterSpotId);
            if (IsServing) _waited = 0;
            else if (canWork && isSame) _waited += _clock.GameDelta;
            IsHelperServing = canWork && !IsServing && _helper != null && _helper.IsStaffed
                && Deadline.IsReached(_waited, _helper.WaitTime);
            if (!IsServing && !IsHelperServing)
            {
                _rings.SetProgress(_counterSpotId, 0f);
                return;
            }

            // In the first frame nothing is counted: the customer has only just come to a stop.
            if (wasServing) _elapsed += _clock.GameDelta * (IsServing ? 1f : _helper.Speed);
            Scan(customer);
            if (!IsDone(customer))
            {
                ShowProgress(Progress(customer.Tickets.Count));
                return;
            }

            // The disc is full for one frame.
            ShowProgress(1f);
            Restart(Nobody);
            IsServing = IsHelperServing = false;
            Pay(customer);
        }

        // A guest who pays without the counter. It is no part of a row of payments and there is no tip.
        internal void PayAtTheSign(int customerId, IReadOnlyList<Ticket> tickets, Vector2 place)
        {
            for (int i = 0; i < tickets.Count; i++)
            {
                _queue.RemoveFromHand(customerId, tickets[i]);

                // The level, the cups and the errands count what is sold here.
                ItemScanned?.Invoke(new ItemScannedInfo(tickets[i].GoodId, i, customerId, isBySign: true));
            }

            int total = Sell(tickets, out int added);
            if (total > 0) Paid?.Invoke(new PaidInfo(total, added, customerId, place, 1, isBySign: true));
        }

        // The disc is under the feet of the shopkeeper: it is not there for the helper.
        private void ShowProgress(float progress) =>
            _rings.SetProgress(_counterSpotId, IsServing ? progress : 0f);

        private bool IsDone(ReadyCustomer customer) =>
            _scanned >= customer.Tickets.Count && Deadline.IsReached(_elapsed, _tuning.Value.CloseTime);

        private void Restart(int customerId)
        {
            _customerId = customerId;
            _scanned = 0;
            _elapsed = 0;
            _waited = 0;
        }

        private void Scan(ReadyCustomer customer)
        {
            while (_scanned < customer.Tickets.Count && Deadline.IsReached(_elapsed, _tuning.Value.ScanTime))
            {
                Ticket ticket = customer.Tickets[_scanned];
                _elapsed -= _tuning.Value.ScanTime;
                _scanned++;
                _queue.RemoveFromHand(customer.CustomerId, ticket);
                ItemScanned?.Invoke(new ItemScannedInfo(ticket.GoodId, _scanned - 1, customer.CustomerId, IsHelperServing));
            }
        }

        private float Progress(int unitCount)
        {
            CheckoutTuning tuning = _tuning.Value;
            double all = unitCount * tuning.ScanTime + tuning.CloseTime;
            return (float)Math.Min(Math.Max((_scanned * tuning.ScanTime + _elapsed) / all, 0), 1);
        }

        private int Sell(IReadOnlyList<Ticket> tickets, out int added)
        {
            _prices.Clear();
            int total = 0;
            for (int i = 0; i < tickets.Count; i++)
            {
                Ticket ticket = tickets[i];
                if (!_shelves.MarkSold(ticket) || !_catalog.TryGetGood(ticket.GoodId, out GoodDef good))
                {
                    _log.Error($"Checkout: unit {ticket.Id} of {ticket.GoodId} could not be sold");
                    continue;
                }

                int price = good.SellPrice + (_kinds?.ExtraPriceOf(good.Id) ?? 0);
                _prices.Add(price);
                total += price;
            }

            added = 0;
            foreach (int unit in _prices) added += _wallet.Add(unit, MoneyReason.Sale);
            return total;
        }

        private void Pay(ReadyCustomer customer)
        {
            int total = Sell(customer.Tickets, out int added);
            if (total > 0)
            {
                double now = _clock.GameTime;
                bool isClose = _streak > 0
                    && Deadline.IsReached(_lastPaidAt + _tuning.Value.StreakWindow, now);
                _streak = isClose ? _streak + 1 : 1;
                _lastPaidAt = now;
                int tip = _charm?.TipFor(total) ?? 0;
                if (tip > 0) tip = _wallet.Add(tip, MoneyReason.Tip);
                Paid?.Invoke(new PaidInfo(total, added, customer.CustomerId, customer.Position, _streak, tip));
            }

            _queue.CompletePayment(customer.CustomerId);
        }
    }
}
