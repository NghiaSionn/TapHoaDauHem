using System.Collections.Generic;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Who has a place at the counter and who waits for one. A place is the position in the list, so the queue never has
    /// a gap. Rules: design/gdd/customers.md, core rules 6 and 7.
    /// </summary>
    internal sealed class CustomerQueue
    {
        private readonly List<Customer> _places = new List<Customer>(10);

        // By the time they had everything they wanted.
        private readonly List<Customer> _strolling = new List<Customer>(10);
        private readonly int _size;

        public CustomerQueue(int size) => _size = size;

        public int Count => _places.Count;

        public Customer First => _places.Count > 0 ? _places[0] : null;

        public Customer this[int place] => _places[place];

        public int PlaceOf(Customer customer) => _places.IndexOf(customer);

        /// <summary>Takes the first free place, or a turn on the waiting list.</summary>
        /// <returns>Whether there was a place.</returns>
        public bool Join(Customer customer)
        {
            bool hasPlace = _places.Count < _size;
            (hasPlace ? _places : _strolling).Add(customer);
            return hasPlace;
        }

        /// <summary>The first one leaves. The one who strolls the longest gets the place that is free at the end.</summary>
        public void RemoveFirst()
        {
            _places.RemoveAt(0);
            if (_strolling.Count == 0 || _places.Count >= _size) return;

            _places.Add(_strolling[0]);
            _strolling.RemoveAt(0);
        }
    }
}
