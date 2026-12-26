using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Feature
{
    /// <summary>The customers for the eyes and the ears. Rules: design/gdd/customers.md. Main thread only.</summary>
    /// <example><code>customers.HeartShown += heart => PlayPop();</code></example>
    public interface ICustomersRead
    {
        /// <summary>Everyone in the shop and in the alley, the one who came first at the start.</summary>
        IReadOnlyList<CustomerInfo> All { get; }

        /// <summary>A customer goes through the door into the shop. Carries the ID.</summary>
        event Action<int> CustomerEntered;

        /// <summary>A customer found a shelf empty.</summary>
        event Action<ShrugInfo> Shrugged;

        /// <summary>A heart rises over a customer.</summary>
        event Action<HeartInfo> HeartShown;

        /// <summary>A customer has paid, or gives up with empty hands. Once in each visit.</summary>
        event Action<VisitInfo> VisitEnded;

        /// <summary>A customer is gone.</summary>
        event Action<CustomerLeftInfo> CustomerLeft;
    }

    /// <summary>The queue at the counter, for the checkout. Main thread only.</summary>
    /// <example><code>
    /// if (queue.TryGetReady(out ReadyCustomer customer)) Scan(customer.Tickets);
    /// </code></example>
    public interface ICustomerQueue
    {
        /// <summary>Customers with a place in the queue, also those who still walk to it.</summary>
        int WaitingCount { get; }

        /// <summary>Finds the customer who stands still at place 0.</summary>
        /// <returns>False when nobody does.</returns>
        bool TryGetReady(out ReadyCustomer customer);

        /// <summary>
        /// One unit goes from the hands into the paper bag. A unit that is not there is an error in the code: it is
        /// logged and nothing happens.
        /// </summary>
        void RemoveFromHand(int customerId, Ticket ticket);

        /// <summary>
        /// The customer at place 0 has paid. In this call that customer leaves the queue and everyone behind moves up.
        /// Any other ID is an error in the code: it is logged and nothing happens.
        /// </summary>
        void CompletePayment(int customerId);
    }
}
