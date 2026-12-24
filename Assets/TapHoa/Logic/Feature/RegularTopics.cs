using System;
using System.Collections.Generic;
using System.Text;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The names of the topics that regulars talk about, and the check of all their lines. Rules:
    /// design/gdd/regular-customers.md, core rules 8, 9 and 15.
    /// </summary>
    /// <example><code>string topic = RegularTopics.Hello("reg_co_ba"); // hello_co_ba</code></example>
    public static class RegularTopics
    {
        /// <summary>Most letters of one line, with the spaces.</summary>
        public const int MostLetters = 32;

        /// <summary>What everybody says before an empty shelf.</summary>
        public const string EmptyShelf = "shelf_empty";

        /// <summary>Every regular has an ID that begins with this.</summary>
        public const string Prefix = "reg_";

        /// <summary>What a regular says on the first visit of all.</summary>
        public static string Meet(string guestId) => "meet_" + Name(guestId);

        /// <summary>What a regular says at the door.</summary>
        public static string Hello(string guestId) => "hello_" + Name(guestId);

        /// <summary>What a regular says after paying.</summary>
        public static string Bye(string guestId) => "bye_" + Name(guestId);

        /// <summary>Adds an error for each line that breaks a rule and for each topic that is missing or there twice.</summary>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <example><code>RegularTopics.Check(asset.Guests, asset.Topics, catalog, asset.name, problems);</code></example>
        public static void Check(
            IReadOnlyList<SpecialGuest> guests, IReadOnlyList<SpeechTopic> topics, IItemCatalog catalog, string source,
            List<DataProblem> problems)
        {
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (SpeechTopic topic in topics) CheckTopic(topic, known, Error);

            var people = new HashSet<string>(StringComparer.Ordinal);
            if (guests.Count < 2) Error("there must be two regulars or more");
            foreach (SpecialGuest guest in guests)
            {
                string id = guest.Id ?? "";
                if (!id.StartsWith(Prefix, StringComparison.Ordinal) || id.Length == Prefix.Length)
                {
                    Error($"the regular \"{id}\" has an ID that does not begin with {Prefix}");
                    continue;
                }

                if (!people.Add(id)) Error($"{id} is there twice");
                if (!(guest.Height >= 0.5f && guest.Height <= 1f)) Error($"the height of {id} is outside 0.5 to 1");
                Need(Meet(id));
                Need(Hello(id));
                Need(Bye(id));
            }

            Need(EmptyShelf);
            foreach (GoodDef good in catalog.GoodsOnSale) Need(good.Id);
            foreach (DecorDef decor in catalog.DecorOnSale) Need(decor.Id);

            void Need(string topic)
            {
                if (!known.Contains(topic)) Error($"nobody has a line about {topic}");
            }

            void Error(string message) => problems.Add(new DataProblem(Severity.Error, source, message));
        }

        private static void CheckTopic(SpeechTopic topic, HashSet<string> known, Action<string> error)
        {
            if (string.IsNullOrWhiteSpace(topic.Id))
            {
                error("a topic has no ID");
                return;
            }

            if (!known.Add(topic.Id)) error($"{topic.Id} is there twice");
            if (topic.Lines == null || topic.Lines.Count == 0)
            {
                error($"{topic.Id} has no line");
                return;
            }

            for (int i = 0; i < topic.Lines.Count; i++)
            {
                string text = topic.Lines[i];
                string name = $"{topic.Id}.{i + 1}";
                if (string.IsNullOrWhiteSpace(text)) error($"{name} is empty");
                else if (!text.IsNormalized(NormalizationForm.FormC)) error($"{name} has loose accents");
                else if (text.Length > MostLetters) error($"{name} has {text.Length} letters, more than {MostLetters}");
                else if (text.IndexOf('\n') >= 0) error($"{name} has more than one row");
            }
        }

        private static string Name(string guestId) => guestId.Substring(Prefix.Length);
    }
}
