using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// When the next guest of one kind comes and who it is: the one who came least, never the same one twice in a row.
    /// Rules: design/gdd/regular-customers.md, core rules 3 and 4. Main thread only.
    /// </summary>
    internal sealed class GuestTurns
    {
        private readonly IReadOnlyList<SpecialGuest> _guests;
        private readonly IRandom _random;
        private readonly Dictionary<string, int> _visits;
        private readonly List<SpecialGuest> _choices;

        /// <param name="guests">The first one comes first in a new shop.</param>
        public GuestTurns(IReadOnlyList<SpecialGuest> guests, IRandom random)
        {
            _guests = guests ?? throw new ArgumentNullException(nameof(guests));
            _visits = new Dictionary<string, int>(guests.Count, StringComparer.Ordinal);
            _choices = new List<SpecialGuest>(guests.Count);
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Customers until the next guest, that one included.</summary>
        public int Wait { get; private set; }

        /// <summary>Who came last. Empty for nobody.</summary>
        public string LastId { get; private set; } = "";

        /// <summary>Whether the next customer can be a guest.</summary>
        public bool IsDue => Wait == 0 && _guests.Count > 0;

        public void CountDown() => Wait = Math.Max(0, Wait - 1);

        public int VisitsOf(string guestId) => _visits.TryGetValue(guestId, out int visits) ? visits : 0;

        /// <summary>Counts a visit and returns its number, from 1.</summary>
        public int AddVisit(string guestId) => _visits[guestId] = VisitsOf(guestId) + 1;

        /// <summary>Chooses who comes now, and when the next one comes.</summary>
        public SpecialGuest Next(int gapMin, int gapMax)
        {
            Wait = _random.Range(gapMin, gapMax + 1);
            SpecialGuest guest = Choose();
            LastId = guest.Id;
            return guest;
        }

        public void Reset(int firstWait)
        {
            _visits.Clear();
            Wait = firstWait;
            LastId = "";
        }

        public VisitData[] Capture()
        {
            var people = new VisitData[_visits.Count];
            int i = 0;
            foreach (KeyValuePair<string, int> pair in _visits) people[i++] = new VisitData { id = pair.Key, visits = pair.Value };
            return people;
        }

        /// <param name="mostWait">A longer one is not possible.</param>
        /// <param name="dropped">Gets each ID that nobody has any more.</param>
        public void Restore(int wait, int mostWait, string lastId, VisitData[] people, Action<string> dropped)
        {
            Reset(Math.Clamp(wait, 0, mostWait));
            if (IsKnown(lastId)) LastId = lastId;
            foreach (VisitData person in people ?? Array.Empty<VisitData>())
            {
                if (!IsKnown(person?.id)) dropped(person?.id);
                else if (!_visits.ContainsKey(person.id)) _visits.Add(person.id, Math.Max(0, person.visits));
            }
        }

        private bool IsKnown(string guestId)
        {
            foreach (SpecialGuest guest in _guests)
            {
                if (guest.Id == guestId) return true;
            }

            return false;
        }

        private SpecialGuest Choose()
        {
            if (LastId.Length == 0 && _visits.Count == 0 || _guests.Count == 1) return _guests[0];

            _choices.Clear();
            int fewest = int.MaxValue;

            // No foreach: over an interface it allocates.
            for (int i = 0; i < _guests.Count; i++)
            {
                SpecialGuest guest = _guests[i];
                int visits = VisitsOf(guest.Id);
                if (guest.Id == LastId || visits > fewest) continue;
                if (visits < fewest) _choices.Clear();

                fewest = visits;
                _choices.Add(guest);
            }

            return _choices[_random.Range(0, _choices.Count)];
        }
    }

    /// <summary>How often one guest came. The field names are the names in the save file: never change them.</summary>
    [Serializable]
    internal sealed class VisitData
    {
        public string id;
        public int visits;
    }
}
