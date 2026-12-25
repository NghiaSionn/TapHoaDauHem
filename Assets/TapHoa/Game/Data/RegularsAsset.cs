using System;
using TapHoa.Logic.Feature;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// Who the regulars are, and everything they say, in Vietnamese. The IDs are in the save file: never change them.
    /// Rules: design/gdd/regular-customers.md. Main thread only.
    /// </summary>
    /// <example><code>var lines = new SpeechLines(regularsAsset.ReadTopics());</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Regulars")]
    public sealed class RegularsAsset : ScriptableObject
    {
        [SerializeField, Tooltip("The first one is the first regular of a new shop.")]
        private Guest[] _guests = Array.Empty<Guest>();

        [SerializeField, Tooltip("An item, or a word such as hello_co_ba. The lines come in this order.")]
        private Topic[] _topics = Array.Empty<Topic>();

        /// <summary>Copies the regulars. Nothing is checked here.</summary>
        public SpecialGuest[] ReadGuests() =>
            Array.ConvertAll(_guests, guest => new SpecialGuest(guest.Id, guest.Height));

        /// <summary>Returns the name of every regular, in the order of <see cref="ReadGuests"/>.</summary>
        /// <example><code>foreach (string name in regulars.ReadNames()) CheckText(name);</code></example>
        public string[] ReadNames() => Array.ConvertAll(_guests, guest => guest.Name);

        /// <summary>Returns the name of a regular, or null for anybody else.</summary>
        /// <example><code>string name = regulars.NameOf("reg_co_ba"); // Cô Ba</code></example>
        public string NameOf(string guestId)
        {
            foreach (Guest guest in _guests)
            {
                if (guest.Id == guestId) return guest.Name;
            }

            return null;
        }

        /// <summary>Copies the lines. Nothing is checked here.</summary>
        public SpeechTopic[] ReadTopics() =>
            Array.ConvertAll(_topics, topic => new SpeechTopic(topic.Id, (string[])topic.Lines.Clone()));

        [Serializable]
        private struct Guest
        {
            [Tooltip("Begins with reg_.")]
            public string Id;

            [Tooltip("On the daily photo, next to what they said.")]
            public string Name;

            [Range(0.5f, 1f), Tooltip("As a part of the full height.")]
            public float Height;
        }

        [Serializable]
        private struct Topic
        {
            public string Id;

            [Tooltip("At most 32 letters each.")]
            public string[] Lines;
        }
    }
}
