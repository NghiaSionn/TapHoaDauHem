using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The regulars: who comes when, which piece of decor they walk to, and what they say. They buy like everybody else:
    /// <see cref="Customers"/> does that. Also their part of the save file. Rules: design/gdd/regular-customers.md,
    /// ADR-0004. Main thread only.
    /// </summary>
    /// <example><code>
    /// regulars.Tick(); // once per frame, after Checkout, so a line comes up in the frame of its reason
    /// </code></example>
    public sealed class Regulars : ISpecialGuests, ILaterSaveSection
    {
        private const int Version = 1;

        private readonly IReadOnlyList<SpecialGuest> _guests;
        private readonly SpeechLines _lines;
        private readonly SpeechBubble _bubble;
        private readonly IShopLayoutRead _layout;
        private readonly DecorNearby _decor;
        private readonly IRandom _random;
        private readonly ITuned<RegularTuning> _tuning;
        private readonly ITuned<CustomerTuning> _customerTuning;
        private readonly IJson _json;
        private readonly ILog _log;

        private readonly Dictionary<string, int> _visits;
        private readonly Dictionary<string, int> _said;
        private readonly List<SpecialGuest> _choices;
        private readonly List<string> _topics;

        // The topics of each guest, made once: joining text asks for memory.
        private readonly Dictionary<string, OwnTopics> _own = new Dictionary<string, OwnTopics>(StringComparer.Ordinal);
        private int _wait;
        private string _lastId = "";

        // The one who is here now. 0 for nobody.
        private int _customerId;
        private SpecialGuest _guest;
        private bool _hasShrugged;
        private bool _hasSaidMore;

        // The line that waits for the bubble. Null for none.
        private string _topic;
        private bool _isOpening;

        // What to say at the stop.
        private string _stopTopic;

        /// <summary>Creates the system. It has no numbers until the save file is loaded.</summary>
        /// <param name="guests">The first one is the first regular of a new shop.</param>
        /// <param name="random">Its own, so ordinary customers do the same with and without regulars.</param>
        public Regulars(
            IReadOnlyList<SpecialGuest> guests, SpeechLines lines, SpeechBubble bubble, IShopLayoutRead layout,
            IItemCatalog catalog, IRandom random, ITuned<RegularTuning> tuning, ITuned<CustomerTuning> customerTuning,
            IJson json, ILog log)
        {
            _guests = guests ?? throw new ArgumentNullException(nameof(guests));
            _visits = new Dictionary<string, int>(guests.Count, StringComparer.Ordinal);
            _choices = new List<SpecialGuest>(guests.Count);
            _lines = lines ?? throw new ArgumentNullException(nameof(lines));
            _said = new Dictionary<string, int>(lines.TopicCount, StringComparer.Ordinal);
            _topics = new List<string>(lines.TopicCount);
            foreach (SpecialGuest guest in guests) _own[guest.Id] = new OwnTopics(guest.Id);
            _bubble = bubble ?? throw new ArgumentNullException(nameof(bubble));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _decor = new DecorNearby(layout, catalog ?? throw new ArgumentNullException(nameof(catalog)));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _customerTuning = customerTuning ?? throw new ArgumentNullException(nameof(customerTuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <inheritdoc/>
        public string Key => "regulars";

        /// <inheritdoc/>
        public int LoadOrder => 80;

        /// <summary>True: an old copy only makes somebody say a line again.</summary>
        public bool CanRestoreFromBackup => true;

        /// <summary>Customers until the next regular, that one included.</summary>
        public int Wait => _wait;

        /// <summary>Returns how often a regular came through the door.</summary>
        /// <example><code>bool isNew = regulars.VisitsOf("reg_co_ba") == 0;</code></example>
        public int VisitsOf(string guestId) => _visits.TryGetValue(guestId, out int visits) ? visits : 0;

        /// <summary>Lets a waiting line come up. Call it once per frame.</summary>
        public void Tick()
        {
            if (_topic == null || _bubble.IsShown) return;

            int said = SaidOf(_topic);
            int line = said % _lines.CountOf(_topic);
            var info = new SaidInfo(_customerId, _guest.Id, _topic, line);
            if (!_bubble.TrySay(info, _lines.Get(_topic, line), _tuning.Value.BubbleTime)) return;

            _said[_topic] = said + 1;
            if (!_isOpening) _hasSaidMore = true;
            _topic = null;
        }

        /// <inheritdoc/>
        public SpecialGuest Arrive(int customerId)
        {
            _wait = Math.Max(0, _wait - 1);
            if (_customerId != 0 || _wait > 0 || _guests.Count == 0) return null;

            _wait = _random.Range(_tuning.Value.GapMin, _tuning.Value.GapMax + 1);
            _guest = ChooseGuest();
            _lastId = _guest.Id;
            _customerId = customerId;
            _hasShrugged = _hasSaidMore = false;
            _topic = null;
            return _guest;
        }

        /// <inheritdoc/>
        public bool TryGetStop(int customerId, out GuestStop stop)
        {
            stop = default;
            if (!IsHere(customerId)) return false;

            int visits = VisitsOf(_guest.Id) + 1;
            _visits[_guest.Id] = visits;
            if (visits == 1)
            {
                Want(_own[_guest.Id].Meet, isOpening: true);
                return false;
            }

            if (TryChooseDecor(out PlacedDecor piece))
            {
                Vector2 middle = _decor.MiddleOf(piece);
                Vector2 door = _layout.Anchors.Door;
                bool hasPlace = _decor.TryFindPlaceBeside(middle, _customerTuning.Value.HeartRadius, door, out Vector2 place);
                stop = new GuestStop(hasPlace ? place : door, middle, _tuning.Value.StopTime, piece.Id);
                _stopTopic = piece.DecorId;
                return true;
            }

            Want(_own[_guest.Id].Hello, isOpening: true);
            return false;
        }

        /// <inheritdoc/>
        public void ReachedStop(int customerId)
        {
            if (IsHere(customerId)) Want(_stopTopic, isOpening: true);
        }

        /// <inheritdoc/>
        public void LostStop(int customerId)
        {
            if (!IsHere(customerId)) return;

            _topic = null;
            _bubble.Hush(customerId);
        }

        /// <inheritdoc/>
        public void TookFirstUnit(int customerId, string goodId)
        {
            if (IsHere(customerId) && VisitsOf(_guest.Id) % 2 == 0) WantMore(goodId);
        }

        /// <inheritdoc/>
        public void FoundEmptyShelf(int customerId)
        {
            if (!IsHere(customerId) || _hasShrugged) return;

            _hasShrugged = true;
            WantMore(RegularTopics.EmptyShelf);
        }

        /// <inheritdoc/>
        public void Paid(int customerId)
        {
            if (IsHere(customerId)) WantMore(_own[_guest.Id].Bye);
        }

        /// <inheritdoc/>
        public void MomentEnded(int customerId)
        {
            if (IsHere(customerId)) _topic = null;
        }

        /// <inheritdoc/>
        public void Left(int customerId)
        {
            if (!IsHere(customerId)) return;

            _bubble.Hush(customerId);
            _customerId = 0;
            _guest = null;
            _topic = null;
        }

        /// <inheritdoc/>
        public string Capture()
        {
            var data = new RegularsSaveData
            {
                v = Version, wait = _wait, last = _lastId, people = new PersonData[_visits.Count],
                topics = new TopicData[_said.Count],
            };
            int i = 0;
            foreach (KeyValuePair<string, int> pair in _visits) data.people[i++] = new PersonData { id = pair.Key, visits = pair.Value };
            i = 0;
            foreach (KeyValuePair<string, int> pair in _said) data.topics[i++] = new TopicData { id = pair.Key, said = pair.Value };
            return _json.Write(data);
        }

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out RegularsSaveData data) || data.v != Version) return false;

            SetNewGame();
            _wait = Math.Clamp(data.wait, 0, _tuning.Value.GapMax);
            if (IsKnown(data.last)) _lastId = data.last;
            foreach (PersonData person in data.people ?? Array.Empty<PersonData>())
            {
                Add(_visits, person?.id, person?.visits ?? 0, IsKnown(person?.id));
            }

            foreach (TopicData topic in data.topics ?? Array.Empty<TopicData>())
            {
                Add(_said, topic?.id, topic?.said ?? 0, _lines.CountOf(topic?.id) > 0);
            }

            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            _visits.Clear();
            _said.Clear();
            _wait = _tuning.Value.FirstRegular;
            _lastId = "";
        }

        /// <summary>As in a new shop: nothing here is worth money.</summary>
        public void SetDamaged() => SetNewGame();

        private void Add(Dictionary<string, int> counts, string id, int count, bool isKnown)
        {
            if (!isKnown) _log.Warning($"Regulars: dropped {id}");
            else if (!counts.ContainsKey(id)) counts.Add(id, Math.Max(0, count));
        }

        private bool IsHere(int customerId) => customerId != 0 && customerId == _customerId;

        private bool IsKnown(string guestId)
        {
            foreach (SpecialGuest guest in _guests)
            {
                if (guest.Id == guestId) return true;
            }

            return false;
        }

        private int SaidOf(string topic) => _said.TryGetValue(topic, out int said) ? said : 0;

        private void Want(string topic, bool isOpening)
        {
            if (_lines.CountOf(topic) == 0) return;

            _topic = topic;
            _isOpening = isOpening;
        }

        private void WantMore(string topic)
        {
            if (!_hasSaidMore) Want(topic, isOpening: false);
        }

        // The one who came least, but never the same one twice in a row.
        private SpecialGuest ChooseGuest()
        {
            if (_lastId.Length == 0 && _visits.Count == 0 || _guests.Count == 1) return _guests[0];

            _choices.Clear();
            int fewest = int.MaxValue;

            // No foreach: over an interface it allocates.
            for (int i = 0; i < _guests.Count; i++)
            {
                SpecialGuest guest = _guests[i];
                int visits = VisitsOf(guest.Id);
                if (guest.Id == _lastId || visits > fewest) continue;
                if (visits < fewest) _choices.Clear();

                fewest = visits;
                _choices.Add(guest);
            }

            return _choices[_random.Range(0, _choices.Count)];
        }

        private bool TryChooseDecor(out PlacedDecor piece)
        {
            if (TryChooseDecor(onlyNew: true, out piece)) return true;

            return CollectDecor(onlyNew: false) && _random.Next01() < _tuning.Value.OldDecorChance
                && TryChooseDecor(onlyNew: false, out piece);
        }

        // Of the kinds that were talked about least, one at random. Of that kind, the piece that came last.
        private bool TryChooseDecor(bool onlyNew, out PlacedDecor piece)
        {
            piece = default;
            if (!CollectDecor(onlyNew)) return false;

            string topic = _topics[_random.Range(0, _topics.Count)];
            IReadOnlyList<PlacedDecor> pieces = _layout.Placed;
            for (int i = 0; i < pieces.Count; i++)
            {
                bool fits = pieces[i].DecorId == topic && (!onlyNew || pieces[i].HeartsLeft > 0);
                if (fits && pieces[i].Id > piece.Id) piece = pieces[i];
            }

            return true;
        }

        private bool CollectDecor(bool onlyNew)
        {
            _topics.Clear();
            int fewest = int.MaxValue;
            IReadOnlyList<PlacedDecor> pieces = _layout.Placed;
            for (int i = 0; i < pieces.Count; i++)
            {
                string topic = pieces[i].DecorId;
                if (onlyNew && pieces[i].HeartsLeft <= 0 || _lines.CountOf(topic) == 0) continue;

                int said = SaidOf(topic);
                if (said > fewest || _topics.Contains(topic)) continue;
                if (said < fewest) _topics.Clear();

                fewest = said;
                _topics.Add(topic);
            }

            return _topics.Count > 0;
        }

        private readonly struct OwnTopics
        {
            public readonly string Meet;
            public readonly string Hello;
            public readonly string Bye;

            public OwnTopics(string guestId)
            {
                Meet = RegularTopics.Meet(guestId);
                Hello = RegularTopics.Hello(guestId);
                Bye = RegularTopics.Bye(guestId);
            }
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class RegularsSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public int wait;
            public string last;
            public PersonData[] people;
            public TopicData[] topics;
        }

        [Serializable]
        private sealed class PersonData
        {
            public string id;
            public int visits;
        }

        [Serializable]
        private sealed class TopicData
        {
            public string id;
            public int said;
        }
    }
}
