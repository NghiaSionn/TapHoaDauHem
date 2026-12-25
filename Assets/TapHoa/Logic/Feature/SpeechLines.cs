using System;
using System.Collections.Generic;
using System.Text;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Everything guests can say, sorted by topic. A topic is an item, or a word such as shelf_empty. Immutable. Rules:
    /// design/gdd/regular-customers.md, core rule 10.
    /// </summary>
    /// <example><code>string text = lines.Get("decor_lantern", 0);</code></example>
    public sealed class SpeechLines
    {
        /// <summary>Most letters of one line, with the spaces.</summary>
        public const int MostLetters = 32;

        private readonly Dictionary<string, string[]> _lines = new Dictionary<string, string[]>(StringComparer.Ordinal);

        /// <summary>Copies the lines. Of a topic that is there twice, the first one counts.</summary>
        /// <param name="topics">Topics without a name or without lines are left out.</param>
        public SpeechLines(IEnumerable<SpeechTopic> topics)
        {
            if (topics == null) throw new ArgumentNullException(nameof(topics));
            foreach (SpeechTopic topic in topics)
            {
                if (string.IsNullOrEmpty(topic.Id) || topic.Lines == null || topic.Lines.Count == 0) continue;
                if (_lines.ContainsKey(topic.Id)) continue;

                var copy = new string[topic.Lines.Count];
                for (int i = 0; i < copy.Length; i++) copy[i] = topic.Lines[i];
                _lines.Add(topic.Id, copy);
            }
        }

        /// <summary>Number of topics.</summary>
        public int TopicCount => _lines.Count;

        /// <summary>Returns the number of lines of a topic, 0 for one that is not there.</summary>
        public int CountOf(string topic) =>
            topic != null && _lines.TryGetValue(topic, out string[] lines) ? lines.Length : 0;

        /// <summary>Returns one line. Throws for a topic or a place that is not there.</summary>
        public string Get(string topic, int index) => _lines[topic][index];

        // Everything a guest can say fits into the bubble and has letters of the font.
        internal static void CheckLine(string name, string text, Action<string> error)
        {
            if (string.IsNullOrWhiteSpace(text)) error($"{name} is empty");
            else if (!text.IsNormalized(NormalizationForm.FormC)) error($"{name} has loose accents");
            else if (text.Length > MostLetters) error($"{name} has {text.Length} letters, more than {MostLetters}");
            else if (text.IndexOf('\n') >= 0) error($"{name} has more than one row");
        }
    }

    /// <summary>The lines of one topic, in the order in which they are said.</summary>
    /// <example><code>var topic = new SpeechTopic("shelf_empty", new[] { "Hết rồi hả?" });</code></example>
    public readonly struct SpeechTopic
    {
        /// <summary>Never changes: it is in the save file.</summary>
        public readonly string Id;

        /// <summary>What the player reads.</summary>
        public readonly IReadOnlyList<string> Lines;

        /// <summary>Makes one.</summary>
        public SpeechTopic(string id, IReadOnlyList<string> lines)
        {
            Id = id;
            Lines = lines;
        }
    }
}
